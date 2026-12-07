using CommunityToolkit.Mvvm.ComponentModel;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly string databasePath;

    [ObservableProperty]
    private PageViewModel? currentPage;

    public MainViewModel(string databasePath, string dataFolder)
    {
        this.databasePath = databasePath;
        Transactions = new TransactionsViewModel(() => CurrentPage = Import);
        Import = new ImportViewModel(databasePath, dataFolder, Reload);
        Pages = [Transactions, Import];
        Reload();
        CurrentPage = Transactions.HasTransactions ? Transactions : Import;
    }

    public TransactionsViewModel Transactions { get; }

    public ImportViewModel Import { get; }

    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>Files dropped anywhere on the window are imported on the Import page.</summary>
    public async Task ImportDroppedAsync(IReadOnlyList<string> paths)
    {
        CurrentPage = Import;
        await Import.ImportFilesAsync(paths);
    }

    /// <summary>Reads money.db again and refreshes every page.</summary>
    private void Reload()
    {
        var transactions = MoneyDatabase.LoadTransactions(databasePath);
        var imports = MoneyDatabase.LoadImports(databasePath);
        Transactions.Load(transactions);
        Import.Load(transactions, imports);
    }
}
