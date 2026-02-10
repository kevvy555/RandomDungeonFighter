using RandomDungeonFighter.DAL.Abstractions.Repositories;

namespace RandomDungeonFighter.DAL.Repositories;

public abstract class Repository<TEntity, TKey> : IRepository<TEntity, TKey>
    where TEntity : class
{
    public abstract Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);
    public abstract Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken = default);

    public abstract Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);
    public abstract void Update(TEntity entity);
    public abstract void Remove(TEntity entity);
}
