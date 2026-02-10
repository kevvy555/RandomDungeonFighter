using RandomDungeonFighter.DAL.Abstractions.Repositories;

namespace RandomDungeonFighter.DAL.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(0);
}
