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
        Import = new ImportViewModel(databasePath, dataFolder, Reload, ReloadAccounts);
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
        var accounts = MoneyDatabase.LoadAccounts(databasePath);
        Transactions.Load(transactions, accounts);
        Import.Load(transactions, imports, accounts);
    }

    /// <summary>After a rename on the Import page, which keeps its own rows (and the focus in them).</summary>
    private void ReloadAccounts() => Transactions.SetAccounts(MoneyDatabase.LoadAccounts(databasePath));
}
