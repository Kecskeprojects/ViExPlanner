using Microsoft.Extensions.DependencyInjection;
using ViExPlanner.Core.Communication;
using ViExPlanner.DatabaseORM;
using ViExPlanner.DatabaseORM.Interface.Service;

namespace ViExPlanner.Tests;

/// <summary>
/// A money.db in its own temp folder, behind the app's real registrations (<see cref="DatabaseStartup"/>).
/// Each call runs in its own scope, as in the app, so nothing is served from an earlier call's DbContext.
/// </summary>
internal sealed class TestDatabase : IDisposable
{
    private readonly ServiceProvider services;

    private TestDatabase()
    {
        Folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ViExPlannerTests", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(Folder);
        Path = System.IO.Path.Combine(Folder, "money.db");

        ServiceCollection collection = new();
        DatabaseStartup.ConfigureDatabaseServices(collection, Path);
        services = collection.BuildServiceProvider();
    }

    public string Folder { get; }

    public string Path { get; }

    /// <summary>Not prepared yet: no money.db at <see cref="Path"/>.</summary>
    public static TestDatabase CreateEmpty()
    {
        return new TestDatabase();
    }

    /// <summary>Created by the migrations, as on the app's first start.</summary>
    public static async Task<TestDatabase> CreateAsync()
    {
        TestDatabase database = new();
        await database.PrepareAsync();
        return database;
    }

    public Task PrepareAsync()
    {
        return DatabaseStartup.PrepareDatabaseAsync(services);
    }

    public Task<ImportResult> ImportAsync(BankExport export, DateTime? importedAt = null)
    {
        return RunAsync<IImportService, ImportResult>(service => service.ImportAsync(export, importedAt ?? new DateTime(2026, 12, 7, 19, 45, 0)));
    }

    public Task<List<ImportRecord>> GetImportsAsync()
    {
        return RunAsync<IImportService, List<ImportRecord>>(service => service.GetImportsAsync());
    }

    public Task<List<Transaction>> GetTransactionsAsync()
    {
        return RunAsync<ITransactionService, List<Transaction>>(service => service.GetTransactionsAsync());
    }

    public Task<AccountDirectory> GetAccountsAsync()
    {
        return RunAsync<IAccountService, AccountDirectory>(service => service.GetAccountsAsync());
    }

    public async Task SetAccountNameAsync(string accountNumber, string name)
    {
        using IServiceScope scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IAccountService>().SetNameAsync(accountNumber, name);
    }

    public void Dispose()
    {
        services.Dispose();
        Directory.Delete(Folder, recursive: true);
    }

    private async Task<TResult> RunAsync<TService, TResult>(Func<TService, Task<TResult>> call) where TService : notnull
    {
        using IServiceScope scope = services.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }
}
