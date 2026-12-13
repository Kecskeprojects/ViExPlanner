using Microsoft.EntityFrameworkCore;
using ViExPlanner.DatabaseORM.Model;

namespace ViExPlanner.DatabaseORM.Context;

/// <summary>
/// money.db, code first: this context is the whole schema, and the first start creates it (see README.txt beside this file).
/// SQLite stores everything here as INTEGER or TEXT: decimal, DateTime and DateOnly become TEXT, so amounts are summed
/// and sorted in C#, never in SQL. SQLite does not enforce the lengths; they say how long a value is expected to be.
/// </summary>
public class MoneyDbContext(DbContextOptions<MoneyDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Import> Imports => Set<Import>();

    public DbSet<ImportAccount> ImportAccounts => Set<ImportAccount>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // My own accounts. An import adds the ones it brings; the name is set on the Import page
        _ = modelBuilder.Entity<Account>(entity =>
        {
            _ = entity.ToTable("Account");
            _ = entity.HasKey(e => e.AccountId).HasName("PK_Account_AccountId");
            _ = entity.HasIndex(e => e.AccountNumber, "UQ_Account_AccountNumber").IsUnique();

            _ = entity.Property(e => e.AccountId).HasColumnName("AccountId").HasColumnType("INTEGER").ValueGeneratedOnAdd();
            // Without spaces or dashes: 16 or 24 digits today, 34 fits an IBAN
            _ = entity.Property(e => e.AccountNumber).HasColumnName("AccountNumber").HasColumnType("TEXT").HasMaxLength(34).IsRequired();
            // Empty until a name is given
            _ = entity.Property(e => e.Name).HasColumnName("Name").HasColumnType("TEXT").HasMaxLength(100).IsRequired();
        });

        // One imported export file, with what importing it changed
        _ = modelBuilder.Entity<Import>(entity =>
        {
            _ = entity.ToTable("Import");
            _ = entity.HasKey(e => e.ImportId).HasName("PK_Import_ImportId");

            _ = entity.Property(e => e.ImportId).HasColumnName("ImportId").HasColumnType("INTEGER").ValueGeneratedOnAdd();
            _ = entity.Property(e => e.FileName).HasColumnName("FileName").HasColumnType("TEXT").HasMaxLength(260).IsRequired();
            _ = entity.Property(e => e.ImportedAt).HasColumnName("ImportedAt").HasColumnType("TEXT").IsRequired();
            // Lekérdezés időpontja, kezdete, vége: missing from an export that lacks the rows above its header
            _ = entity.Property(e => e.QueriedAt).HasColumnName("QueriedAt").HasColumnType("TEXT");
            _ = entity.Property(e => e.From).HasColumnName("From").HasColumnType("TEXT");
            _ = entity.Property(e => e.To).HasColumnName("To").HasColumnType("TEXT");
            _ = entity.Property(e => e.RowsRead).HasColumnName("RowsRead").HasColumnType("INTEGER").IsRequired();
            _ = entity.Property(e => e.Added).HasColumnName("Added").HasColumnType("INTEGER").IsRequired();
            _ = entity.Property(e => e.Duplicates).HasColumnName("Duplicates").HasColumnType("INTEGER").IsRequired();
            _ = entity.Property(e => e.PendingBooked).HasColumnName("PendingBooked").HasColumnType("INTEGER").IsRequired();
            _ = entity.Property(e => e.PendingDropped).HasColumnName("PendingDropped").HasColumnType("INTEGER").IsRequired();

            _ = entity.HasMany(e => e.Accounts)
                .WithMany(e => e.Imports)
                .UsingEntity<ImportAccount>(
                    importAccount => importAccount.HasOne(e => e.Account)
                        .WithMany()
                        .HasForeignKey(e => e.AccountId)
                        .OnDelete(DeleteBehavior.Cascade)
                        .HasConstraintName("FK_ImportAccount_Account"),
                    importAccount => importAccount.HasOne(e => e.Import)
                        .WithMany()
                        .HasForeignKey(e => e.ImportId)
                        .OnDelete(DeleteBehavior.Cascade)
                        .HasConstraintName("FK_ImportAccount_Import"));
        });

        // Which accounts an export covered: named above its header, else those in its rows
        _ = modelBuilder.Entity<ImportAccount>(entity =>
        {
            _ = entity.ToTable("ImportAccount");
            _ = entity.HasKey(e => new { e.ImportId, e.AccountId }).HasName("PK_ImportAccount_ImportId_AccountId");
            _ = entity.HasIndex(e => e.AccountId, "IX_ImportAccount_AccountId");

            _ = entity.Property(e => e.ImportId).HasColumnName("ImportId").HasColumnType("INTEGER").IsRequired();
            _ = entity.Property(e => e.AccountId).HasColumnName("AccountId").HasColumnType("INTEGER").IsRequired();
        });

        // One row of a bank export (the bank's column names are in Core.Communication.Transaction)
        _ = modelBuilder.Entity<Transaction>(entity =>
        {
            _ = entity.ToTable("Transaction");
            _ = entity.HasKey(e => e.TransactionId).HasName("PK_Transaction_TransactionId");
            // The bank's id is unique per account only. A pending row's id changes when the bank books it
            _ = entity.HasIndex(e => new { e.AccountId, e.BankId }, "UQ_Transaction_AccountId_BankId").IsUnique();
            _ = entity.HasIndex(e => e.Time, "IX_Transaction_Time");
            _ = entity.HasIndex(e => e.ImportId, "IX_Transaction_ImportId");

            _ = entity.Property(e => e.TransactionId).HasColumnName("TransactionId").HasColumnType("INTEGER").ValueGeneratedOnAdd();
            // The import that stored the row
            _ = entity.Property(e => e.ImportId).HasColumnName("ImportId").HasColumnType("INTEGER").IsRequired();
            _ = entity.Property(e => e.AccountId).HasColumnName("AccountId").HasColumnType("INTEGER").IsRequired();
            // The text columns are empty, not null, when the export leaves the cell empty
            _ = entity.Property(e => e.CounterpartyAccount).HasColumnName("CounterpartyAccount").HasColumnType("TEXT").HasMaxLength(100).IsRequired();
            _ = entity.Property(e => e.CounterpartyName).HasColumnName("CounterpartyName").HasColumnType("TEXT").HasMaxLength(200).IsRequired();
            _ = entity.Property(e => e.TransactionType).HasColumnName("TransactionType").HasColumnType("TEXT").HasMaxLength(100).IsRequired();
            _ = entity.Property(e => e.Note).HasColumnName("Note").HasColumnType("TEXT").HasMaxLength(500).IsRequired();
            _ = entity.Property(e => e.BankCategory).HasColumnName("BankCategory").HasColumnType("TEXT").HasMaxLength(100).IsRequired();
            // Booked: 18 digits, pending: 28
            _ = entity.Property(e => e.BankId).HasColumnName("BankId").HasColumnType("TEXT").HasMaxLength(32).IsRequired();
            _ = entity.Property(e => e.Time).HasColumnName("Time").HasColumnType("TEXT").IsRequired();
            // Null while the transaction is pending
            _ = entity.Property(e => e.BookingDate).HasColumnName("BookingDate").HasColumnType("TEXT");
            _ = entity.Property(e => e.Amount).HasColumnName("Amount").HasColumnType("TEXT").IsRequired();
            // ISO 4217 code: HUF, EUR
            _ = entity.Property(e => e.Currency).HasColumnName("Currency").HasColumnType("TEXT").HasMaxLength(3).IsRequired();

            // Nothing deletes accounts or imports yet; when something does, it must decide about their rows first
            _ = entity.HasOne(e => e.Account)
                .WithMany(e => e.Transactions)
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Transaction_Account");
            _ = entity.HasOne(e => e.Import)
                .WithMany(e => e.Transactions)
                .HasForeignKey(e => e.ImportId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Transaction_Import");
        });
    }
}
