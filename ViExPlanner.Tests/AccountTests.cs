using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class AccountTests
{
    /// <summary>An account that none of the default sample rows use, as if it had just been opened.</summary>
    private const string NewAccount = "117730160555555500000000";

    [Fact]
    public async Task An_import_adds_the_accounts_it_brings_and_a_second_import_adds_none()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        BankExport export = BankExportReader.Read(SampleExport.Create(), "transactions.xlsx");

        ImportResult first = await database.ImportAsync(export);
        ImportResult second = await database.ImportAsync(export);

        Assert.Equal([SampleExport.MainAccount, SampleExport.EuroAccount], first.NewAccounts);
        Assert.Empty(second.NewAccounts);
        Assert.Equal(
            [SampleExport.MainAccount, SampleExport.EuroAccount],
            (await database.GetAccountsAsync()).All.Select(a => a.AccountNumber));
    }

    [Fact]
    public async Task A_new_account_appears_with_the_first_export_that_has_it()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "first.xlsx"));
        SampleRow row = SampleExport.BookedCardPayment with { Account = NewAccount, BankId = "202612061210000001" };
        BankExport later = BankExportReader.Read(
            SampleExport.Create([row], accounts: [SampleExport.MainAccount, SampleExport.EuroAccount, NewAccount]), "later.xlsx");

        ImportResult result = await database.ImportAsync(later);

        Assert.Equal([NewAccount], result.NewAccounts);
        Assert.Contains((await database.GetAccountsAsync()).All, a => a.AccountNumber == NewAccount && !a.HasName);
        Assert.Contains(await database.GetTransactionsAsync(), t => t.AccountNumber == NewAccount);
    }

    [Fact]
    public async Task An_account_listed_in_the_header_is_kept_even_without_rows()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        BankExport export = BankExportReader.Read(
            SampleExport.Create(accounts: [SampleExport.MainAccount, SampleExport.EuroAccount, NewAccount]), "transactions.xlsx");

        _ = await database.ImportAsync(export);

        AccountDirectory accounts = await database.GetAccountsAsync();
        AccountSummary summary = Assert.Single(AccountSummaries.Build(await database.GetTransactionsAsync(), accounts),
            s => s.AccountNumber == NewAccount);
        Assert.Equal(0, summary.Count);
        Assert.Null(summary.First);
    }

    [Fact]
    public async Task A_name_replaces_the_number_until_it_is_cleared()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "transactions.xlsx"));

        await database.SetAccountNameAsync(SampleExport.EuroAccount, "  Savings  ");
        Assert.Equal("Savings", (await database.GetAccountsAsync()).Label(SampleExport.EuroAccount));

        await database.SetAccountNameAsync(SampleExport.EuroAccount, "");
        Assert.Equal("11773016-07654321-00000000", (await database.GetAccountsAsync()).Label(SampleExport.EuroAccount));
    }

    [Fact]
    public void Named_accounts_come_first_then_the_rest_by_number()
    {
        AccountDirectory accounts = new(
        [
            new Account { AccountNumber = "3" },
            new Account { AccountNumber = "2", Name = "Main" },
            new Account { AccountNumber = "1" },
            new Account { AccountNumber = "4", Name = "Card" },
        ]);

        Assert.Equal(["4", "2", "1", "3"], accounts.All.Select(a => a.AccountNumber));
        Assert.Equal("9", accounts.Label("9"));
    }
}
