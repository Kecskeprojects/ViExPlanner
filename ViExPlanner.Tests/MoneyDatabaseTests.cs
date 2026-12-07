using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class MoneyDatabaseTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "ViExPlannerTests", Guid.NewGuid().ToString("N"));
    private readonly string path;

    public MoneyDatabaseTests()
    {
        path = Path.Combine(folder, "money.db");
        MoneyDatabase.EnsureCreated(path);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void Stored_rows_come_back_unchanged_and_a_second_import_adds_nothing()
    {
        var export = BankExportReader.Read(SampleExport.Create(), "transactions.xlsx");

        var first = MoneyDatabase.Import(path, export, new DateTime(2026, 12, 7, 19, 31, 0));
        var second = MoneyDatabase.Import(path, export, new DateTime(2026, 12, 7, 19, 32, 0));

        Assert.Equal(4, first.Record.Added);
        Assert.Equal(0, second.Record.Added);
        Assert.Equal(4, second.Record.Duplicates);

        var stored = MoneyDatabase.LoadTransactions(path);
        Assert.Equal(4, stored.Count);
        Assert.All(stored, t => Assert.Equal(first.Record.Id, t.ImportId));
        Assert.Equal(
            export.Transactions.OrderBy(t => t.BankId),
            stored.Select(t => t with { Id = 0, ImportId = 0 }).OrderBy(t => t.BankId));
    }

    [Fact]
    public void A_later_export_replaces_the_pending_row_with_the_booked_one()
    {
        MoneyDatabase.Import(path, BankExportReader.Read(SampleExport.Create(), "first.xlsx"), DateTime.Now);
        var booked = SampleExport.PendingCardPayment with { BankId = "202612071436004219", Type = "VÁSÁRLÁS KÁRTYÁVAL", Booked = "2026-12-08" };
        var later = BankExportReader.Read(
            SampleExport.Create([booked], from: "2026-12-08", to: "2026-12-08", queriedAt: "2026-12-08 10:00:00"), "second.xlsx");

        var result = MoneyDatabase.Import(path, later, DateTime.Now);

        Assert.Equal(1, result.Record.PendingBooked);
        var steam = Assert.Single(MoneyDatabase.LoadTransactions(path), t => t.CounterpartyName == "PAYPAL *STEAM GAMES");
        Assert.False(steam.IsPending);
        Assert.Equal("202612071436004219", steam.BankId);
    }

    [Fact]
    public void Imports_are_listed_newest_first()
    {
        MoneyDatabase.Import(path, BankExportReader.Read(SampleExport.Create(), "first.xlsx"), new DateTime(2026, 12, 1));
        MoneyDatabase.Import(path, BankExportReader.Read(SampleExport.Create(), "second.xlsx"), new DateTime(2026, 12, 7));

        var imports = MoneyDatabase.LoadImports(path);

        Assert.Equal(["second.xlsx", "first.xlsx"], imports.Select(i => i.FileName));
        Assert.Equal(new DateOnly(2026, 12, 1), imports[0].From);
        Assert.Equal([SampleExport.MainAccount, SampleExport.EuroAccount], imports[0].Accounts);
    }
}
