using System.IO;
using System.Windows;
using Microsoft.Data.Sqlite;
using ViExPlanner.App.Tools;
using ViExPlanner.App.ViewModels;
using ViExPlanner.Core.Tools;

namespace ViExPlanner.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            MoneyDatabase.EnsureCreated(AppPaths.DatabasePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
            MessageBox.Show($"money.db could not be opened in {AppPaths.DataFolder}.\n\n{exception.Message}",
                "ViExPlanner", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        new MainWindow { DataContext = new MainViewModel(AppPaths.DatabasePath, AppPaths.DataFolder) }.Show();
    }
}
