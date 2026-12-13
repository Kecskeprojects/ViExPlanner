using Microsoft.Data.Sqlite;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class AccountTests : IDisposable
{
    /// <summary>An account that none of the default sample rows use, as if it had just been opened.</summary>
    private const string NewAccount = "117730160555555500000000";

    private readonly string folder = Path.Combine(Path.GetTempPath(), "ViExPlannerTests", Guid.NewGuid().ToString("N"));
    private readonly string path;

    public AccountTests()
    {
        Directory.CreateDirectory(folder);
        path = Path.Combine(folder, "money.db");
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void An_import_adds_the_accounts_it_brings_and_a_second_import_adds_none()
    {
        MoneyDatabase.EnsureCreated(path);
        var export = BankExportReader.Read(SampleExport.Create(), "transactions.xlsx");

        var first = MoneyDatabase.Import(path, export, DateTime.Now);
        var second = MoneyDatabase.Import(path, export, DateTime.Now);

        Assert.Equal([SampleExport.MainAccount, SampleExport.EuroAccount], first.NewAccounts);
        Assert.Empty(second.NewAccounts);
        Assert.Equal(
            [SampleExport.MainAccount, SampleExport.EuroAccount],
            MoneyDatabase.LoadAccounts(path).All.Select(a => a.AccountNumber));
    }

    [Fact]
    public void A_new_account_appears_with_the_first_export_that_has_it()
    {
        MoneyDatabase.EnsureCreated(path);
        MoneyDatabase.Import(path, BankExportReader.Read(SampleExport.Create(), "first.xlsx"), DateTime.Now);
        var row = SampleExport.BookedCardPayment with { Account = NewAccount, BankId = "202612061210000001" };
        var later = BankExportReader.Read(
            SampleExport.Create([row], accounts: [SampleExport.MainAccount, SampleExport.EuroAccount, NewAccount]), "later.xlsx");

        var result = MoneyDatabase.Import(path, later, DateTime.Now);

        Assert.Equal([NewAccount], result.NewAccounts);
        Assert.Contains(MoneyDatabase.LoadAccounts(path).All, a => a.AccountNumber == NewAccount && !a.HasName);
    }

    [Fact]
    public void An_account_listed_in_the_header_is_kept_even_without_rows()
    {
        MoneyDatabase.EnsureCreated(path);
        var export = BankExportReader.Read(
            SampleExport.Create(accounts: [SampleExport.MainAccount, SampleExport.EuroAccount, NewAccount]), "transactions.xlsx");

        MoneyDatabase.Import(path, export, DateTime.Now);

        var accounts = MoneyDatabase.LoadAccounts(path);
        var summary = Assert.Single(AccountSummaries.Build(MoneyDatabase.LoadTransactions(path), accounts),
            s => s.AccountNumber == NewAccount);
        Assert.Equal(0, summary.Count);
        Assert.Null(summary.First);
    }

    [Fact]
    public void A_name_replaces_the_number_until_it_is_cleared()
    {
        MoneyDatabase.EnsureCreated(path);
        MoneyDatabase.Import(path, BankExportReader.Read(SampleExport.Create(), "transactions.xlsx"), DateTime.Now);

        MoneyDatabase.SetAccountName(path, SampleExport.EuroAccount, "  Savings  ");
        Assert.Equal("Savings", MoneyDatabase.LoadAccounts(path).Label(SampleExport.EuroAccount));

        MoneyDatabase.SetAccountName(path, SampleExport.EuroAccount, "");
        Assert.Equal("11773016-07654321-00000000", MoneyDatabase.LoadAccounts(path).Label(SampleExport.EuroAccount));
    }

    [Fact]
    public void Named_accounts_come_first_then_the_rest_by_number()
    {
        var accounts = new AccountDirectory(
        [
            new Account { AccountNumber = "3" },
            new Account { AccountNumber = "2", Name = "Main" },
            new Account { AccountNumber = "1" },
            new Account { AccountNumber = "4", Name = "Card" },
        ]);

        Assert.Equal(["4", "2", "1", "3"], accounts.All.Select(a => a.AccountNumber));
        Assert.Equal("9", accounts.Label("9"));
    }

    [Fact]
    public void A_version_1_database_gets_its_accounts_from_the_stored_rows_and_imports()
    {
        CreateVersion1Database();

        MoneyDatabase.EnsureCreated(path);
        MoneyDatabase.EnsureCreated(path);

        Assert.Equal(
            [SampleExport.MainAccount, NewAccount, SampleExport.EuroAccount],
            MoneyDatabase.LoadAccounts(path).All.Select(a => a.AccountNumber));
        Assert.Single(MoneyDatabase.LoadTransactions(path));
        Assert.Equal(2L, Scalar("PRAGMA user_version;"));
    }

    /// <summary>money.db as the first release wrote it: one import of two accounts, one stored row.</summary>
    private void CreateVersion1Database()
    {
        Execute($"""
            CREATE TABLE Imports (
                Id INTEGER PRIMARY KEY, FileName TEXT NOT NULL, ImportedAt TEXT NOT NULL, QueriedAt TEXT NULL,
                RangeFrom TEXT NULL, RangeTo TEXT NULL, Accounts TEXT NOT NULL, RowsRead INTEGER NOT NULL,
                Added INTEGER NOT NULL, Duplicates INTEGER NOT NULL, PendingBooked INTEGER NOT NULL,
                PendingDropped INTEGER NOT NULL
            );
            CREATE TABLE Transactions (
                Id INTEGER PRIMARY KEY, ImportId INTEGER NOT NULL REFERENCES Imports(Id), AccountNumber TEXT NOT NULL,
                CounterpartyAccount TEXT NOT NULL, CounterpartyName TEXT NOT NULL, TransactionType TEXT NOT NULL,
                Note TEXT NOT NULL, BankCategory TEXT NOT NULL, BankId TEXT NOT NULL, Time TEXT NOT NULL,
                BookingDate TEXT NULL, Amount TEXT NOT NULL, Currency TEXT NOT NULL, UNIQUE (AccountNumber, BankId)
            );
            CREATE INDEX IX_Transactions_Time ON Transactions (Time);
            INSERT INTO Imports VALUES (1, 'old.xlsx', '2026-12-01 10:00:00', NULL, NULL, NULL,
                '{SampleExport.MainAccount},{SampleExport.EuroAccount}', 1, 1, 0, 0, 0);
            INSERT INTO Transactions VALUES (1, 1, '{NewAccount}', '', 'SPAR 0512', 'VÁSÁRLÁS KÁRTYÁVAL', '', '',
                '202612010915004207', '2026-12-01 09:15:00', '2026-12-01', '-1234', 'HUF');
            PRAGMA user_version = 1;
            """);
    }

    private void Execute(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private object? Scalar(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}
