using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class BankExportReaderTests
{
    private static BankExport Read(Stream stream) => BankExportReader.Read(stream, "transactions.xlsx");

    [Fact]
    public void Finds_the_header_and_the_query_details_above_it()
    {
        var export = Read(SampleExport.Create());

        Assert.Equal(SampleExport.HeaderRow, export.HeaderRow);
        Assert.Equal("Tranzakciók", export.SheetName);
        Assert.Equal(new DateTime(2026, 12, 7, 19, 41, 5), export.QueriedAt);
        Assert.Equal(new DateOnly(2026, 12, 1), export.From);
        Assert.Equal(new DateOnly(2026, 12, 7), export.To);
        Assert.Equal([SampleExport.MainAccount, SampleExport.EuroAccount], export.Accounts);
        Assert.True(export.CoversQueryDay);
        Assert.Equal(4, export.Transactions.Count);
        Assert.Empty(export.Warnings);
    }

    [Fact]
    public void Reads_every_column_of_a_booked_row()
    {
        var spar = Read(SampleExport.Create()).Transactions.Single(t => t.CounterpartyName == "SPAR 0512");

        Assert.Equal(SampleExport.MainAccount, spar.AccountNumber);
        Assert.Equal("", spar.CounterpartyAccount);
        Assert.Equal("VÁSÁRLÁS KÁRTYÁVAL", spar.TransactionType);
        Assert.Equal("2026.12.05 4400112233 SPAR 0512 -ÉRINTŐ", spar.Note); // runs of spaces collapsed
        Assert.Equal("Élelmiszer", spar.BankCategory);
        Assert.Equal("202612051107004211", spar.BankId);
        Assert.Equal(new DateTime(2026, 12, 5, 11, 7, 48), spar.Time);
        Assert.Equal(new DateOnly(2026, 12, 7), spar.BookingDate);
        Assert.Equal(-8615m, spar.Amount);
        Assert.Equal("HUF", spar.Currency);
        Assert.False(spar.IsPending);
    }

    [Fact]
    public void A_row_without_booking_date_is_pending_and_keeps_its_long_id()
    {
        var steam = Read(SampleExport.Create()).Transactions.Single(t => t.CounterpartyName == "PAYPAL *STEAM GAMES");

        Assert.True(steam.IsPending);
        Assert.Null(steam.BookingDate);
        Assert.Equal("2026120714362126120714362147", steam.BankId);
        Assert.Equal("", steam.TransactionType);
    }

    [Fact]
    public void Reads_piggy_bank_account_and_foreign_currency()
    {
        var transactions = Read(SampleExport.Create()).Transactions;

        Assert.Equal(SampleExport.PiggyBankAccount, transactions.Single(t => t.Amount == 35000m).CounterpartyAccount);
        var euro = transactions.Single(t => t.Currency == "EUR");
        Assert.Equal(150.25m, euro.Amount);
        Assert.Equal(SampleExport.EuroAccount, euro.AccountNumber);
    }

    [Fact]
    public void An_amount_reads_as_the_cell_shows_it_not_as_its_binary_double()
    {
        // 1234.56 has no exact double; since .NET 11 a plain (decimal) cast keeps the binary tail
        SampleRow row = SampleExport.EuroDeposit with { Amount = 1234.56m };

        Assert.Equal(1234.56m, Assert.Single(Read(SampleExport.Create([row])).Transactions).Amount);
    }

    [Fact]
    public void An_account_number_stored_as_a_number_is_read_but_reported()
    {
        var stream = SampleExport.Create(adjust: sheet => sheet.Cell(SampleExport.HeaderRow + 1, 1).Value = 117730160123456700000000d);

        var export = Read(stream);

        var warning = Assert.Single(export.Warnings);
        Assert.Equal(SampleExport.HeaderRow + 1, warning.Row);
        Assert.Contains("stored as a number", warning.Message, StringComparison.Ordinal);
        Assert.Equal(4, export.Transactions.Count);
    }

    [Fact]
    public void Columns_in_another_order_are_matched_by_name()
    {
        var reversed = Enumerable.Range(0, SampleExport.Columns.Length).Reverse().ToArray();

        var normal = Read(SampleExport.Create()).Transactions;
        var shuffled = Read(SampleExport.Create(columnOrder: reversed)).Transactions;

        Assert.Equal(normal, shuffled);
    }

    [Fact]
    public void A_row_with_an_unreadable_time_is_skipped_with_a_warning()
    {
        var broken = SampleExport.BookedCardPayment with { Time = "yesterday" };

        var export = Read(SampleExport.Create([SampleExport.PiggyBankWithdrawal, broken]));

        Assert.Single(export.Transactions);
        Assert.Contains("Skipped", Assert.Single(export.Warnings).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_repeated_bank_id_on_one_account_is_reported()
    {
        var repeat = SampleExport.BookedCardPayment with { BankId = SampleExport.PiggyBankWithdrawal.BankId };
        var otherAccount = SampleExport.EuroDeposit with { BankId = SampleExport.PiggyBankWithdrawal.BankId };

        var export = Read(SampleExport.Create([SampleExport.PiggyBankWithdrawal, repeat, otherAccount]));

        Assert.Equal(3, export.Transactions.Count);
        var warning = Assert.Single(export.Warnings);
        Assert.Equal(SampleExport.HeaderRow + 2, warning.Row);
        Assert.Contains($"row {SampleExport.HeaderRow + 1}", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_workbook_without_the_bank_columns_is_refused()
    {
        var stream = SampleExport.Create(adjust: sheet => sheet.Row(SampleExport.HeaderRow).Clear());

        Assert.Throws<InvalidDataException>(() => Read(stream));
    }
}
