using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical.Body;

[TestFixture]
public sealed class WoundServiceTest
{
    private WoundService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new WoundService();

    [Test]
    public void ApplyWound_scratch_when_damage_below_scratch_threshold()
    {
        var part = MakePart();
        var result = _sut.ApplyWound(part, damageAmount: 0.5);

        Assert.That(result.AppliedWoundType, Is.EqualTo(WoundSeverity.Scratch));
        Assert.That(part.ScratchCount, Is.EqualTo(1));
    }

    [Test]
    public void ApplyWound_cut_when_damage_between_thresholds()
    {
        var part = MakePart();
        var result = _sut.ApplyWound(part, damageAmount: 1.0);

        Assert.That(result.AppliedWoundType, Is.EqualTo(WoundSeverity.Cut));
        Assert.That(part.CutCount, Is.EqualTo(1));
    }

    [Test]
    public void ApplyWound_blunt_uses_blunt_counters()
    {
        var part = MakePart();
        _sut.ApplyWound(part, damageAmount: 1.0, WeaponType.Blunt);

        Assert.That(part.BluntCutCount, Is.EqualTo(1));
        Assert.That(part.CutCount, Is.EqualTo(0));
    }

    [Test]
    public void ApplyWound_sever_threshold_returns_severed_without_setting_flag()
    {
        var part = MakeSmallSeverablePart();
        var result = _sut.ApplyWound(part, damageAmount: 5.0, WeaponType.Slashing);

        Assert.That(result.AppliedWoundType, Is.EqualTo(WoundSeverity.Severed));
        Assert.That(part.IsSevered, Is.False);
    }

    [Test]
    public void ApplyWound_severed_part_is_no_op()
    {
        var part = MakePart();
        part.IsSevered = true;

        var result = _sut.ApplyWound(part, damageAmount: 100.0);

        Assert.That(result.AppliedWoundType, Is.EqualTo(WoundSeverity.None));
    }

    private static BodyPartComponent MakePart() =>
        new(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.UpperArm, 0.2, 0.3, 0.1, _ => 1000.0);

    private static BodyPartComponent MakeSmallSeverablePart() =>
        new(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Finger, 0.05, 0.05, 0.05, _ => 1000.0);
}
