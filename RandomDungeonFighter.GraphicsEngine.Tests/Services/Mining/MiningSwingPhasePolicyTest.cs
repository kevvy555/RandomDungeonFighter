using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Mining;

[TestFixture]
public sealed class MiningSwingPhasePolicyTest
{
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void ShouldClearUndergroundSession_when_swing_inactive(bool swingActive, bool expectedClear)
    {
        Assert.That(MiningSwingPhasePolicy.ShouldClearUndergroundSession(swingActive), Is.EqualTo(expectedClear));
    }

    [Test]
    public void Recovering_phase_skips_contact_sampling()
    {
        Assert.That(
            MiningSwingPhasePolicy.ShouldSkipRecoveringContactSampling(UndergroundMiningSwingPhase.Recovering),
            Is.True);
        Assert.That(
            MiningSwingPhasePolicy.ShouldSkipRecoveringContactSampling(UndergroundMiningSwingPhase.Striking),
            Is.False);
    }

    [Test]
    public void Wall_hit_moves_to_recovering_phase()
    {
        Assert.That(MiningSwingPhasePolicy.PhaseAfterWallHit, Is.EqualTo(UndergroundMiningSwingPhase.Recovering));
        Assert.That(MiningSwingPhasePolicy.InitialUndergroundPhase, Is.EqualTo(UndergroundMiningSwingPhase.Striking));
    }

    [TestCase(false, 1f, true, true, true, false)]
    [TestCase(true, -1f, true, true, true, true)]
    [TestCase(true, 0f, false, true, true, false)]
    [TestCase(true, 0f, true, false, false, false)]
    [TestCase(true, 0f, true, true, false, true)]
    [TestCase(true, 0f, true, true, true, true)]
    public void CanProcessDigClick_requires_weapon_and_valid_target(
        bool mousePressed,
        float cooldown,
        bool hasWeapon,
        bool underground,
        bool hover,
        bool expected)
    {
        Assert.That(
            MiningSwingPhasePolicy.CanProcessDigClick(
                mousePressed, cooldown, hasWeapon, underground, hover, mouseOverHud: false),
            Is.EqualTo(expected));
    }

    [TestCase(true, true, true, false)]
    [TestCase(true, false, false, false)]
    [TestCase(false, true, true, true)]
    public void CanExecuteSwing_blocks_hud_and_surface_without_hover(
        bool mouseOverHud, bool underground, bool hover, bool expected)
    {
        Assert.That(
            MiningSwingPhasePolicy.CanExecuteSwing(mouseOverHud, underground, hover),
            Is.EqualTo(expected));
    }
}
