using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class WhirlEndToEndTest
{
    [Test]
    public void Whirl_spin_phase_emits_multiple_resolve_ticks()
    {
        var script = AttackMotionScripts.Whirl;
        var r = new AttackMotionRunner(script, 1f, 0f, 0f, 0f);
        var resolves = 0;
        while (!r.Completed)
        {
            var t = r.Tick(0.02f);
            if (t.ShouldResolveHits)
                resolves++;
        }

        Assert.That(resolves, Is.GreaterThan(4));
    }

    [Test]
    public void Whirl_completion_restores_start_facing_and_position()
    {
        var r = new AttackMotionRunner(AttackMotionScripts.Whirl, 1f, 1.2f, 3f, 4f);
        while (!r.Completed)
            r.Tick(0.05f);
        r.GetCompletionFacingPosition(out var face, out var x, out var y);
        Assert.That(face, Is.EqualTo(1.2f).Within(1e-3f));
        Assert.That(x, Is.EqualTo(3f).Within(1e-3f));
        Assert.That(y, Is.EqualTo(4f).Within(1e-3f));
    }
}
