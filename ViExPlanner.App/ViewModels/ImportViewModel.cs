using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using ViExPlanner.App.Communication;
using ViExPlanner.App.Tools;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;
using ViExPlanner.DatabaseORM.Interface.Service;

namespace ViExPlanner.App.ViewModels;

public sealed partial class ImportViewModel : PageViewModel
{
    private readonly IServiceProvider services;
    private readonly Func<Task> reload;
    private readonly Func<Task> accountsRenamed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BrowseCommand))]
    private bool isBusy;

    [ObservableProperty]
    private string status = "";

    /// <param name="reload">Reads money.db again and refreshes every page (after an import).</param>
    /// <param name="accountsRenamed">Refreshes the other pages' account names; this page already shows them.</param>
    public ImportViewModel(IServiceProvider services, string dataFolder, Func<Task> reload, Func<Task> accountsRenamed)
    {
        this.services = services;
        this.reload = reload;
        this.accountsRenamed = accountsRenamed;
        DataFolder = dataFolder;
    }

    public override string Title => "Import";

    public override string Glyph => "";

    public string DataFolder { get; }

    /// <summary>What happened to each file imported since the app started, newest first.</summary>
    public ObservableCollection<ImportOutcome> Outcomes { get; } = [];

    public ObservableCollection<AccountRowViewModel> Accounts { get; } = [];

    public ObservableCollection<ImportHistoryRow> History { get; } = [];

    public bool HasAccounts => Accounts.Count > 0;

    public bool HasNoAccounts => Accounts.Count == 0;

    public bool HasNoHistory => History.Count == 0;

    public void Load(IReadOnlyList<Transaction> transactions, IReadOnlyList<ImportRecord> imports, AccountDirectory accounts)
    {
        Accounts.ReplaceAll(AccountSummaries.Build(transactions, accounts).Select(summary => new AccountRowViewModel(summary, SaveNameAsync)));
        History.ReplaceAll(imports.Select(ImportHistoryRow.From));
        OnPropertyChanged(nameof(HasAccounts));
        OnPropertyChanged(nameof(HasNoAccounts));
        OnPropertyChanged(nameof(HasNoHistory));
    }

    /// <summary>Imports the files one after another, then reloads every page once.</summary>
    public async Task ImportFilesAsync(IReadOnlyList<string> paths)
    {
        if (IsBusy || paths.Count == 0)
            return;

        IsBusy = true;
        try
        {
            foreach (var path in paths)
            {
                Status = $"Importing {Path.GetFileName(path)}…";
                Outcomes.Insert(0, await Task.Run(() => ImportFileAsync(path)));
            }
            await reload();
        }
        finally
        {
            Status = "";
            IsBusy = false;
        }
    }

    private bool CanBrowse() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanBrowse))]
    private async Task BrowseAsync()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import bank exports",
            Filter = "Excel workbooks (*.xlsx)|*.xlsx|All files (*.*)|*.*",
            Multiselect = true,
        };
        if (dialog.ShowDialog() == true)
            await ImportFilesAsync(dialog.FileNames);
    }

    [RelayCommand]
    private void OpenDataFolder() =>
        Process.Start(new ProcessStartInfo { FileName = DataFolder, UseShellExecute = true });

    private async Task<ImportOutcome> ImportFileAsync(string path)
    {
        string fileName = Path.GetFileName(path);
        try
        {
            BankExport export = BankExportReader.Read(path);
            using IServiceScope scope = services.CreateScope();
            ImportResult result = await scope.ServiceProvider.GetRequiredService<IImportService>().ImportAsync(export, DateTime.Now);
            AccountDirectory accounts = await scope.ServiceProvider.GetRequiredService<IAccountService>().GetAccountsAsync();
            return ImportOutcome.From(result, accounts);
        }
        // Whatever goes wrong with one file (not a workbook, no transaction sheet, locked, database
        // error) is shown on that file's card; the other files are still imported.
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return ImportOutcome.Failed(fileName, exception.InnerException?.Message ?? exception.Message);
        }
    }

    /// <returns>False when the name could not be saved; the row then shows why.</returns>
    private async Task<bool> SaveNameAsync(AccountRowViewModel row, string name)
    {
        try
        {
            using (IServiceScope scope = services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<IAccountService>().SetNameAsync(row.AccountNumber, name);
            }
            await accountsRenamed();
            return true;
        }
        // Called from a property setter, so nothing may escape: a database error is shown on the row
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            row.Error = $"Not saved: {exception.InnerException?.Message ?? exception.Message}";
            return false;
        }
    }
}
