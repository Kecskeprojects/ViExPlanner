using ViExPlanner.Core.Communication;

namespace ViExPlanner.DatabaseORM.Interface.Service;

public interface ITransactionService
{
    /// <summary>Every stored transaction, newest first.</summary>
    Task<List<Transaction>> GetTransactionsAsync();
}
