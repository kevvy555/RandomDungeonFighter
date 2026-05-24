using System.Text.RegularExpressions;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Utilities;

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
        Assert.That(
            DeterministicItemHasher.Hash(MakeSinglePartItem(partGuid, mq: 50)),
            Is.Not.EqualTo(DeterministicItemHasher.Hash(MakeSinglePartItem(partGuid, mq: 80))));
    }

    [Test]
    public void Hash_resultIsValidHexString()
    {
        var hash = DeterministicItemHasher.Hash(MakeSinglePartItem(Guid.NewGuid()));
        Assert.That(hash, Is.Not.Null.And.Not.Empty);
        Assert.That(Regex.IsMatch(hash, "^[0-9A-F]+$"), Is.True);
    }

    private static ItemInstance MakeSinglePartItem(
        Guid partGuid,
        Guid? itemGuid = null,
        int mq = 50)
    {
        var partId = new EntityId(partGuid);
        var itemId = new EntityId(itemGuid ?? Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"));
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, partId);
        item.Parts[partId] = new ItemPartComponent(
            partId,
            new DefinitionId("part_test"),
            new DefinitionId("mat_iron"),
            mq,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);
        return item;
    }
}
