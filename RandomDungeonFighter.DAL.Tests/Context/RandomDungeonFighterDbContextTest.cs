using RandomDungeonFighter.DAL.Context;

namespace RandomDungeonFighter.DAL.Tests.Context;

[TestFixture]
public sealed class RandomDungeonFighterDbContextTest
{
    [Test]
    public void Constructs_without_error()
    {
        Assert.That(new RandomDungeonFighterDbContext(), Is.Not.Null);
    }
}
