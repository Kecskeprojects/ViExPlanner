using ViExPlanner.Core.Communication;
using ViExPlanner.DatabaseORM.Interface.Repository;
using ViExPlanner.DatabaseORM.Interface.Service;

namespace ViExPlanner.DatabaseORM.Service;

internal sealed class AccountService(IGenericRepository<Model.Account> repository)
    : GenericService<Model.Account>(repository), IAccountService
{
    public async Task<AccountDirectory> GetAccountsAsync()
    {
        List<Model.Account> accounts = await repository.GetListAsync();

        return new AccountDirectory(MapList<Model.Account, Account>(accounts));
    }

    public async Task SetNameAsync(string accountNumber, string name)
    {
        Model.Account? account = await repository.FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);
        if (account is null)
        {
            _ = await repository.AddAsync(new Model.Account { AccountNumber = accountNumber, Name = name.Trim() });
            return;
        }

        account.Name = name.Trim();
        _ = await repository.SaveChangesAsync();
    }
}
