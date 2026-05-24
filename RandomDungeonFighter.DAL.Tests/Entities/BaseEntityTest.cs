using RandomDungeonFighter.DAL.Entities;

namespace RandomDungeonFighter.DAL.Tests.Entities;

[TestFixture]
public sealed class BaseEntityTest
{
    private sealed class TestEntity : BaseEntity<int> { }

    [Test]
    public void Id_defaults_to_default_struct_value()
    {
        var entity = new TestEntity();
        Assert.That(entity.Id, Is.EqualTo(0));
    }

    [Test]
    public void Id_can_be_assigned()
    {
        var entity = new TestEntity { Id = 42 };
        Assert.That(entity.Id, Is.EqualTo(42));
    }
}
