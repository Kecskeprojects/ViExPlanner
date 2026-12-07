using System.Globalization;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class TransactionFilteringTests
{
    private static readonly Transaction Coffee = Tx("A", "2026-12-03 08:15:00", -1290, "Kávézó Kft.", "Reggeli kávé", booked: true);
    private static readonly Transaction Salary = Tx("A", "2026-11-28 09:00:00", 412000, "Munkáltató Zrt.", "Bér november", booked: true);
    private static readonly Transaction Pending = Tx("A", "2026-12-07 14:36:21", -4990, "SPAR", "", booked: false);
    private static readonly Transaction Euro = Tx("B", "2025-06-01 12:00:00", 150.25m, "", "Megtakarítás", booked: true);

    private static readonly Transaction[] All = [Coffee, Salary, Pending, Euro];

    private static Transaction Tx(string account, string time, decimal amount, string name, string note, bool booked) => new()
    {
        AccountNumber = account,
        BankId = time,
        Time = DateTime.Parse(time, CultureInfo.InvariantCulture),
        BookingDate = booked ? new DateOnly(2026, 12, 1) : null,
        Amount = amount,
        Currency = account == "B" ? "EUR" : "HUF",
        CounterpartyName = name,
        Note = note,
    };

    private static Transaction[] Filter(TransactionFilter filter) => TransactionFiltering.Apply(All, filter).ToArray();

    [Fact]
    public void An_empty_filter_keeps_everything() => Assert.Equal(All, Filter(new TransactionFilter()));

    [Theory]
    [InlineData("kavezo")]
    [InlineData("KÁVÉ")]
    [InlineData("reggeli kft")]
    public void Search_ignores_case_and_accents_and_needs_every_word(string search) =>
        Assert.Equal([Coffee], Filter(new TransactionFilter { Search = search }));

    [Fact]
    public void Search_finds_amounts_without_their_sign() =>
        Assert.Equal([Pending], Filter(new TransactionFilter { Search = "4990" }));

    [Fact]
    public void A_word_that_matches_nothing_hides_everything() =>
        Assert.Empty(Filter(new TransactionFilter { Search = "kávé tesco" }));

    [Fact]
    public void Account_and_year_narrow_the_list()
    {
        Assert.Equal([Euro], Filter(new TransactionFilter { AccountNumber = "B" }));
        Assert.Equal([Euro], Filter(new TransactionFilter { Year = 2025 }));
    }

    [Fact]
    public void Direction_splits_money_in_from_money_out()
    {
        Assert.Equal([Salary, Euro], Filter(new TransactionFilter { Direction = MoneyDirection.MoneyIn }));
        Assert.Equal([Coffee, Pending], Filter(new TransactionFilter { Direction = MoneyDirection.MoneyOut }));
    }

    [Fact]
    public void Status_splits_booked_from_pending()
    {
        Assert.Equal([Pending], Filter(new TransactionFilter { Status = BookingStatus.Pending }));
        Assert.Equal([Coffee, Salary, Euro], Filter(new TransactionFilter { Status = BookingStatus.Booked }));
    }
}
