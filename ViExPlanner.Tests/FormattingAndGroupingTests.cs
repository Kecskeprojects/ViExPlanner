using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class FormattingAndGroupingTests
{
    [Theory]
    [InlineData("1177 3016-0123 4567", "1177301601234567")]
    [InlineData(" hu42 1177 3016 ", "HU4211773016")]
    [InlineData(null, "")]
    public void Account_numbers_lose_spaces_and_dashes(string? raw, string expected) =>
        Assert.Equal(expected, AccountNumbers.Normalize(raw));

    [Theory]
    [InlineData("1177301601234567", "11773016-01234567")]
    [InlineData("117730160123456700000000", "11773016-01234567-00000000")]
    [InlineData("HU42117730160123456700000000", "HU42117730160123456700000000")]
    [InlineData("12345", "12345")]
    public void Giro_numbers_are_grouped_by_eight(string number, string expected) =>
        Assert.Equal(expected, AccountNumbers.Format(number));

    [Fact]
    public void The_header_account_list_is_split()
    {
        Assert.Equal(["1111", "2222"], AccountNumbers.SplitList("1111, 2222, 1111"));
    }

    [Theory]
    [InlineData(-48885, "HUF", false, "−48 885 Ft")]
    [InlineData(40000, "HUF", true, "+40 000 Ft")]
    [InlineData(150.25, "eur", false, "150,25 EUR")]
    public void Amounts_are_written_the_Hungarian_way(decimal amount, string currency, bool plus, string expected)
    {
        var text = MoneyText.Format(amount, currency, plus).Replace(' ', ' ').Replace(' ', ' ');
        Assert.Equal(expected, text);
    }

    private static Transaction Tx(string time, decimal amount, string name = "SHOP", string currency = "HUF") => new()
    {
        AccountNumber = "1",
        BankId = time + name,
        Time = DateTime.Parse(time, System.Globalization.CultureInfo.InvariantCulture),
        Amount = amount,
        Currency = currency,
        CounterpartyName = name,
        BookingDate = new DateOnly(2026, 1, 1),
    };

    [Theory]
    [InlineData("2026-11-30 10:00:00", GroupBy.Year, "2026")]
    [InlineData("2026-11-30 10:00:00", GroupBy.Quarter, "2026 Q4")]
    [InlineData("2026-01-01 00:00:00", GroupBy.Quarter, "2026 Q1")]
    [InlineData("2026-12-07 10:00:00", GroupBy.Month, "December 2026")]
    public void Periods_have_readable_names(string time, GroupBy by, string expected) =>
        Assert.Equal(expected, PeriodGrouping.KeyOf(Tx(time, -1), by));

    [Fact]
    public void Periods_come_newest_first_with_totals_per_currency()
    {
        var groups = PeriodGrouping.Group(
            [Tx("2026-11-02 10:00:00", -100), Tx("2026-12-01 10:00:00", -50), Tx("2026-12-05 10:00:00", 20, currency: "EUR")],
            GroupBy.Month);

        Assert.Equal(["December 2026", "November 2026"], groups.Select(g => g.Key));
        Assert.Equal(-50m, groups[0].Totals["HUF"]);
        Assert.Equal(20m, groups[0].Totals["EUR"]);
        Assert.Equal(new DateTime(2026, 12, 5, 10, 0, 0), groups[0].Transactions[0].Time);
    }

    [Fact]
    public void Counterparties_come_by_money_moved()
    {
        var groups = PeriodGrouping.Group(
            [Tx("2026-12-01 10:00:00", -10, "SMALL"), Tx("2026-12-02 10:00:00", -900, "BIG"), Tx("2026-12-03 10:00:00", -5, "SMALL")],
            GroupBy.Counterparty);

        Assert.Equal(["BIG", "SMALL"], groups.Select(g => g.Key));
    }
}
