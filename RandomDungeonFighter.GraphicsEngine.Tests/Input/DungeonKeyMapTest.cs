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
    public void D9_key_is_not_bound_to_any_action()
    {
        // ToggleArenaParticleProbe was removed from InputAction and its D9 binding must be gone.
        var allBoundKeys = _sut.Bindings.Values.SelectMany(k => k).ToHashSet();
        Assert.That(allBoundKeys, Does.Not.Contain(GameKey.D9));
    }
}