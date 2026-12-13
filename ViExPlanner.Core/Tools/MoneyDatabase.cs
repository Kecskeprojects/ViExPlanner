using System.Globalization;
using Microsoft.Data.Sqlite;
using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

/// <summary>
/// money.db: a SQLite file holding every imported transaction and the list of imports. Each call
/// opens and closes its own connection (no pooling), so the file is never left locked.
/// </summary>
public static class MoneyDatabase
{
    /// <summary>1: Imports and Transactions. 2: Accounts.</summary>
    private const int SchemaVersion = 2;
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";
    private const string DateFormat = "yyyy-MM-dd";

    private const string TransactionColumns =
        "Id, ImportId, AccountNumber, CounterpartyAccount, CounterpartyName, TransactionType, Note, " +
        "BankCategory, BankId, Time, BookingDate, Amount, Currency";

    /// <summary>Creates money.db, or brings an older one up to the current schema, in one database transaction.</summary>
    public static void EnsureCreated(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var connection = Open(path);
        using var versionQuery = Command(connection, null, "PRAGMA user_version;");
        var version = Convert.ToInt32(versionQuery.ExecuteScalar(), CultureInfo.InvariantCulture);
        if (version >= SchemaVersion)
            return;

        using var dbTransaction = connection.BeginTransaction();
        if (version < 1)
            CreateImportsAndTransactions(connection, dbTransaction);
        if (version < 2)
            AddAccounts(connection, dbTransaction);
        using var setVersion = Command(connection, dbTransaction, $"PRAGMA user_version = {SchemaVersion};");
        setVersion.ExecuteNonQuery();
        dbTransaction.Commit();
    }

    /// <summary>Every account in money.db, named or not.</summary>
    public static AccountDirectory LoadAccounts(string path)
    {
        using var connection = Open(path);
        using var command = Command(connection, null, "SELECT AccountNumber, Name FROM Accounts;");
        using var reader = command.ExecuteReader();
        var accounts = new List<Account>();
        while (reader.Read())
            accounts.Add(new Account { AccountNumber = reader.GetString(0), Name = reader.GetString(1) });
        return new AccountDirectory(accounts);
    }

    /// <summary>Gives an account its short name. An empty name removes it, so the number shows again.</summary>
    public static void SetAccountName(string path, string accountNumber, string name)
    {
        using var connection = Open(path);
        using var command = Command(connection, null, """
            INSERT INTO Accounts (AccountNumber, Name) VALUES ($number, $name)
            ON CONFLICT (AccountNumber) DO UPDATE SET Name = excluded.Name;
            """);
        command.Parameters.AddWithValue("$number", accountNumber);
        command.Parameters.AddWithValue("$name", name.Trim());
        command.ExecuteNonQuery();
    }

    private static void CreateImportsAndTransactions(SqliteConnection connection, SqliteTransaction dbTransaction)
    {
        using var create = Command(connection, dbTransaction, """
            CREATE TABLE IF NOT EXISTS Imports (
                Id INTEGER PRIMARY KEY,
                FileName TEXT NOT NULL,
                ImportedAt TEXT NOT NULL,
                QueriedAt TEXT NULL,
                RangeFrom TEXT NULL,
                RangeTo TEXT NULL,
                Accounts TEXT NOT NULL,
                RowsRead INTEGER NOT NULL,
                Added INTEGER NOT NULL,
                Duplicates INTEGER NOT NULL,
                PendingBooked INTEGER NOT NULL,
                PendingDropped INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Transactions (
                Id INTEGER PRIMARY KEY,
                ImportId INTEGER NOT NULL REFERENCES Imports(Id),
                AccountNumber TEXT NOT NULL,
                CounterpartyAccount TEXT NOT NULL,
                CounterpartyName TEXT NOT NULL,
                TransactionType TEXT NOT NULL,
                Note TEXT NOT NULL,
                BankCategory TEXT NOT NULL,
                BankId TEXT NOT NULL,
                Time TEXT NOT NULL,
                BookingDate TEXT NULL,
                Amount TEXT NOT NULL,
                Currency TEXT NOT NULL,
                UNIQUE (AccountNumber, BankId)
            );
            CREATE INDEX IF NOT EXISTS IX_Transactions_Time ON Transactions (Time);
            """);
        create.ExecuteNonQuery();
    }

    /// <summary>Version 2: the Accounts table, filled from the transactions and imports already stored.</summary>
    private static void AddAccounts(SqliteConnection connection, SqliteTransaction dbTransaction)
    {
        using var create = Command(connection, dbTransaction, """
            CREATE TABLE IF NOT EXISTS Accounts (
                AccountNumber TEXT PRIMARY KEY,
                Name TEXT NOT NULL DEFAULT ''
            );
            INSERT OR IGNORE INTO Accounts (AccountNumber) SELECT DISTINCT AccountNumber FROM Transactions;
            """);
        create.ExecuteNonQuery();

        using var importAccounts = Command(connection, dbTransaction, "SELECT Accounts FROM Imports;");
        var listed = new List<string>();
        using (var reader = importAccounts.ExecuteReader())
        {
            while (reader.Read())
                listed.AddRange(AccountNumbers.SplitList(reader.GetString(0)));
        }
        RegisterAccounts(connection, dbTransaction, listed);
    }

