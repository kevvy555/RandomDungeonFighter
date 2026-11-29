using RandomDungeonFighter.Godot.UI.Screens;
using RandomDungeonFighter.CoreGameEngine.Models;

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
    public void MissingCharacterAndUnarmedCharacterAreDistinct()
    {
        Assert.That(CharacterConditionView.Weapon(null, null), Is.EqualTo("Weapon: unavailable"));
        Assert.That(CharacterConditionView.Weapon(new Character(), null), Is.EqualTo("Weapon: unarmed"));
    }
}
