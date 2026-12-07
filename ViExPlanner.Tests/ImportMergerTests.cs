using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class ImportMergerTests
{
    private const string Account = SampleExport.MainAccount;
    private const string PendingId = "2026120714362126120714362147";
    private const string BookedId = "202612071436004219";

    private static Transaction Tx(string bankId, string time, decimal amount, string? booked, string name = "PAYPAL *STEAM GAMES", long id = 0) =>
        new()
        {
            Id = id,
            AccountNumber = Account,
            CounterpartyName = name,
            BankId = bankId,
            Time = DateTime.Parse(time, System.Globalization.CultureInfo.InvariantCulture),
            BookingDate = booked is null ? null : DateOnly.Parse(booked, System.Globalization.CultureInfo.InvariantCulture),
            Amount = amount,
            Currency = "HUF",
        };

    private static BankExport Export(IReadOnlyList<Transaction> transactions, string from = "2026-12-01", string to = "2026-12-07",
        string queriedAt = "2026-12-07 20:00:00") =>
        new()
        {
            FileName = "transactions.xlsx",
            SheetName = "Tranzakciók",
            HeaderRow = 15,
            From = DateOnly.Parse(from, System.Globalization.CultureInfo.InvariantCulture),
            To = DateOnly.Parse(to, System.Globalization.CultureInfo.InvariantCulture),
            QueriedAt = DateTime.Parse(queriedAt, System.Globalization.CultureInfo.InvariantCulture),
            Accounts = [Account],
            Transactions = transactions,
        };

    [Fact]
    public void Importing_the_same_rows_again_adds_nothing()
    {
        var rows = new[] { Tx(BookedId, "2026-12-07 14:36:21", -11312, "2026-12-08"), Tx(PendingId, "2026-12-06 10:00:00", -500, null, "OTHER") };
        var stored = rows.Select((t, i) => t with { Id = i + 1 }).ToList();

        var plan = ImportMerger.Plan(stored, Export(rows));

        Assert.Empty(plan.ToInsert);
        Assert.Empty(plan.PendingToRemove);
        Assert.Equal(2, plan.Duplicates);
    }

    [Fact]
    public void A_row_listed_twice_in_one_file_is_stored_once()
    {
        var row = Tx(BookedId, "2026-12-07 14:36:21", -11312, "2026-12-08");

        var plan = ImportMerger.Plan([], Export([row, row]));

        Assert.Single(plan.ToInsert);
        Assert.Equal(1, plan.Duplicates);
    }

    [Fact]
    public void The_booked_version_replaces_the_stored_pending_row()
    {
        var pending = Tx(PendingId, "2026-12-07 14:36:21", -11312, null, id: 7);
        var booked = Tx(BookedId, "2026-12-07 14:36:21", -11312, "2026-12-08");

        var plan = ImportMerger.Plan([pending], Export([booked], to: "2026-12-08", queriedAt: "2026-12-08 09:00:00"));

        Assert.Equal([booked], plan.ToInsert);
        Assert.Equal([7L], plan.PendingToRemove);
        Assert.Equal(1, plan.PendingBooked);
        Assert.Equal(0, plan.PendingDropped);
    }

    [Fact]
    public void A_foreign_currency_payment_is_matched_by_name_when_its_amount_changed_on_booking()
    {
        var pending = Tx(PendingId, "2026-12-06 21:47:33", -3912, null, "PAYPAL *DISCORD", id: 3);
        var booked = Tx(BookedId, "2026-12-06 21:47:33", -3790, "2026-12-08", "PAYPAL *DISCORD");

        var plan = ImportMerger.Plan([pending], Export([booked]));

        Assert.Equal([3L], plan.PendingToRemove);
        Assert.Equal(1, plan.PendingBooked);
    }

    [Fact]
    public void A_pending_row_that_is_still_pending_stays()
    {
        var pending = Tx(PendingId, "2026-12-07 14:36:21", -11312, null, id: 7);

        var plan = ImportMerger.Plan([pending], Export([pending with { Id = 0 }]));

        Assert.Empty(plan.ToInsert);
        Assert.Empty(plan.PendingToRemove);
    }

    [Fact]
    public void A_pending_row_the_bank_no_longer_lists_is_dropped()
    {
        var cancelled = Tx(PendingId, "2026-12-06 10:00:00", -2500, null, id: 9);

        var plan = ImportMerger.Plan([cancelled], Export([]));

        Assert.Equal([9L], plan.PendingToRemove);
        Assert.Equal(1, plan.PendingDropped);
    }

    [Fact]
    public void Pending_rows_stay_when_the_export_ends_before_its_download_day()
    {
        var pending = Tx(PendingId, "2026-12-03 10:00:00", -2500, null, id: 9);

        var plan = ImportMerger.Plan([pending], Export([], to: "2026-12-05", queriedAt: "2026-12-07 09:00:00"));

        Assert.Empty(plan.PendingToRemove);
    }

    [Fact]
    public void Pending_rows_from_before_the_export_period_stay()
    {
        var pending = Tx(PendingId, "2026-11-28 10:00:00", -2500, null, id: 9);

        var plan = ImportMerger.Plan([pending], Export([]));

        Assert.Empty(plan.PendingToRemove);
    }

    [Fact]
    public void An_older_export_does_not_bring_back_a_payment_as_pending()
    {
        var booked = Tx(BookedId, "2026-12-07 14:36:21", -11312, "2026-12-08", id: 4);
        var pendingInOldFile = Tx(PendingId, "2026-12-07 14:36:21", -11312, null);

        var plan = ImportMerger.Plan([booked], Export([pendingInOldFile], to: "2026-12-07", queriedAt: "2026-12-07 18:00:00"));

        Assert.Empty(plan.ToInsert);
        Assert.Equal(1, plan.Duplicates);
    }

    [Fact]
    public void Other_accounts_are_not_touched()
    {
        var otherAccountPending = Tx(PendingId, "2026-12-06 10:00:00", -2500, null, id: 9) with { AccountNumber = SampleExport.EuroAccount };

        var plan = ImportMerger.Plan([otherAccountPending], Export([]));

        Assert.Empty(plan.PendingToRemove);
    }
}
