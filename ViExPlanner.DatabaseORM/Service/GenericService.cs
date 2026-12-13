using Mapster;
using ViExPlanner.DatabaseORM.Interface.Repository;

namespace ViExPlanner.DatabaseORM.Service;

/// <summary>
/// Base class of the services. They take and return Core's records (mapped with
/// <see cref="Mapping.MappingConfiguration"/>), never the EF models.
/// </summary>
internal abstract class GenericService<TEntity>(IGenericRepository<TEntity> repository) where TEntity : class
{
    protected readonly IGenericRepository<TEntity> repository = repository;

    protected static List<TResource> MapList<TData, TResource>(List<TData> data)
    {
        return data.Adapt<List<TResource>>();
    }

    protected static TResource Map<TData, TResource>(TData data) where TData : notnull
    {
        return data.Adapt<TResource>();
    }
}
