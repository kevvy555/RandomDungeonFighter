using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Entities;

[TestFixture]
public sealed class TileTest
{
    [Test]
    public void Grid_setters_update_segment_address()
    {
        var tile = new Tile
        {
            Position = new SpatialCoordinate(new SegmentAddress(1, 2, 3), LocalPosition.Zero)
        };

        tile.GridX = 9;
        tile.GridY = 8;
        tile.LayerDepth = 7;

        Assert.Multiple(() =>
        {
            Assert.That(tile.GridX, Is.EqualTo(9));
            Assert.That(tile.GridY, Is.EqualTo(8));
            Assert.That(tile.LayerDepth, Is.EqualTo(7));
        });
    }

    [Test]
    public void ApplyDamage_opens_tile_when_volume_below_threshold()
    {
        var tile = new Tile
        {
            Durability = 1,
            MaxDurability = 1,
            IsDestructible = true,
            Width = 0.1f,
            Height = 0.1f,
            Depth = 0.1f,
            MaterialId = new DefinitionId("mat_stone")
        };

        var dealt = tile.ApplyDamage(1);

        Assert.Multiple(() =>
        {
            Assert.That(dealt, Is.EqualTo(1).Within(1e-6));
            Assert.That(tile.IsOpen, Is.True);
            Assert.That(tile.IsWalkable, Is.True);
            Assert.That(tile.IsTargetable, Is.False);
            Assert.That(tile.LastRemovedVolume, Is.GreaterThan(0));
        });
    }

    [Test]
    public void ApplyDamage_no_op_when_not_targetable()
    {
        var tile = new Tile { Durability = 0, IsDestructible = false };
        Assert.That(tile.ApplyDamage(5), Is.EqualTo(0));
    }

    [Test]
    public void SurfaceHardness_reflects_material_strength()
    {
        var tile = new Tile { MaterialStrength = 42 };
        Assert.That(tile.SurfaceHardness, Is.EqualTo(42));
        Assert.That(((IDamageable)tile).Kind, Is.EqualTo(DamageableKind.Tile));
    }
}
