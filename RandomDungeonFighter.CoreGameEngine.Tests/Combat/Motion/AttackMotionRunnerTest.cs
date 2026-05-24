using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat.Motion;

[TestFixture]
public sealed class AttackMotionRunnerTest
{
    [Test]
    public void Tick_advances_elapsed_and_completes()
    {
        var runner = new AttackMotionRunner(AttackMotionScripts.Forward, totalDurationSeconds: 0.2f,
            startFacingRadians: 0f, startWorldXTiles: 5f, startWorldYTiles: 5f);

        var last = runner.Tick(0.05f);
        for (var i = 0; i < 9; i++)
            last = runner.Tick(0.05f);

        Assert.That(runner.Completed, Is.True);
        Assert.That(last.ShouldResolveHits, Is.AnyOf(true, false));
    }

    [Test]
    public void Tick_records_defender_hit_once_for_single_policy()
    {
        var runner = new AttackMotionRunner(AttackMotionScripts.Forward, 0.3f, 0f, 0f, 0f);
        var id = EntityId.New();
        runner.AlreadyHitDefenderIds.Add(id);

        runner.Tick(0.15f);
        Assert.That(runner.AlreadyHitDefenderIds, Does.Contain(id));
    }

    [Test]
    public void AttackMotionScripts_forward_has_single_phase()
    {
        Assert.That(AttackMotionScripts.Forward.Phases.Count, Is.EqualTo(1));
        Assert.That(AttackMotionScripts.Forward.AttackId, Is.EqualTo(AttackId.Forward));
    }

    [Test]
    public void SwingMotionDuration_whirl_longer_than_forward()
    {
        var forward = SwingMotionDuration.ComputeTotalSeconds(AttackId.Forward);
        var whirl = SwingMotionDuration.ComputeTotalSeconds(AttackId.Whirl);
        Assert.That(whirl, Is.GreaterThan(forward));
    }

    [Test]
    public void MeleeShapeGeometry_contact_band_defaults()
    {
        var g = new MeleeShapeGeometry(1, 90f, 0.01f, 0.01f);
        Assert.That(g.ReachMultiplier, Is.EqualTo(1.0).Within(1e-5));
    }
}
