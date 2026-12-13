money.db is code first: MoneyDbContext and the Model classes are the schema. There are no migrations.

- Built on start: DatabaseStartup.PrepareDatabaseAsync -> EnsureCreated.
- No money.db: every table, key and index is created from OnModelCreating.
- money.db exists: used as it is. EnsureCreated never alters it.
- The catch: a model or context change never reaches an existing money.db.
  - Delete money.db and import the exports again (only account names are typed in by hand).
  - Forgetting this fails at run time ("no such column", "no such table").
- When money.db holds data that can't be re-imported, switch to migrations:
  - Before the change: dotnet ef migrations add Initial (matches today's tables).
  - Mark Initial as applied in the existing file (one row in __EFMigrationsHistory).
  - Then one migration per change; MigrateAsync replaces EnsureCreated.
- SQLite does not enforce HasMaxLength: lengths are documentation.
- decimal, DateTime, DateOnly are TEXT: sum and sort amounts in C#.
