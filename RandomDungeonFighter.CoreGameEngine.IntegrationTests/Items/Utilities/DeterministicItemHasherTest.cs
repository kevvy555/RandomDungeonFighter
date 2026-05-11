using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Utilities;

[TestFixture]
public sealed class DeterministicItemHasherTest
{
    [Test]
    public void Hash_sameItemStateProducedTwice_returnsSameHash()
    {
        var item = MakeSinglePartItem(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var h1 = DeterministicItemHasher.Hash(item);
        var h2 = DeterministicItemHasher.Hash(item);

        Assert.That(h1, Is.EqualTo(h2));
    }

    [Test]
    public void Hash_identicalStructureButDifferentItemId_returnsDifferentHash()
    {
        var partGuid = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var item1 = MakeSinglePartItem(partGuid, itemGuid: Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var item2 = MakeSinglePartItem(partGuid, itemGuid: Guid.Parse("22222222-2222-2222-2222-222222222222"));

        Assert.That(DeterministicItemHasher.Hash(item1), Is.Not.EqualTo(DeterministicItemHasher.Hash(item2)));
    }

    [Test]
    public void Hash_differentMq_returnsDifferentHash()
    {
        var partGuid = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var item1 = MakeSinglePartItem(partGuid, mq: 50);
        var item2 = MakeSinglePartItem(partGuid, mq: 80);

        Assert.That(DeterministicItemHasher.Hash(item1), Is.Not.EqualTo(DeterministicItemHasher.Hash(item2)));
    }

    [Test]
    public void Hash_resultIsValidHexString()
    {
        var item = MakeSinglePartItem(Guid.NewGuid());
        var hash = DeterministicItemHasher.Hash(item);

        Assert.That(hash, Is.Not.Null.And.Not.Empty);
        Assert.That(Regex.IsMatch(hash, "^[0-9A-F]+$"), Is.True,
            "Expected upper-case hex string but got: " + hash);
    }

    [Test]
    public void Hash_emptyItem_returnsNonEmptyHash()
    {
        var item = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("v1"),
            new EntityId(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")),
            new EntityId(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd")));

        var hash = DeterministicItemHasher.Hash(item);
        Assert.That(hash, Is.Not.Null.And.Not.Empty);
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static ItemInstance MakeSinglePartItem(
        Guid partGuid,
        Guid? itemGuid = null,
        int mq = 50)
    {
        var partId = new EntityId(partGuid);
        var itemId = new EntityId(itemGuid ?? Guid.NewGuid());
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, partId);

        var part = new ItemPartComponent(
            componentId: partId,
            definitionId: new DefinitionId("def_blade"),
            materialId: new DefinitionId("mat_iron"),
            mq: mq,
            aq: 50,
            transform: Transform3D.Identity,
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.05,
            height: 0.40,
            depth: 0.01);

        item.Parts[partId] = part;
        return item;
    }
}
