using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Adapters;

[TestFixture]
public sealed class WorldAdapterTest
{
    [Test]
    public void CreateEntity_xy_sets_placeholder_position()
    {
        var id = EntityId.New();
        var entity = WorldAdapter.CreateEntity(id, 2.5f, 3.5f);

        Assert.Multiple(() =>
        {
            Assert.That(entity, Is.InstanceOf<PlaceholderEntity>());
            Assert.That(entity.Id, Is.EqualTo(id));
            Assert.That(entity.X, Is.EqualTo(2.5f).Within(1e-5f));
            Assert.That(entity.Y, Is.EqualTo(3.5f).Within(1e-5f));
        });
    }

    [Test]
    public void CreateEntity_coordinate_uses_spatial_position()
    {
        var id = EntityId.New();
        var coord = new SpatialCoordinate(1, 2, 0, 4f, 5f, 0f);
        var entity = WorldAdapter.CreateEntity(id, coord);

        Assert.Multiple(() =>
        {
            Assert.That(entity.Position.Segment, Is.EqualTo(coord.Segment));
            Assert.That(entity.Position.Local.X, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(entity.Position.Local.Y, Is.EqualTo(5f).Within(1e-5f));
        });
    }
}
