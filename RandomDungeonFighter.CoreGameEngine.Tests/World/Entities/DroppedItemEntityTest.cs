using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Entities;

[TestFixture]
public sealed class DroppedItemEntityTest
{
    [Test]
    public void ApplyDamage_reduces_overall_condition_and_deactivates_at_zero()
    {
        var item = MakeItem();
        var drop = new DroppedItemEntity(item, 1f, 2f);

        var dealt = drop.ApplyDamage(1.0);

        Assert.Multiple(() =>
        {
            Assert.That(dealt, Is.EqualTo(1.0).Within(1e-6));
            Assert.That(drop.OverallCondition, Is.EqualTo(0));
            Assert.That(drop.IsActive, Is.False);
            Assert.That(item.LifecycleState, Is.EqualTo(ItemLifecycleState.Broken));
        });
    }

    [Test]
    public void RefreshCondition_syncs_health_from_item_durability()
    {
        var item = MakeItem();
        var drop = new DroppedItemEntity(item, 0f, 0f);
        foreach (var part in item.Parts.Values)
            part.Durability = new DurabilityState(0.5);

        drop.RefreshCondition();

        Assert.That(drop.OverallCondition, Is.EqualTo(0.5).Within(0.05));
        Assert.That(drop.Health, Is.EqualTo(drop.OverallCondition).Within(0.05f));
    }

    [Test]
    public void IsTargetable_false_when_item_broken()
    {
        var item = MakeItem();
        item.LifecycleState = ItemLifecycleState.Broken;
        var drop = new DroppedItemEntity(item, 0f, 0f);

        Assert.That(((IDamageable)drop).Kind, Is.EqualTo(DamageableKind.DroppedItem));
        Assert.That(drop.IsTargetable, Is.False);
    }

    private static ItemInstance MakeItem()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId("struct_haft_small"),
            new DefinitionId("mat_iron"),
            mq: 50,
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
