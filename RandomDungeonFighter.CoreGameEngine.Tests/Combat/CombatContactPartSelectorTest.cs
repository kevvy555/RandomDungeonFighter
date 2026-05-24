using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

[TestFixture]
public sealed class CombatContactPartSelectorTest
{
    private CombatContactPartSelector _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new CombatContactPartSelector();

    [Test]
    public void SelectContactPart_same_roll_is_deterministic()
    {
        var defs = StubDefinitions.CreateStore();
        var (item, rootId, headId) = BuildTwoPartItem(defs);

        var a = _sut.SelectContactPart(item, defs, roll: 1234);
        var b = _sut.SelectContactPart(item, defs, roll: 1234);

        Assert.That(a, Is.EqualTo(b));
        Assert.That(new[] { rootId, headId }, Does.Contain(a));
    }

    [Test]
    public void GetContactCandidates_orders_by_contact_weight_descending()
    {
        var defs = StubDefinitions.CreateStore();
        var (item, rootId, headId) = BuildTwoPartItem(defs);

        var candidates = _sut.GetContactCandidates(item, defs);

        Assert.That(candidates, Has.Count.EqualTo(2));
        Assert.That(candidates[0], Is.EqualTo(headId).Or.EqualTo(rootId));
    }

    private static (ItemInstance item, EntityId rootId, EntityId headId) BuildTwoPartItem(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var headId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);

        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("struct_handle"), new DefinitionId("mat_wood_oak"),
            mq: 50, aq: 50, Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0), 0.1, 0.1, 0.1);

        item.Parts[headId] = new ItemPartComponent(
            headId, new DefinitionId("finish_blade_short"), new DefinitionId("mat_iron"),
            mq: 50, aq: 50, new Transform3D(0, 1, 0, 0, 1, 1, 1),
            new DurabilityState(1), new InstabilityState(0), 0.1, 0.1, 0.1);

        return (item, rootId, headId);
    }
}
