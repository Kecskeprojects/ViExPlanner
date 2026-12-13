using ViExPlanner.Core.Communication;
using ViExPlanner.Core.Tools;
using ViExPlanner.DatabaseORM.Interface.Repository;
using ViExPlanner.DatabaseORM.Interface.Service;

namespace ViExPlanner.DatabaseORM.Service;

internal sealed class ImportService(
    IGenericRepository<Model.Import> repository,
    IGenericRepository<Model.Transaction> transactionRepository,
    IGenericRepository<Model.Account> accountRepository)
    : GenericService<Model.Import>(repository), IImportService
{
    private readonly IGenericRepository<Model.Transaction> transactionRepository = transactionRepository;
    private readonly IGenericRepository<Model.Account> accountRepository = accountRepository;

    public async Task<ImportResult> ImportAsync(BankExport export, DateTime importedAt)
    {
        List<Model.Transaction> stored = await transactionRepository.GetListAsync(includes: t => t.Account);
        ImportPlan plan = ImportMerger.Plan(MapList<Model.Transaction, Transaction>(stored), export);

        // The header names accounts even when they have no rows in the period
        Dictionary<string, Model.Account> accounts = (await accountRepository.GetListAsync()).ToDictionary(a => a.AccountNumber);
        List<string> newAccounts = [];
        foreach (string accountNumber in export.CoveredAccounts.Order(StringComparer.Ordinal).Concat(export.Transactions.Select(t => t.AccountNumber)))
        {
            if (!accounts.ContainsKey(accountNumber))
            {
                Model.Account account = new() { AccountNumber = accountNumber };
                accounts.Add(accountNumber, account);
                newAccounts.Add(accountNumber);
                _ = await accountRepository.AddAsync(account, saveChanges: false);
            }
        }

        Model.Import import = new()
        {
            FileName = export.FileName,
            ImportedAt = importedAt,
            QueriedAt = export.QueriedAt,
            From = export.From,
            To = export.To,
            RowsRead = export.Transactions.Count,
            Added = plan.ToInsert.Count,
            Duplicates = plan.Duplicates,
            PendingBooked = plan.PendingBooked,
            PendingDropped = plan.PendingDropped,
            Accounts = [.. export.CoveredAccounts.Select(accountNumber => accounts[accountNumber])],
        };
        _ = await repository.AddAsync(import, saveChanges: false);

        HashSet<int> toRemove = [.. plan.PendingToRemove];
        _ = await transactionRepository.RemoveAsync([.. stored.Where(t => toRemove.Contains(t.TransactionId))], saveChanges: false);

        List<Model.Transaction> toInsert = [.. plan.ToInsert.Select(transaction =>
        {
            Model.Transaction row = Map<Transaction, Model.Transaction>(transaction);
            row.Account = accounts[transaction.AccountNumber];
            row.Import = import;
            return row;
        })];
        _ = await transactionRepository.AddAsync(toInsert, saveChanges: false);

        // One SaveChanges, so one database transaction: the import is stored whole or not at all
        _ = await repository.SaveChangesAsync();

        return new ImportResult(Map<Model.Import, ImportRecord>(import), export) { NewAccounts = newAccounts };
    }

    public async Task<List<ImportRecord>> GetImportsAsync()
    {
        List<Model.Import> imports = await repository.GetListAsync(orderBy: i => i.ImportId, ascending: false, includes: i => i.Accounts);

        return MapList<Model.Import, ImportRecord>(imports);
    }
}
