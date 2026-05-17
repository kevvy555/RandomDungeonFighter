using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Input;
using System.Linq;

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

    [Test]
    public void RotateWeaponHold_actions_include_semicolon_and_bracket_bindings()
    {
        Assert.That(_sut.Bindings.TryGetValue(InputAction.RotateWeaponHoldLeft, out var leftKeys), Is.True);
        Assert.That(leftKeys, Does.Contain(GameKey.OemSemicolon));
        Assert.That(leftKeys, Does.Contain(GameKey.OemOpenBrackets));

        Assert.That(_sut.Bindings.TryGetValue(InputAction.RotateWeaponHoldRight, out var rightKeys), Is.True);
        Assert.That(rightKeys, Does.Contain(GameKey.OemCloseBrackets));
        Assert.That(rightKeys, Does.Contain(GameKey.OemPipe));
    }

    [Test]
    public void D9_key_is_bound_to_toggle_mining_raycast_debug()
    {
        Assert.That(_sut.Bindings.TryGetValue(InputAction.ToggleMiningRaycastDebug, out var keys), Is.True);
        Assert.That(keys, Does.Contain(GameKey.D9));
    }
}