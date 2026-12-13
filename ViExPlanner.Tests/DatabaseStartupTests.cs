using ViExPlanner.Core.Tools;

namespace ViExPlanner.Tests;

public sealed class DatabaseStartupTests
{
    [Fact]
    public async Task The_first_start_creates_money_db()
    {
        using TestDatabase database = TestDatabase.CreateEmpty();

        await database.PrepareAsync();

        Assert.True(File.Exists(database.Path));
        Assert.Empty(await database.GetTransactionsAsync());
    }

    [Fact]
    public async Task A_later_start_keeps_what_is_stored()
    {
        using TestDatabase database = await TestDatabase.CreateAsync();
        _ = await database.ImportAsync(BankExportReader.Read(SampleExport.Create(), "transactions.xlsx"));

        await database.PrepareAsync();

        Assert.Equal(4, (await database.GetTransactionsAsync()).Count);
    }
}
