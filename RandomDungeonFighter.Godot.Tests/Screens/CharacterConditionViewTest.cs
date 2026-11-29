using RandomDungeonFighter.Godot.UI.Screens;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.Godot.Tests.Screens;

public sealed class CharacterConditionViewTest
{
    [TestCase(0, 100, 0)]
    [TestCase(50, 100, 50)]
    [TestCase(-1, 100, 0)]
    [TestCase(150, 100, 100)]
    public void DisplayMetersAreClampedWithoutAlteringValues(double current, double maximum, double expected)
    {
        var meter = new ConditionMeter(current, maximum);
        Assert.That(meter.Percent, Is.EqualTo(expected));
        Assert.That(meter.Current, Is.EqualTo(current));
    }

    [Test]
    public void AbsentOrInvalidMaximumIsNotReportedAsHealthy()
    {
        Assert.That(new ConditionMeter(null, 100).Available, Is.False);
        Assert.That(new ConditionMeter(50, 0).Available, Is.False);
        Assert.That(new ConditionMeter(double.NaN, 100).Available, Is.False);
        Assert.That(new ConditionMeter(50, double.PositiveInfinity).Percent, Is.Zero);
    }

    [Test]
    public void WeaponShowsActualDamagedPartAndMissingItem()
    {
        var character = new Character();
        var hand = new RandomDungeonFighter.CoreGameEngine.Physical.Components.BodyPartComponent(
            RandomDungeonFighter.CoreGameEngine.Items.Common.EntityId.New(),
            new RandomDungeonFighter.CoreGameEngine.Items.Common.DefinitionId("Hand"),
            RandomDungeonFighter.CoreGameEngine.Physical.Components.BodyPartType.Hand, .1, .1, .1);
        character.SetBodyParts(new[] { hand });
        var id = RandomDungeonFighter.CoreGameEngine.Items.Common.EntityId.New();
        var partId = RandomDungeonFighter.CoreGameEngine.Items.Common.EntityId.New();
        character.TryHoldItem(id);
        var item = new RandomDungeonFighter.CoreGameEngine.Items.Instances.ItemInstance(
            new RandomDungeonFighter.CoreGameEngine.Items.Common.SchemaVersion(1), default, id, partId)
        { Name = "Sword", PhysicalLifecycleState = RandomDungeonFighter.CoreGameEngine.Items.LifecycleState.Damaged };
        item.Parts[partId] = new RandomDungeonFighter.CoreGameEngine.Physical.Components.ItemPartComponent(
            partId, new("blade"), new("mat_iron"), 50, 50,
            RandomDungeonFighter.CoreGameEngine.Items.Common.Transform3D.Identity,
            new(.25), new(0), .1, .5, .03);
        Assert.That(CharacterConditionView.Weapon(character, item), Does.Contain("Damaged").And.Contain("25"));
        Assert.That(CharacterConditionView.Weapon(character, null), Is.EqualTo("Weapon: item unavailable"));
    }

    [Test]
    public void OverallAndEveryPartRetainCanonicalDurabilityWhenEquipmentChanges()
    {
        var character = new Character();
        character.SetBodyParts(new[] { new BodyPartComponent(EntityId.New(), new("Hand"),
            BodyPartType.Hand, .1, .1, .1) });
        var itemId = EntityId.New();
        var root = EntityId.New();
        var other = EntityId.New();
        character.TryHoldItem(itemId);
        var item = new ItemInstance(new SchemaVersion(1), default, itemId, root);
        item.Parts[root] = new ItemPartComponent(root, new("blade"), new("mat_iron"), 50, 50,
            Transform3D.Identity, new(.2), new(0), .1, .5, .03);
        item.Parts[other] = new ItemPartComponent(other, new("handle"), new("mat_iron"), 50, 50,
            Transform3D.Identity, new(.8), new(0), .1, .2, .03);
        var view = WeaponConditionSnapshot.Create(character, item, null);
        Assert.That(view.Overall, Is.EqualTo(DerivedStatsService.ComputeOverallCondition(item)).Within(.0001));
        Assert.That(view.Overall, Is.EqualTo(.5).Within(.0001));
        Assert.That(view.Heading, Does.Contain("Worn"));
        Assert.That(view.Parts.Single(p => p.Id == root).Condition, Is.EqualTo(.2));
        item.Parts.Remove(root);
        var after = WeaponConditionSnapshot.Create(character, item, null);
        Assert.That(after.Parts.Select(p => p.Id), Is.EqualTo(new[] { other }));
        Assert.That(after.Overall, Is.EqualTo(.8));
        Assert.That(WeaponConditionSnapshot.Create(character, null, null).Parts, Is.Empty);
    }

    [Test]
    public void AttributeProjectionIncludesLegacyCraftSpeedAndToughness()
    {
        var character = new Character { Strength = 17, CraftingSkill = 23 };
        var text = WeaponConditionSnapshot.Attributes(character, 6);
        Assert.That(text, Does.Contain("Craft").And.Contain("23").And.Contain("Speed").And.Contain("Toughness"));
        Assert.That(WeaponConditionSnapshot.Attributes(null, null), Does.Contain("unavailable"));
    }

    [Test]
    public void MissingCharacterAndUnarmedCharacterAreDistinct()
    {
        Assert.That(CharacterConditionView.Weapon(null, null), Is.EqualTo("Weapon: unavailable"));
        Assert.That(CharacterConditionView.Weapon(new Character(), null), Is.EqualTo("Weapon: unarmed"));
    }
}
