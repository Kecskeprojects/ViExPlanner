using System.Linq.Expressions;

namespace ViExPlanner.DatabaseORM.Interface.Repository;

/// <summary>
/// What the services query and save through. Every repository of one scope shares its DbContext, so
/// changes made with saveChanges: false on several of them are saved together by one SaveChangesAsync.
/// </summary>
internal interface IGenericRepository<TEntity> where TEntity : class
{
    ValueTask<TEntity?> FindByIdAsync(int id);

    Task<TEntity?> FirstOrDefaultAsync(
        Expression<Func<TEntity, bool>> predicate,
        params Expression<Func<TEntity, object>>[]? includes);

    Task<List<TEntity>> GetListAsync(
        Expression<Func<TEntity, bool>>? predicate = null,
        Expression<Func<TEntity, object>>? orderBy = null,
        bool ascending = true,
        params Expression<Func<TEntity, object>>[]? includes);

    Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate);

    Task<int> SaveChangesAsync(bool saveChanges = true);

    Task<int> AddAsync(TEntity item, bool saveChanges = true);

    Task<int> AddAsync(ICollection<TEntity> items, bool saveChanges = true);

    Task<int> RemoveAsync(TEntity item, bool saveChanges = true);

    Task<int> RemoveAsync(ICollection<TEntity> items, bool saveChanges = true);

    Task<int> RemoveAsync(Expression<Func<TEntity, bool>> predicate, bool saveChanges = true);

    Task<int> UpdateAsync(TEntity item, bool saveChanges = true);

    Task<int> UpdateAsync(ICollection<TEntity> items, bool saveChanges = true);
}
