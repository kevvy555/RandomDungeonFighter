using System;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Utilities;

[TestFixture]
public sealed class DeterministicOrderingTest
{
    // ── PartsById ────────────────────────────────────────────────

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
    public void PartsById_calledTwice_returnsSameOrder()
    {
        var item = MakeItemWithParts(4);
        var first = DeterministicOrdering.PartsById(item).Select(p => p.PartId).ToList();
        var second = DeterministicOrdering.PartsById(item).Select(p => p.PartId).ToList();

        Assert.That(first, Is.EqualTo(second));
    }

    // ── ConnectionsByKey ─────────────────────────────────────────

    [Test]
    public void ConnectionsByKey_emptyItem_returnsEmptySequence()
    {
        var item = MakeEmptyItem();
        var conns = DeterministicOrdering.ConnectionsByKey(item).ToList();

        Assert.That(conns, Is.Empty);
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

    [Test]
    public void ConnectionsByKey_calledTwice_returnsSameOrder()
    {
        var item = MakeItemWithParts(2);
        var partIds = item.Parts.Keys.ToList();
        item.Connections.Add(new ConnectionInstance(partIds[0], partIds[1], AnchorKind.Grip, "slot1"));
        item.Connections.Add(new ConnectionInstance(partIds[1], partIds[0], AnchorKind.Major, null));

        var first = DeterministicOrdering.ConnectionsByKey(item).ToList();
        var second = DeterministicOrdering.ConnectionsByKey(item).ToList();

        Assert.That(first, Is.EqualTo(second));
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static ItemInstance MakeEmptyItem()
    {
        var itemId = EntityId.New();
        var rootPartId = EntityId.New();
        return new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, rootPartId);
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

    private static ItemPartComponent MakePart()
    {
        var id = EntityId.New();
        return new ItemPartComponent(
            componentId: id,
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
}
