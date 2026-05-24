using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Entities;

[TestFixture]
public sealed class PlaceholderEntityTest
{
    [Test]
    public void Constructor_with_xy_sets_position_components()
    {
        var id = EntityId.New();
        var entity = new PlaceholderEntity(id, 3.5f, 7.25f);

        Assert.Multiple(() =>
        {
            Assert.That(entity.Id, Is.EqualTo(id));
            Assert.That(entity.X, Is.EqualTo(3.5f).Within(1e-5f));
            Assert.That(entity.Y, Is.EqualTo(7.25f).Within(1e-5f));
        });
    }

    [Test]
    public void Constructor_with_spatial_coordinate_preserves_position()
    {
        var coord = new SpatialCoordinate(new SegmentAddress(4, 5, 6), new LocalPosition(1, 2, 3));
        var entity = new PlaceholderEntity(EntityId.New(), coord);

        Assert.That(entity.Position, Is.EqualTo(coord));
    }
}
