using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using ViExPlanner.App.Constants;
using ViExPlanner.Core.Communication;
using ViExPlanner.DatabaseORM.Interface.Service;

namespace ViExPlanner.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IServiceProvider services;

    [ObservableProperty]
    private PageViewModel? currentPage;

    public MainViewModel(IServiceProvider services)
    {
        this.services = services;
        Transactions = new TransactionsViewModel(() => CurrentPage = Import);
        Import = new ImportViewModel(services, AppConstants.DataFolder, ReloadAsync, ReloadAccountsAsync);
        Pages = [Transactions, Import];
    }

    public TransactionsViewModel Transactions { get; }

    public ImportViewModel Import { get; }

    public IReadOnlyList<PageViewModel> Pages { get; }

    /// <summary>Reads money.db and opens the Transactions page, or the Import page while nothing is stored.</summary>
    public async Task LoadAsync()
    {
        await ReloadAsync();
        CurrentPage = Transactions.HasTransactions ? Transactions : Import;
    }

    /// <summary>Files dropped anywhere on the window are imported on the Import page.</summary>
    public async Task ImportDroppedAsync(IReadOnlyList<string> paths)
    {
        CurrentPage = Import;
        await Import.ImportFilesAsync(paths);
    }

    /// <summary>Reads money.db again and refreshes every page.</summary>
    private async Task ReloadAsync()
    {
        List<Transaction> transactions;
        List<ImportRecord> imports;
        AccountDirectory accounts;
        using (IServiceScope scope = services.CreateScope())
        {
            transactions = await scope.ServiceProvider.GetRequiredService<ITransactionService>().GetTransactionsAsync();
            imports = await scope.ServiceProvider.GetRequiredService<IImportService>().GetImportsAsync();
            accounts = await scope.ServiceProvider.GetRequiredService<IAccountService>().GetAccountsAsync();
        }

        Transactions.Load(transactions, accounts);
        Import.Load(transactions, imports, accounts);
    }

    /// <summary>After a rename on the Import page, which keeps its own rows (and the focus in them).</summary>
    private async Task ReloadAccountsAsync()
    {
        using IServiceScope scope = services.CreateScope();
        Transactions.SetAccounts(await scope.ServiceProvider.GetRequiredService<IAccountService>().GetAccountsAsync());
    }
}
