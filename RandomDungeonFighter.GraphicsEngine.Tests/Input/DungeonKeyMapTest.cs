using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Input;

[TestFixture]
public sealed class DungeonKeyMapTest
{
    private readonly DungeonKeyMap _sut = new();

    [Test]
    public void CyclePlayerSwing_is_bound_to_D5()
    {
        Assert.That(_sut.Bindings.TryGetValue(InputAction.CyclePlayerSwing, out var keys), Is.True);
        Assert.That(keys, Does.Contain(GameKey.D5));
    }

    [Test]
    public void ToggleInteriorWalls_uses_OemMinus_not_D5()
    {
        Assert.That(_sut.Bindings.TryGetValue(InputAction.ToggleInteriorWalls, out var keys), Is.True);
        Assert.That(keys, Does.Contain(GameKey.OemMinus));
        Assert.That(keys, Does.Not.Contain(GameKey.D5));
    }

    [Test]
    public void ToggleWalkTuningPanel_is_bound_to_D0()
    {
        Assert.That(_sut.Bindings.TryGetValue(InputAction.ToggleWalkTuningPanel, out var keys), Is.True);
        Assert.That(keys, Does.Contain(GameKey.D0));
    }
}