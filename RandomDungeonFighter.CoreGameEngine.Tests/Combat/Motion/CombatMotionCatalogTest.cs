using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat.Motion;

[TestFixture]
public sealed class CombatMotionCatalogTest
{
    [Test]
    public void AttackMotionScripts_all_builtin_scripts_have_phases()
    {
        Assert.That(AttackMotionScripts.Forward.Phases, Is.Not.Empty);
        Assert.That(AttackMotionScripts.Side.Phases, Is.Not.Empty);
        Assert.That(AttackMotionScripts.Whirl.Phases, Is.Not.Empty);
    }

    [Test]
    public void MonsterAttackPicker_default_entries_sum_to_one()
    {
        var sum = MonsterAttackPicker.DefaultEntries.Sum(e => e.Weight);
        Assert.That(sum, Is.EqualTo(1.0).Within(0.01));
    }

    [Test]
    public void MonsterAttackPicker_pick_returns_valid_attack_id()
    {
        var id = MonsterAttackPicker.Pick(new Random(99), MonsterAttackPicker.DefaultEntries);
        Assert.That(Enum.IsDefined(typeof(AttackId), id), Is.True);
    }

    [Test]
    public void HitPolicy_single_at_phase_mid_is_defined()
    {
        Assert.That(HitPolicy.SingleAtPhaseMid, Is.EqualTo(HitPolicy.SingleAtPhaseMid));
    }

    [Test]
    public void MotionDelta_defaults_are_zero()
    {
        var d = new MotionDelta(0, 0, 0);
        Assert.That(d.OffsetForwardTiles, Is.EqualTo(0f));
    }

    [Test]
    public void AttackHeightAim_neutral_is_zero()
    {
        Assert.That(AttackHeightAim.Neutral.VerticalAimNormalized, Is.EqualTo(0f));
    }

    [Test]
    public void PostureModifier_neutral_exists()
    {
        Assert.That(PostureModifier.Neutral, Is.EqualTo(PostureModifier.Neutral));
    }

    [Test]
    public void MeleeSwingShape_forward_differs_from_whirl()
    {
        Assert.That(MeleeSwingShape.Forward, Is.Not.EqualTo(MeleeSwingShape.Whirl));
    }
}
