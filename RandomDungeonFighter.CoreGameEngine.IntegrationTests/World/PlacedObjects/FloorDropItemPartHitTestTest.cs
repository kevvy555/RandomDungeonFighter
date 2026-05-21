using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.World.PlacedObjects;

[TestFixture]
public sealed class FloorDropItemPartHitTestTest
{
    [Test]
    public void ContainsAnyPart_ClickInsidePartBox_ReturnsTrue()
    {
        var rootId = EntityId.New();
        var haftId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("struct_haft_medium"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.4,
            height: 0.1,
            depth: 0.1);
        item.Parts[haftId] = new ItemPartComponent(
            haftId,
            new DefinitionId("finish_blade_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.From2D(new Transform2D(0.5f, 0f, 0f, 1f, 1f)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.3,
            depth: 0.05);

        const float dropX = 10f;
        const float dropY = 10f;
        var metresPerTile = WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var clickX = dropX + 0.5f / metresPerTile;
        var clickY = dropY;

        Assert.That(
            FloorDropItemPartHitTest.ContainsAnyPart(clickX, clickY, dropX, dropY, item),
            Is.True);
    }

    [Test]
    public void ContainsAnyPart_ClickOutsideAllParts_ReturnsFalse()
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("struct_haft_medium"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.2,
            height: 0.2,
            depth: 0.1);

        Assert.That(
            FloorDropItemPartHitTest.ContainsAnyPart(50f, 50f, 10f, 10f, item),
            Is.False);
    }
}
