using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class ImportServiceTests
{
    [Fact]
    public async Task Stored_rows_come_back_unchanged_and_a_second_import_adds_nothing()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        BankExport export = BankExportReader.Read(SampleExport.Create(), "transactions.xlsx");

        ImportResult first = await database.ImportAsync(export, new DateTime(2026, 12, 7, 19, 31, 0));
        ImportResult second = await database.ImportAsync(export, new DateTime(2026, 12, 7, 19, 32, 0));

        Assert.Equal(4, first.Record.Added);
        Assert.Equal(0, second.Record.Added);
        Assert.Equal(4, second.Record.Duplicates);

        List<Transaction> stored = await database.GetTransactionsAsync();
        Assert.Equal(4, stored.Count);
        Assert.All(stored, t => Assert.Equal(first.Record.Id, t.ImportId));
        Assert.Equal(
            export.Transactions.OrderBy(t => t.BankId),
            stored.Select(t => t with { Id = 0, ImportId = 0 }).OrderBy(t => t.BankId));
    }

    [Fact]
    public async Task Transactions_come_back_newest_first()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "transactions.xlsx"));

        List<Transaction> stored = await database.GetTransactionsAsync();

        Assert.Equal(stored.OrderByDescending(t => t.Time), stored);
    }

    [Fact]
    public async Task A_later_export_replaces_the_pending_row_with_the_booked_one()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "first.xlsx"));
        SampleRow booked = SampleExport.PendingCardPayment with { BankId = "202612071436004219", Type = "VÁSÁRLÁS KÁRTYÁVAL", Booked = "2026-12-08" };
        BankExport later = BankExportReader.Read(
            SampleExport.Create([booked], from: "2026-12-08", to: "2026-12-08", queriedAt: "2026-12-08 10:00:00"), "second.xlsx");

        ImportResult result = await database.ImportAsync(later);

        Assert.Equal(1, result.Record.PendingBooked);
        Transaction steam = Assert.Single(await database.GetTransactionsAsync(), t => t.CounterpartyName == "PAYPAL *STEAM GAMES");
        Assert.False(steam.IsPending);
        Assert.Equal("202612071436004219", steam.BankId);
        Assert.Equal(result.Record.Id, steam.ImportId);
    }

    [Fact]
    public async Task Imports_are_listed_newest_first_with_their_accounts()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "first.xlsx"), new DateTime(2026, 12, 1));
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "second.xlsx"), new DateTime(2026, 12, 7));

        List<ImportRecord> imports = await database.GetImportsAsync();

        Assert.Equal(["second.xlsx", "first.xlsx"], imports.Select(i => i.FileName));
        Assert.Equal(new DateTime(2026, 12, 7), imports[0].ImportedAt);
        Assert.Equal(new DateOnly(2026, 12, 1), imports[0].From);
        Assert.Equal([SampleExport.MainAccount, SampleExport.EuroAccount], imports[0].Accounts);
    }

    [Fact]
    public async Task The_file_is_not_left_open_between_calls()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "transactions.xlsx"));
        _ = await database.GetTransactionsAsync();

        // A backup copies the data folder while the app runs; an open file could not be moved
        string moved = database.Path + ".moved";
        File.Move(database.Path, moved);
        File.Move(moved, database.Path);
    }
}
