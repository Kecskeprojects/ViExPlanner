using ViExPlanner.Core.Communication;
using ViExPlanner.DatabaseORM.Interface.Repository;
using ViExPlanner.DatabaseORM.Interface.Service;

namespace ViExPlanner.DatabaseORM.Service;

internal sealed class TransactionService(IGenericRepository<Model.Transaction> repository)
    : GenericService<Model.Transaction>(repository), ITransactionService
{
    public async Task<List<Transaction>> GetTransactionsAsync()
    {
        List<Model.Transaction> stored = await repository.GetListAsync(includes: t => t.Account);

        return [.. MapList<Model.Transaction, Transaction>(stored)
            .OrderByDescending(t => t.Time)
            .ThenByDescending(t => t.Id)];
    }
}
