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
    public void MissingCharacterAndUnarmedCharacterAreDistinct()
    {
        Assert.That(CharacterConditionView.Weapon(null, null), Is.EqualTo("Weapon: unavailable"));
        Assert.That(CharacterConditionView.Weapon(new Character(), null), Is.EqualTo("Weapon: unarmed"));
    }
}