    /// <summary>Adds the accounts money.db does not know yet, without a name. Returns those it added.</summary>
    private static List<string> RegisterAccounts(SqliteConnection connection, SqliteTransaction dbTransaction,
        IEnumerable<string> accountNumbers)
    {
        using var command = Command(connection, dbTransaction, "INSERT OR IGNORE INTO Accounts (AccountNumber) VALUES ($number);");
        var number = command.Parameters.Add("$number", SqliteType.Text);
        var added = new List<string>();
        foreach (var accountNumber in accountNumbers.Where(n => n.Length > 0).Distinct())
        {
            number.Value = accountNumber;
            if (command.ExecuteNonQuery() > 0)
                added.Add(accountNumber);
        }
        return added;
    }

    /// <summary>Every stored transaction, newest first.</summary>
    public static List<Transaction> LoadTransactions(string path)
    {
        using var connection = Open(path);
        return LoadTransactions(connection, null);
    }

    /// <summary>Every import, newest first.</summary>
    public static List<ImportRecord> LoadImports(string path)
    {
        using var connection = Open(path);
        using var command = Command(connection, null,
            "SELECT Id, FileName, ImportedAt, QueriedAt, RangeFrom, RangeTo, Accounts, RowsRead, Added, Duplicates, " +
            "PendingBooked, PendingDropped FROM Imports ORDER BY Id DESC;");
        using var reader = command.ExecuteReader();
        var imports = new List<ImportRecord>();
        while (reader.Read())
        {
            imports.Add(new ImportRecord
            {
                Id = reader.GetInt64(0),
                FileName = reader.GetString(1),
                ImportedAt = ParseTime(reader.GetString(2)),
                QueriedAt = reader.IsDBNull(3) ? null : ParseTime(reader.GetString(3)),
                From = reader.IsDBNull(4) ? null : ParseDate(reader.GetString(4)),
                To = reader.IsDBNull(5) ? null : ParseDate(reader.GetString(5)),
                Accounts = AccountNumbers.SplitList(reader.GetString(6)),
                RowsRead = reader.GetInt32(7),
                Added = reader.GetInt32(8),
                Duplicates = reader.GetInt32(9),
                PendingBooked = reader.GetInt32(10),
                PendingDropped = reader.GetInt32(11),
            });
        }
        return imports;
    }

    /// <summary>Stores what is new in the export, in one database transaction.</summary>
    public static ImportResult Import(string path, BankExport export, DateTime importedAt)
    {
        using var connection = Open(path);
        using var dbTransaction = connection.BeginTransaction();

        var plan = ImportMerger.Plan(LoadTransactions(connection, dbTransaction), export);
        var record = new ImportRecord
        {
            FileName = export.FileName,
            ImportedAt = importedAt,
            QueriedAt = export.QueriedAt,
            From = export.From,
            To = export.To,
            Accounts = export.CoveredAccounts.Order(StringComparer.Ordinal).ToList(),
            RowsRead = export.Transactions.Count,
            Added = plan.ToInsert.Count,
            Duplicates = plan.Duplicates,
            PendingBooked = plan.PendingBooked,
            PendingDropped = plan.PendingDropped,
        };
        record = record with { Id = InsertImport(connection, dbTransaction, record) };
        // The header names accounts even when they have no rows in the period.
        var newAccounts = RegisterAccounts(connection, dbTransaction,
            export.CoveredAccounts.Order(StringComparer.Ordinal).Concat(export.Transactions.Select(t => t.AccountNumber)));
        DeleteTransactions(connection, dbTransaction, plan.PendingToRemove);
        InsertTransactions(connection, dbTransaction, plan.ToInsert, record.Id);

        dbTransaction.Commit();
        return new ImportResult(record, export) { NewAccounts = newAccounts };
    }

    private static List<Transaction> LoadTransactions(SqliteConnection connection, SqliteTransaction? dbTransaction)
    {
        using var command = Command(connection, dbTransaction,
            $"SELECT {TransactionColumns} FROM Transactions ORDER BY Time DESC, Id DESC;");
        using var reader = command.ExecuteReader();
        var transactions = new List<Transaction>();
        while (reader.Read())
        {
            transactions.Add(new Transaction
            {
                Id = reader.GetInt64(0),
                ImportId = reader.GetInt64(1),
                AccountNumber = reader.GetString(2),
                CounterpartyAccount = reader.GetString(3),
                CounterpartyName = reader.GetString(4),
                TransactionType = reader.GetString(5),
                Note = reader.GetString(6),
                BankCategory = reader.GetString(7),
                BankId = reader.GetString(8),
                Time = ParseTime(reader.GetString(9)),
                BookingDate = reader.IsDBNull(10) ? null : ParseDate(reader.GetString(10)),
                Amount = decimal.Parse(reader.GetString(11), CultureInfo.InvariantCulture),
                Currency = reader.GetString(12),
            });
        }
        return transactions;
    }

