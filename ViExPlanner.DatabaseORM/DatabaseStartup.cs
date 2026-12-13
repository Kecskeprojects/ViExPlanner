using Mapster;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ViExPlanner.DatabaseORM.Context;
using ViExPlanner.DatabaseORM.Interface.Repository;
using ViExPlanner.DatabaseORM.Interface.Service;
using ViExPlanner.DatabaseORM.Mapping;
using ViExPlanner.DatabaseORM.Repository;
using ViExPlanner.DatabaseORM.Service;

namespace ViExPlanner.DatabaseORM;

/// <summary>Registers the database layer (DbContext, repository, services) and prepares money.db.</summary>
public static class DatabaseStartup
{
    // Once per process: the tests build several service providers, in parallel
    private static readonly Lazy<bool> mappingsRegistered = new(() =>
    {
        MappingConfiguration.RegisterMappings(TypeAdapterConfig.GlobalSettings);
        return true;
    });

    public static void ConfigureDatabaseServices(IServiceCollection services, string databasePath)
    {
        _ = mappingsRegistered.Value;

        _ = services.AddDbContext<MoneyDbContext>(options => options.UseSqlite(ConnectionString(databasePath)));

        _ = services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        _ = services.AddScoped<IAccountService, AccountService>();
        _ = services.AddScoped<IImportService, ImportService>();
        _ = services.AddScoped<ITransactionService, TransactionService>();
    }

    /// <summary>
    /// Creates money.db (and its folder) from <see cref="MoneyDbContext"/> when there is none. An existing money.db is
    /// used as it is, even when the model has changed since: see Context/README.txt.
    /// </summary>
    public static async Task PrepareDatabaseAsync(IServiceProvider services)
    {
        using IServiceScope scope = services.CreateScope();
        MoneyDbContext context = scope.ServiceProvider.GetRequiredService<MoneyDbContext>();

        // SQLite creates the file, but not the folder it is in
        string path = Path.GetFullPath(new SqliteConnectionStringBuilder(context.Database.GetConnectionString()).DataSource);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        _ = await context.Database.EnsureCreatedAsync();
    }

    /// <summary>
    /// Without pooling, every connection closes the file when it is disposed, so the data folder can be
    /// copied (backed up) while the app runs.
    /// </summary>
    private static string ConnectionString(string databasePath)
    {
        return new SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false }.ToString();
    }
}
