using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using ViExPlanner.Core.Communication;

namespace ViExPlanner.Core.Tools;

/// <summary>
/// Reads the bank's xlsx export ("Számlatörténet"). The header row is found by its column names, so
/// it can sit on any row and extra or reordered columns are fine. The label/value rows above it give
/// the accounts, the period and the time of the download.
/// </summary>
public static class BankExportReader
{
    public const string AccountColumn = "Számlaszám";
    public const string CounterpartyAccountColumn = "Ellenoldali számlaszám";
    public const string CounterpartyNameColumn = "Ellenoldali név";
    public const string TypeColumn = "Forgalom típusa";
    public const string NoteColumn = "Közlemény";
    public const string CategoryColumn = "Tranzakció kategória";
    public const string BankIdColumn = "Banki azonosító";
    public const string TimeColumn = "Tranzakció időpontja";
    public const string BookingDateColumn = "Könyvelés dátuma";
    public const string AmountColumn = "Összeg";
    public const string CurrencyColumn = "Devizanem";

    private const string QueriedAtLabel = "Lekérdezés időpontja";
    private const string FromLabel = "Lekérdezés kezdete";
    private const string ToLabel = "Lekérdezés vége";

    /// <summary>A row cannot be stored without these.</summary>
    private static readonly string[] RequiredColumns = [AccountColumn, BankIdColumn, TimeColumn, AmountColumn];

    /// <summary>Excel keeps 15 significant digits of a number: a longer account number or id stored as a number has lost digits.</summary>
    private const int ExcelNumberDigits = 15;

    /// <summary>How far down the header row is looked for.</summary>
    private const int HeaderSearchRows = 100;

    private static readonly string[] DateTimeFormats =
    [
        "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd",
        "yyyy.MM.dd HH:mm:ss", "yyyy.MM.dd HH:mm", "yyyy.MM.dd",
        "yyyy. MM. dd. H:mm:ss", "yyyy. MM. dd. H:mm", "yyyy. MM. dd.",
    ];

    public static BankExport Read(string path)
    {
        // ReadWrite sharing lets the file be read while it is open in Excel.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Read(stream, Path.GetFileName(path));
    }

    public static BankExport Read(Stream stream, string fileName)
    {
        using var workbook = new XLWorkbook(stream);
        foreach (var sheet in workbook.Worksheets)
        {
            if (FindHeader(sheet) is { } header)
                return ReadSheet(sheet, header.Row, header.Columns, fileName);
        }
        throw new InvalidDataException(
            $"{fileName} has no sheet with the bank's column names ({string.Join(", ", RequiredColumns)}).");
    }