    private static long InsertImport(SqliteConnection connection, SqliteTransaction dbTransaction, ImportRecord record)
    {
        using var command = Command(connection, dbTransaction, """
            INSERT INTO Imports (FileName, ImportedAt, QueriedAt, RangeFrom, RangeTo, Accounts, RowsRead, Added,
                                 Duplicates, PendingBooked, PendingDropped)
            VALUES ($fileName, $importedAt, $queriedAt, $from, $to, $accounts, $rowsRead, $added,
                    $duplicates, $pendingBooked, $pendingDropped)
            RETURNING Id;
            """);
        command.Parameters.AddWithValue("$fileName", record.FileName);
        command.Parameters.AddWithValue("$importedAt", FormatTime(record.ImportedAt));
        command.Parameters.AddWithValue("$queriedAt", record.QueriedAt is { } queriedAt ? FormatTime(queriedAt) : DBNull.Value);
        command.Parameters.AddWithValue("$from", record.From is { } from ? FormatDate(from) : DBNull.Value);
        command.Parameters.AddWithValue("$to", record.To is { } to ? FormatDate(to) : DBNull.Value);
        command.Parameters.AddWithValue("$accounts", string.Join(",", record.Accounts));
        command.Parameters.AddWithValue("$rowsRead", record.RowsRead);
        command.Parameters.AddWithValue("$added", record.Added);
        command.Parameters.AddWithValue("$duplicates", record.Duplicates);
        command.Parameters.AddWithValue("$pendingBooked", record.PendingBooked);
        command.Parameters.AddWithValue("$pendingDropped", record.PendingDropped);
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void InsertTransactions(SqliteConnection connection, SqliteTransaction dbTransaction,
        IReadOnlyList<Transaction> transactions, long importId)
    {
        using var command = Command(connection, dbTransaction, $"""
            INSERT INTO Transactions ({TransactionColumns.Replace("Id, ImportId", "ImportId", StringComparison.Ordinal)})
            VALUES ($importId, $account, $counterpartyAccount, $counterpartyName, $type, $note,
                    $category, $bankId, $time, $bookingDate, $amount, $currency);
            """);
        var names = new[]
        {
            "$importId", "$account", "$counterpartyAccount", "$counterpartyName", "$type", "$note",
            "$category", "$bankId", "$time", "$bookingDate", "$amount", "$currency",
        };
        var parameters = names.Select(name => command.Parameters.Add(name, SqliteType.Text)).ToArray();
        parameters[0].SqliteType = SqliteType.Integer;

        foreach (var transaction in transactions)
        {
            object?[] values =
            [
                importId, transaction.AccountNumber, transaction.CounterpartyAccount, transaction.CounterpartyName,
                transaction.TransactionType, transaction.Note, transaction.BankCategory, transaction.BankId,
                FormatTime(transaction.Time), transaction.BookingDate is { } booked ? FormatDate(booked) : null,
                transaction.Amount.ToString(CultureInfo.InvariantCulture), transaction.Currency,
            ];
            for (var i = 0; i < values.Length; i++)
                parameters[i].Value = values[i] ?? DBNull.Value;
            command.ExecuteNonQuery();
        }
    }

    private static void DeleteTransactions(SqliteConnection connection, SqliteTransaction dbTransaction, IReadOnlyList<long> ids)
    {
        using var command = Command(connection, dbTransaction, "DELETE FROM Transactions WHERE Id = $id;");
        var id = command.Parameters.Add("$id", SqliteType.Integer);
        foreach (var value in ids)
        {
            id.Value = value;
            command.ExecuteNonQuery();
        }
    }

    private static SqliteConnection Open(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Pooling = false,
        }.ToString());
        connection.Open();
        using var foreignKeys = Command(connection, null, "PRAGMA foreign_keys = ON;");
        foreignKeys.ExecuteNonQuery();
        return connection;
    }

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction? dbTransaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = dbTransaction;
        command.CommandText = sql;
        return command;
    }

    private static string FormatTime(DateTime time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private static string FormatDate(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateTime ParseTime(string text) => DateTime.ParseExact(text, TimeFormat, CultureInfo.InvariantCulture);

    private static DateOnly ParseDate(string text) => DateOnly.ParseExact(text, DateFormat, CultureInfo.InvariantCulture);
}
