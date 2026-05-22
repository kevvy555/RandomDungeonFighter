using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Utilities;

[TestFixture]
public sealed class DeterministicOrderingTest
{
    [Test]
    public void PartsById_returnsPartsOrderedByPartIdGuidValue()
    {
        var item = MakeItemWithParts(3);
        var parts = DeterministicOrdering.PartsById(item).ToList();

        var ids = parts.Select(p => p.PartId.Value).ToList();
        var sorted = ids.Order().ToList();

        Assert.That(ids, Is.EqualTo(sorted));
    }

    [Test]
    public void PartsById_emptyItem_returnsEmptySequence()
    {
        var item = MakeEmptyItem();
        var parts = DeterministicOrdering.PartsById(item).ToList();

        Assert.That(parts, Is.Empty);
    }

    [Test]
    public void ConnectionsByKey_returnsConnectionsOrderedByParentThenChild()
    {
        var item = MakeItemWithParts(3);

        var ids = item.Parts.Keys.OrderBy(e => e.Value).ToList();
        item.Connections.Add(new ConnectionInstance(ids[2], ids[1], AnchorKind.Major, null));
        item.Connections.Add(new ConnectionInstance(ids[0], ids[2], AnchorKind.Major, null));
        item.Connections.Add(new ConnectionInstance(ids[0], ids[1], AnchorKind.Augment, null));

        var ordered = DeterministicOrdering.ConnectionsByKey(item).ToList();

        Assert.That(ordered[0].ParentPartId.Value, Is.LessThanOrEqualTo(ordered[1].ParentPartId.Value));
        Assert.That(ordered[1].ParentPartId.Value, Is.LessThanOrEqualTo(ordered[2].ParentPartId.Value));
    }

    private static ItemInstance MakeEmptyItem()
    {
        var rootPartId = EntityId.New();
        return new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), rootPartId);
    }

    private static ItemInstance MakeItemWithParts(int count)
    {
        var rootPartId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), rootPartId);

        for (int i = 0; i < count; i++)
        {
            var part = MakePart();
            item.Parts[part.PartId] = part;
        }

        return item;
    }

    private static ItemPartComponent MakePart() =>
        new(
            componentId: EntityId.New(),
            definitionId: new DefinitionId("test_def"),
            materialId: new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            transform: Transform3D.Identity,
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);
}
