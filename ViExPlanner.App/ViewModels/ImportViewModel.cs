using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using ViExPlanner.App.Communication;
using ViExPlanner.App.Tools;
using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App.ViewModels;

public sealed partial class ImportViewModel : PageViewModel
{
    private readonly string databasePath;
    private readonly Action reload;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BrowseCommand))]
    private bool isBusy;

    [ObservableProperty]
    private string status = "";

    public ImportViewModel(string databasePath, string dataFolder, Action reload)
    {
        this.databasePath = databasePath;
        this.reload = reload;
        DataFolder = dataFolder;
    }

    public override string Title => "Import";

    public override string Glyph => "";

    public string DataFolder { get; }

    /// <summary>What happened to each file imported since the app started, newest first.</summary>
    public ObservableCollection<ImportOutcome> Outcomes { get; } = [];

    public ObservableCollection<AccountRow> Accounts { get; } = [];

    public ObservableCollection<ImportHistoryRow> History { get; } = [];

    public bool HasNoAccounts => Accounts.Count == 0;

    public bool HasNoHistory => History.Count == 0;

    public void Load(IReadOnlyList<Transaction> transactions, IReadOnlyList<ImportRecord> imports)
    {
        Accounts.ReplaceAll(AccountSummaries.Build(transactions).Select(AccountRow.From));
        History.ReplaceAll(imports.Select(ImportHistoryRow.From));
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
                Outcomes.Insert(0, await Task.Run(() => ImportFile(path)));
            }
            reload();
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

    private ImportOutcome ImportFile(string path)
    {
        var fileName = Path.GetFileName(path);
        try
        {
            var export = BankExportReader.Read(path);
            return ImportOutcome.From(MoneyDatabase.Import(databasePath, export, DateTime.Now));
        }
        // Whatever goes wrong with one file (not a workbook, no transaction sheet, locked, database
        // error) is shown on that file's card; the other files are still imported.
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return ImportOutcome.Failed(fileName, exception.Message);
        }
    }
}
