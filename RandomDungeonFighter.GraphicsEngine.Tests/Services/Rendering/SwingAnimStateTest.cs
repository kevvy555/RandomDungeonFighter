using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SwingAnimStateTest
{
    [Test]
    public void Activate_SetsNormalizedTimeAtStart()
    {
        var state = new SwingAnimState();
        state.Activate(0.5f, AttackId.Whirl);
        Assert.Multiple(() =>
        {
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.NormalizedTime01, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(state.ActiveAttackId, Is.EqualTo(AttackId.Whirl));
        });
    }

    [Test]
    public void Tick_CompletesSwing()
    {
        var state = new SwingAnimState();
        state.Activate(0.1f);
        state.Tick(0.2f);
        Assert.That(state.IsActive, Is.False);
    }
}
