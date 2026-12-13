using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ViExPlanner.DatabaseORM.Context;

/// <summary>
/// For dotnet ef only (migrations add / script), which has no app to ask for the database path.
/// Run from the solution folder: dotnet ef migrations add Name --project ViExPlanner.DatabaseORM
/// </summary>
internal sealed class MoneyDbContextFactory : IDesignTimeDbContextFactory<MoneyDbContext>
{
    public MoneyDbContext CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<MoneyDbContext> options = new();
        _ = options.UseSqlite(DatabaseStartup.ConnectionString("design-time.db"));
        return new MoneyDbContext(options.Options);
    }
}
