using Microsoft.EntityFrameworkCore;
using ViExPlanner.DatabaseORM.Model;

namespace ViExPlanner.DatabaseORM.Context;

/// <summary>money.db. The schema comes from the migrations in Migrations/ (dotnet ef migrations add …).</summary>
public class MoneyDbContext(DbContextOptions<MoneyDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Import> Imports => Set<Import>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<Account>(entity =>
        {
            _ = entity.HasIndex(e => e.AccountNumber).IsUnique();
        });

        _ = modelBuilder.Entity<Import>(entity =>
        {
            _ = entity.HasMany(e => e.Accounts)
                .WithMany(e => e.Imports)
                .UsingEntity<Dictionary<string, object>>(
                    "ImportAccounts",
                    account => account.HasOne<Account>().WithMany().HasForeignKey("AccountId"),
                    import => import.HasOne<Import>().WithMany().HasForeignKey("ImportId"));
        });

        _ = modelBuilder.Entity<Transaction>(entity =>
        {
            _ = entity.HasIndex(e => new { e.AccountId, e.BankId }).IsUnique();
            _ = entity.HasIndex(e => e.Time);

            // Nothing deletes accounts or imports yet; when something does, it must decide about their rows first
            _ = entity.HasOne(e => e.Account)
                .WithMany(e => e.Transactions)
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
            _ = entity.HasOne(e => e.Import)
                .WithMany(e => e.Transactions)
                .HasForeignKey(e => e.ImportId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
