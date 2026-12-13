using ClosedXML.Excel;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

/// <summary>One row of a made-up bank export, every value as the bank writes it (text).</summary>
internal sealed record SampleRow(
    string Account,
    string CounterpartyAccount,
    string Name,
    string Type,
    string Note,
    string Category,
    string BankId,
    string Time,
    string Booked,
    decimal Amount,
    string Currency = "HUF");

/// <summary>Builds an xlsx laid out like the bank's export: query details on top, header on row 15.</summary>
internal static class SampleExport
{
    public const string MainAccount = "117730160123456700000000";
    public const string EuroAccount = "117730160765432100000000";
    public const string PiggyBankAccount = "117730160999999900000000";
    public const int HeaderRow = 15;

    public static readonly string[] Columns =
    [
        BankExportReader.AccountColumn, BankExportReader.CounterpartyAccountColumn, BankExportReader.CounterpartyNameColumn,
        BankExportReader.TypeColumn, BankExportReader.NoteColumn, BankExportReader.CategoryColumn,
        BankExportReader.BankIdColumn, BankExportReader.TimeColumn, BankExportReader.BookingDateColumn,
        BankExportReader.AmountColumn, BankExportReader.CurrencyColumn,
    ];

    public static readonly SampleRow PiggyBankWithdrawal = new(MainAccount, PiggyBankAccount, "PERSELYSZÁMLA 10001",
        "AZONNALI FIZETÉS BANKON BELÜL", "Kifizetés Nyaralás perselyből", "Nem kategorizált",
        "202612071652004213", "2026-12-07 16:52:09", "2026-12-07", 35000);

    public static readonly SampleRow PendingCardPayment = new(MainAccount, "", "PAYPAL *STEAM GAMES", "", "", "Szórakozás",
        "2026120714362126120714362147", "2026-12-07 14:36:21", "", -11312);

    public static readonly SampleRow BookedCardPayment = new(MainAccount, "", "SPAR 0512", "VÁSÁRLÁS KÁRTYÁVAL",
        "2026.12.05 4400112233 SPAR 0512          -ÉRINTŐ", "Élelmiszer",
        "202612051107004211", "2026-12-05 11:07:48", "2026-12-07", -8615);

    public static readonly SampleRow EuroDeposit = new(EuroAccount, "", "Saját számla", "ÁTVEZETÉS", "Megtakarítás", "",
        "202612030900000101", "2026-12-03 09:00:00", "2026-12-03", 150.25m, "EUR");

    public static readonly SampleRow[] DefaultRows = [PiggyBankWithdrawal, PendingCardPayment, BookedCardPayment, EuroDeposit];

    /// <param name="rows">Defaults to <see cref="DefaultRows"/>.</param>
    /// <param name="columnOrder">Indexes into <see cref="Columns"/>, to write the columns in another order.</param>
    /// <param name="adjust">Changes made to the sheet after it is filled.</param>
    /// <param name="accounts">The header's Számlaszám list; defaults to the main and the EUR account.</param>
    public static MemoryStream Create(
        IEnumerable<SampleRow>? rows = null,
        string from = "2026-12-01",
        string to = "2026-12-07",
        string queriedAt = "2026-12-07 19:41:05",
        int[]? columnOrder = null,
        Action<IXLWorksheet>? adjust = null,
        string[]? accounts = null)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Tranzakciók");
        sheet.Cell(1, 1).Value = "Számlatörténet";
        sheet.Cell(3, 1).Value = "Számlaszám";
        sheet.Cell(3, 2).Value = string.Join(", ", accounts ?? [MainAccount, EuroAccount]);
        sheet.Cell(4, 1).Value = "Lekérdezés időpontja";
        sheet.Cell(4, 2).Value = queriedAt;
        sheet.Cell(5, 1).Value = "Lekérdezés kezdete";
        sheet.Cell(5, 2).Value = from;
        sheet.Cell(6, 1).Value = "Lekérdezés vége";
        sheet.Cell(6, 2).Value = to;
        sheet.Cell(7, 1).Value = "Szűrési feltétel";
        sheet.Cell(7, 2).Value = $"dátumtól: {from}\ndátumig: {to}";

        var order = columnOrder ?? Enumerable.Range(0, Columns.Length).ToArray();
        for (var c = 0; c < order.Length; c++)
            sheet.Cell(HeaderRow, c + 1).Value = Columns[order[c]];

        var r = HeaderRow + 1;
        foreach (var row in rows ?? DefaultRows)
        {
            XLCellValue[] values =
            [
                row.Account, row.CounterpartyAccount, row.Name, row.Type, row.Note, row.Category,
                row.BankId, row.Time, row.Booked, row.Amount, row.Currency,
            ];
            for (var c = 0; c < order.Length; c++)
            {
                if (values[order[c]] is { IsText: true } text && text.GetText().Length == 0)
                    continue; // the bank leaves empty fields blank
                sheet.Cell(r, c + 1).Value = values[order[c]];
            }
            r++;
        }

        adjust?.Invoke(sheet);
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
