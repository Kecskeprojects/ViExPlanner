using ViExPlanner.Core.Communication;

namespace ViExPlanner.DatabaseORM.Interface.Service;

public interface IAccountService
{
    /// <summary>Every account in money.db, named or not.</summary>
    Task<AccountDirectory> GetAccountsAsync();

    /// <summary>Gives an account its short name. An empty name removes it, so the number shows again.</summary>
    Task SetNameAsync(string accountNumber, string name);
}
