using RandomDungeonFighter.DAL.Repositories;

namespace RandomDungeonFighter.DAL.Tests.Repositories;

[TestFixture]
public sealed class UnitOfWorkTest
{
    [Test]
    public async Task SaveChangesAsync_returns_zero()
    {
        var uow = new UnitOfWork();
        var result = await uow.SaveChangesAsync();
        Assert.That(result, Is.EqualTo(0));
    }
}