    private static (int Row, Dictionary<string, int> Columns)? FindHeader(IXLWorksheet sheet)
    {
        var lastRow = Math.Min(sheet.LastRowUsed()?.RowNumber() ?? 0, HeaderSearchRows);
        for (var rowNumber = 1; rowNumber <= lastRow; rowNumber++)
        {
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in sheet.Row(rowNumber).CellsUsed())
            {
                var name = Clean(CellText(cell));
                if (name.Length > 0)
                    columns.TryAdd(name, cell.Address.ColumnNumber);
            }
            if (RequiredColumns.All(columns.ContainsKey))
                return (rowNumber, columns);
        }
        return null;
    }

    private static BankExport ReadSheet(IXLWorksheet sheet, int headerRow, Dictionary<string, int> columns, string fileName)
    {
        var warnings = new List<ImportWarning>();
        if (!columns.ContainsKey(CurrencyColumn))
            warnings.Add(new ImportWarning(null, $"There is no {CurrencyColumn} column, so every amount is taken as HUF."));

        var transactions = new List<Transaction>();
        var firstRowOfId = new Dictionary<(string Account, string BankId), int>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? headerRow;
        for (var rowNumber = headerRow + 1; rowNumber <= lastRow; rowNumber++)
        {
            var row = sheet.Row(rowNumber);
            if (row.IsEmpty() || ReadRow(row, columns, warnings) is not { } transaction)
                continue;

            // The bank never repeats an ID on one account, so a repeat means the file was edited;
            // only the first row with the ID is stored.
            if (firstRowOfId.TryGetValue((transaction.AccountNumber, transaction.BankId), out var firstRow))
                warnings.Add(new ImportWarning(rowNumber,
                    $"Same {BankIdColumn} as row {firstRow} on the same account, so only row {firstRow} is stored."));
            else
                firstRowOfId.Add((transaction.AccountNumber, transaction.BankId), rowNumber);
            transactions.Add(transaction);
        }

        var details = ReadQueryDetails(sheet, headerRow);
        return new BankExport
        {
            FileName = fileName,
            SheetName = sheet.Name,
            HeaderRow = headerRow,
            QueriedAt = details.QueriedAt,
            From = details.From,
            To = details.To,
            Accounts = details.Accounts,
            Transactions = transactions,
            Warnings = warnings,
        };
    }

    private static (DateTime? QueriedAt, DateOnly? From, DateOnly? To, IReadOnlyList<string> Accounts) ReadQueryDetails(
        IXLWorksheet sheet, int headerRow)
    {
        DateTime? queriedAt = null;
        DateOnly? from = null;
        DateOnly? to = null;
        IReadOnlyList<string> accounts = [];
        for (var rowNumber = 1; rowNumber < headerRow; rowNumber++)
        {
            var cells = sheet.Row(rowNumber).CellsUsed().ToList();
            if (cells.Count < 2)
                continue;

            var label = Clean(CellText(cells[0]));
            var value = cells[1];
            if (IsLabel(label, AccountColumn))
                accounts = AccountNumbers.SplitList(CellText(value));
            else if (IsLabel(label, QueriedAtLabel) && TryReadDateTime(value, out var queried))
                queriedAt = queried;
            else if (IsLabel(label, FromLabel) && TryReadDateTime(value, out var start))
                from = DateOnly.FromDateTime(start);
            else if (IsLabel(label, ToLabel) && TryReadDateTime(value, out var end))
                to = DateOnly.FromDateTime(end);
        }
        return (queriedAt, from, to, accounts);
    }

    private static Transaction? ReadRow(IXLRow row, Dictionary<string, int> columns, List<ImportWarning> warnings)
    {
        var rowNumber = row.RowNumber();
        IXLCell? Cell(string column) => columns.TryGetValue(column, out var number) ? row.Cell(number) : null;
        string Text(string column) => Cell(column) is { } cell ? Clean(CellText(cell)) : "";
        string Digits(string column) => Cell(column) is { } cell ? ReadDigits(cell, column, rowNumber, warnings) : "";

        var timeCell = Cell(TimeColumn)!;
        var amountCell = Cell(AmountColumn)!;
        var bankId = Digits(BankIdColumn);
        if (bankId.Length == 0 && timeCell.IsEmpty() && amountCell.IsEmpty())
            return null; // a note or total line under the table, not a transaction

        if (bankId.Length == 0)
            return Skip(warnings, rowNumber, $"it has no {BankIdColumn}.");
        if (!TryReadDateTime(timeCell, out var time))
            return Skip(warnings, rowNumber, $"{TimeColumn} “{CellText(timeCell)}” is not a date and time.");
        if (!TryReadAmount(amountCell, out var amount))
            return Skip(warnings, rowNumber, $"{AmountColumn} “{CellText(amountCell)}” is not a number.");

        var account = AccountNumbers.Normalize(Digits(AccountColumn));
        if (account.Length == 0)
            return Skip(warnings, rowNumber, $"it has no {AccountColumn}.");

        DateOnly? bookingDate = null;
        if (Cell(BookingDateColumn) is { } bookingCell && !bookingCell.IsEmpty())
        {
            if (TryReadDateTime(bookingCell, out var booked))
                bookingDate = DateOnly.FromDateTime(booked);
            else
                warnings.Add(new ImportWarning(rowNumber,
                    $"{BookingDateColumn} “{CellText(bookingCell)}” is not a date, so the row is kept as pending."));
        }

        var currency = Text(CurrencyColumn).ToUpperInvariant();
        return new Transaction
        {
            AccountNumber = account,
            CounterpartyAccount = AccountNumbers.Normalize(Digits(CounterpartyAccountColumn)),
            CounterpartyName = Text(CounterpartyNameColumn),
            TransactionType = Text(TypeColumn),
            Note = Text(NoteColumn),
            BankCategory = Text(CategoryColumn),
            BankId = bankId,
            Time = time,
            BookingDate = bookingDate,
            Amount = amount,
            Currency = currency.Length == 0 ? "HUF" : currency,
        };
    }

    private static Transaction? Skip(List<ImportWarning> warnings, int rowNumber, string reason)
    {
        warnings.Add(new ImportWarning(rowNumber, $"Skipped: {reason}"));
        return null;
    }

    /// <summary>
    /// Reads an account number or id as text, whatever the cell's format. If Excel stored it as a
    /// number, digits past the 15th are already lost in the file, which is reported.
    /// </summary>
    private static string ReadDigits(IXLCell cell, string column, int rowNumber, List<ImportWarning> warnings)
    {
        var value = cell.Value;
        if (!value.IsNumber)
            return Clean(CellText(cell));

        var text = value.GetNumber().ToString("0", CultureInfo.InvariantCulture);
        if (text.TrimStart('-').Length > ExcelNumberDigits)
        {
            warnings.Add(new ImportWarning(rowNumber,
                $"{column} {text} is stored as a number, and Excel keeps only {ExcelNumberDigits} digits of a number: " +
                "its last digits may already be wrong in the file."));
        }
        return text;
    }

    private static string CellText(IXLCell cell)
    {
        var value = cell.Value;
        if (value.IsText)
            return value.GetText();
        if (value.IsNumber)
            return value.GetNumber().ToString(CultureInfo.InvariantCulture);
        if (value.IsDateTime)
            return value.GetDateTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        if (value.IsBoolean)
            return value.GetBoolean() ? "TRUE" : "FALSE";
        if (value.IsTimeSpan)
            return value.GetTimeSpan().ToString("c", CultureInfo.InvariantCulture);
        return "";
    }

    private static bool TryReadDateTime(IXLCell cell, out DateTime result)
    {
        var value = cell.Value;
        if (value.IsDateTime)
        {
            result = value.GetDateTime();
            return true;
        }
        if (value.IsNumber && value.GetNumber() is > 0 and < 2958466) // Excel's date range
        {
            result = DateTime.FromOADate(value.GetNumber());
            return true;
        }
        if (value.IsText)
        {
            return DateTime.TryParseExact(Clean(value.GetText()), DateTimeFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out result);
        }
        result = default;
        return false;
    }

    private static bool TryReadAmount(IXLCell cell, out decimal amount)
    {
        var value = cell.Value;
        if (value.IsNumber)
        {
            // Excel keeps 15 significant digits. Since .NET 11, (decimal) converts the double exactly, so 1234.56 would
            // become 1234.5599999999999454…; going through the 15-digit text gives back what the cell shows
            amount = decimal.Parse(value.GetNumber().ToString("G15", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
            return true;
        }
        if (value.IsText)
        {
            var text = new string(value.GetText().Where(c => !char.IsWhiteSpace(c)).ToArray())
                .Replace('−', '-')
                .Replace(',', '.');
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
        }
        amount = 0;
        return false;
    }

    private static bool IsLabel(string label, string expected) =>
        string.Equals(label, expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>Trims, collapses runs of whitespace into one space, and puts accents in composed form.</summary>
    private static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var builder = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var c in text.Normalize(NormalizationForm.FormC).Trim())
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = true;
                continue;
            }
            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }
            builder.Append(c);
        }
        return builder.ToString();
    }
}
