using Microsoft.Extensions.DependencyInjection;
using ViExPlanner.App.Constants;
using ViExPlanner.App.ViewModels;
using ViExPlanner.DatabaseORM;

namespace ViExPlanner.App;

public static class AppStartup
{
    public static ServiceProvider Run()
    {
        IServiceCollection collection = new ServiceCollection();
        ConfigureServices(collection, AppConstants.DatabasePath);

        return collection.BuildServiceProvider();
    }

    /// <summary>
    /// Registers everything the app uses, apart from building the provider (<see cref="Run"/>), so a test or
    /// a screenshot run can point the same registrations at another money.db.
    /// </summary>
    public static void ConfigureServices(IServiceCollection collection, string databasePath)
    {
        DatabaseStartup.ConfigureDatabaseServices(collection, databasePath);

        _ = collection.AddSingleton<MainViewModel>();
    }
}
