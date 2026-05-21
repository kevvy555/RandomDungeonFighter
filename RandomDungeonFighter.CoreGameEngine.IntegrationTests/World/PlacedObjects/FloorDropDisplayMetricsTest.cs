using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.PlacedObjects;

[TestFixture]
public sealed class FloorDropDisplayMetricsTest
{
    [Test]
    public void ComputeItemHalfExtentTiles_UsesAssemblySpan()
    {
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New());
        var partId = EntityId.New();
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("struct_haft_medium"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 1.0,
            height: 0.2,
            depth: 0.1);

        var half = FloorDropDisplayMetrics.ComputeItemHalfExtentTiles(item);
        var expected = 0.5f * 1.0f / WorldLayoutConstants.DefinitionMetresPerWorldTile;
        Assert.That(half, Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void ComputeBodyPartHalfExtentTiles_TorsoUsesDefaultSpan()
    {
        var half = FloorDropDisplayMetrics.ComputeBodyPartHalfExtentTiles(BodyPartType.Torso);
        var expected = 0.5f * 0.5f / WorldLayoutConstants.DefinitionMetresPerWorldTile;
        Assert.That(half, Is.EqualTo(expected).Within(1e-4f));
    }

    [Test]
    public void ComputeDrawPixels_ScalesWithTileSize()
    {
        var halfTiles = 0.25f;
        var px = FloorDropDisplayMetrics.ComputeDrawPixels(halfTiles, 64f);
        Assert.That(px, Is.EqualTo(32));
    }

    [Test]
    public void ComputeItemHalfExtentTiles_KeyItem_UsesMinimumVisibleHalfExtent()
    {
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New());
        var partId = EntityId.New();
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("key"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.From2D(new RandomDungeonFighter.CoreGameEngine.Items.Common.Transform2D(0, 0, 0, 0.12, 0.12)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.02,
            height: 0.03,
            depth: 0.01);
        item.Tags.Add("key");
        item.Tags.Add("KeyGraphic:1");

        var half = FloorDropDisplayMetrics.ComputeItemHalfExtentTiles(item);
        Assert.That(half, Is.GreaterThanOrEqualTo(FloorDropDisplayMetrics.MinKeyHalfExtentTiles));
    }

    [Test]
    public void IsDungeonKeyItem_True_when_key_tag_present()
    {
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New());
        item.Tags.Add("key");
        Assert.That(FloorDropDisplayMetrics.IsDungeonKeyItem(item), Is.True);
        Assert.That(FloorDropDisplayMetrics.IsDungeonKeyItem(null), Is.False);
    }
}
