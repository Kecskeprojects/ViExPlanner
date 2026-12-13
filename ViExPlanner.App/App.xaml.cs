using System.IO;
using System.Windows;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using ViExPlanner.App.Constants;
using ViExPlanner.App.ViewModels;
using ViExPlanner.DatabaseORM;

namespace ViExPlanner.App;

public partial class App : Application
{
    private ServiceProvider? services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        services = AppStartup.Run();
        MainViewModel mainViewModel = services.GetRequiredService<MainViewModel>();

        try
        {
            await DatabaseStartup.PrepareDatabaseAsync(services);
            await mainViewModel.LoadAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
            _ = MessageBox.Show($"money.db could not be opened in {AppConstants.DataFolder}.\n\n{exception.Message}",
                "ViExPlanner", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        MainWindow mainWindow = new() { DataContext = mainViewModel };
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        services?.Dispose();
        base.OnExit(e);
    }
}
