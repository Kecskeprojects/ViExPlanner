using Mapster;
using ViExPlanner.Core.Communication;

namespace ViExPlanner.DatabaseORM.Mapping;

/// <summary>
/// Mapster mappings between the EF models (DatabaseORM.Model) and Core's records, which the rest of the
/// app works with. Account numbers live on the Account model, so a transaction needs its Account included.
/// </summary>
public static class MappingConfiguration
{
    /// <summary>Registers and compiles every mapping on the given config (GlobalSettings in the app, which Adapt uses)</summary>
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        // Model to Core
        config.NewConfig<Model.Account, Account>().Compile();
        config.NewConfig<Model.Transaction, Transaction>()
            .Map(dest => dest.Id, src => src.TransactionId)
            .Map(dest => dest.AccountNumber, src => src.Account.AccountNumber)
            .Compile();
        config.NewConfig<Model.Import, ImportRecord>()
            .Map(dest => dest.Id, src => src.ImportId)
            .Map(dest => dest.Accounts, src => src.Accounts.Select(account => account.AccountNumber).Order(StringComparer.Ordinal).ToList())
            .Compile();

        // Core to Model: the service links the account and the import through their navigations
        config.NewConfig<Transaction, Model.Transaction>()
            .Ignore(dest => dest.TransactionId)
            .Ignore(dest => dest.ImportId)
            .Ignore(dest => dest.AccountId)
            .Ignore(dest => dest.Account)
            .Ignore(dest => dest.Import)
            .Compile();
    }
}
