using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

[TestFixture]
public sealed class JointConstraintTest
{
    // ── HumanoidProneDefaults ────────────────────────────────────────

    [Test]
    public void HumanoidProneDefaults_ContainsAllRequiredBodyParts()
    {
        var dict = JointConstraint.HumanoidProneDefaults;
        var required = new[]
        {
            BodyPartType.Torso, BodyPartType.Head,
            BodyPartType.UpperArm, BodyPartType.LowerArm, BodyPartType.Hand, BodyPartType.Finger,
            BodyPartType.UpperLeg, BodyPartType.LowerLeg, BodyPartType.Foot, BodyPartType.Toe,
            BodyPartType.Tail
        };
        foreach (var partType in required)
            Assert.That(dict.ContainsKey(partType), Is.True, $"Prone defaults missing {partType}");
    }

    [Test]
    public void HumanoidProneDefaults_Torso_AllowsFullHorizontalPitch()
    {
        var torso = JointConstraint.HumanoidProneDefaults[BodyPartType.Torso];
        Assert.That(torso.MaxPitchRadians, Is.GreaterThanOrEqualTo(MathF.PI / 2f - 0.001f),
            "Prone torso must allow at least PI/2 pitch so the creature can lie flat.");
    }

    [Test]
    public void HumanoidProneDefaults_LowerLeg_AllowsLargePositiveRange()
    {
        var lowerLeg = JointConstraint.HumanoidProneDefaults[BodyPartType.LowerLeg];
        Assert.That(lowerLeg.MaxRotationRadians, Is.GreaterThanOrEqualTo(2.0f),
            "Prone lower leg must be able to fold freely upward (foot toward ceiling).");
    }

    [Test]
    public void HumanoidProneDefaults_UpperLeg_AllowsFlatPitch()
    {
        var upperLeg = JointConstraint.HumanoidProneDefaults[BodyPartType.UpperLeg];
        Assert.That(upperLeg.MaxPitchRadians, Is.GreaterThanOrEqualTo(MathF.PI / 2f - 0.001f),
            "Prone upper leg must reach PI/2 pitch to lie flat.");
    }

    // ── HumanoidSupineDefaults ───────────────────────────────────────

    [Test]
    public void HumanoidSupineDefaults_ContainsAllRequiredBodyParts()
    {
        var dict = JointConstraint.HumanoidSupineDefaults;
        var required = new[]
        {
            BodyPartType.Torso, BodyPartType.Head,
            BodyPartType.UpperArm, BodyPartType.LowerArm, BodyPartType.Hand, BodyPartType.Finger,
            BodyPartType.UpperLeg, BodyPartType.LowerLeg, BodyPartType.Foot, BodyPartType.Toe,
            BodyPartType.Tail
        };
        foreach (var partType in required)
            Assert.That(dict.ContainsKey(partType), Is.True, $"Supine defaults missing {partType}");
    }

    [Test]
    public void HumanoidSupineDefaults_Torso_AllowsNegativeHorizontalPitch()
    {
        var torso = JointConstraint.HumanoidSupineDefaults[BodyPartType.Torso];
        Assert.That(torso.MinPitchRadians, Is.LessThanOrEqualTo(-MathF.PI / 2f + 0.001f),
            "Supine torso must allow at least -PI/2 pitch so the creature can lie face-up.");
    }

    [Test]
    public void HumanoidSupineDefaults_UpperLeg_AllowsLiftingLegTowardSky()
    {
        var upperLeg = JointConstraint.HumanoidSupineDefaults[BodyPartType.UpperLeg];
        Assert.That(upperLeg.MinPitchRadians, Is.LessThanOrEqualTo(-MathF.PI / 2f + 0.001f),
            "Supine upper leg must be able to pitch -PI/2 (lifting toward the ceiling).");
    }

    // ── ClampPitch sanity ────────────────────────────────────────────

    [Test]
    public void HumanoidProneDefaults_Torso_ClampPitch_DoesNotClampHalfPi()
    {
        var torso = JointConstraint.HumanoidProneDefaults[BodyPartType.Torso];
        var clamped = torso.ClampPitch(MathF.PI / 2f);
        Assert.That(clamped, Is.EqualTo(MathF.PI / 2f).Within(0.001f),
            "PI/2 pitch should not be clamped in prone constraints.");
    }

    [Test]
    public void HumanoidDefaults_Torso_ClampPitch_ClampsHalfPi()
    {
        // Standing torso only goes to PI/3 — confirm it clamps PI/2.
        var torso = JointConstraint.HumanoidDefaults[BodyPartType.Torso];
        var clamped = torso.ClampPitch(MathF.PI / 2f);
        Assert.That(clamped, Is.LessThan(MathF.PI / 2f),
            "Standing torso must clamp PI/2 (only allows PI/3).");
    }
}
