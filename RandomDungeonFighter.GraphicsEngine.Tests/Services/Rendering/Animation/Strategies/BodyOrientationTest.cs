using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.Strategies;

/// <summary>
/// Tests that foreshortening strategies respect <see cref="BodyOrientation"/>:
/// when Prone or Supine, all AnimPitch values in the output must be zero
/// (no height compression), while the positional offsets still follow the
/// animation pose (limbs remain spread, not collapsed to rest).
/// </summary>
[TestFixture]
public sealed class BodyOrientationTest
{
    private const float Tol = 1e-4f;

    private static readonly LegForeshorteningStrategy  LegStrategy  = new();
    private static readonly ArmForeshorteningStrategy  ArmStrategy  = new();

    private static BodyPartComponent DummyPart(BodyPartType type, int side, float w = 0.2f, float h = 0.5f) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, 0.15) { SideIndex = side };

    private static LimbLayoutEntry Entry(BodyPartType type, int side, Vector2 rest, Vector2 norm) =>
        new()
        {
            Part = DummyPart(type, side),
            RestOffset = rest,
            NormSize = norm,
            SideIndex = side,
            ParentPartType = BodyPartType.Torso,
        };

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static (
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> Result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> Lookup)
    BuildLegChain(int side = 0, float elevation = MathF.PI / 4f)
    {
        var ulKey   = (BodyPartType.UpperLeg, side);
        var llKey   = (BodyPartType.LowerLeg, side);
        var footKey = (BodyPartType.Foot, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey]   = new(Vector2.Zero, 0f, elevation),
            [llKey]   = new(Vector2.Zero, 0f, 0.3f),  // local pitch that would cause compression in Standing
            [footKey] = new(Vector2.Zero, 0f, 0.2f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey]   = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f),    new Vector2(0.2f, 0.5f)),
            [llKey]   = Entry(BodyPartType.LowerLeg, side, new Vector2(0f, 0.55f), new Vector2(0.18f, 0.5f)),
            [footKey] = Entry(BodyPartType.Foot,     side, new Vector2(0f, 1.1f),  new Vector2(0.2f, 0.22f)),
        };

        return (result, lookup);
    }

    private static (
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> Result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> Lookup)
    BuildArmChain(int side = 0, float elevation = MathF.PI / 4f)
    {
        var uaKey   = (BodyPartType.UpperArm, side);
        var laKey   = (BodyPartType.LowerArm, side);
        var handKey = (BodyPartType.Hand, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [uaKey]   = new(Vector2.Zero, 0f, elevation),
            [laKey]   = new(Vector2.Zero, 0f, 0.3f),  // local pitch that would cause compression in Standing
            [handKey] = new(Vector2.Zero, 0f, 0.2f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [uaKey]   = Entry(BodyPartType.UpperArm, side, new Vector2(0f, 1f),    new Vector2(0.2f, 0.5f)),
            [laKey]   = Entry(BodyPartType.LowerArm, side, new Vector2(0f, 1.55f), new Vector2(0.18f, 0.45f)),
            [handKey] = Entry(BodyPartType.Hand,     side, new Vector2(0f, 2.05f), new Vector2(0.16f, 0.22f)),
        };

        return (result, lookup);
    }

    // ── LegForeshorteningStrategy ────────────────────────────────────────────

    [Test]
    public void LegStrategy_StandingOrientation_LowerLegHasNonZeroPitch()
    {
        var (result, lookup) = BuildLegChain();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);

        LegStrategy.PostProcess(result, lookup, context);

        // In Standing mode the local pitch of the LowerLeg contributes to finalPitch.
        Assert.That(result[(BodyPartType.LowerLeg, 0)].AnimPitch, Is.Not.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void LegStrategy_ProneOrientation_AllAnimPitchesAreZero()
    {
        var (result, lookup) = BuildLegChain(elevation: MathF.PI / 4f);
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Prone);

        LegStrategy.PostProcess(result, lookup, context);

        foreach (var key in new[] { (BodyPartType.UpperLeg, 0), (BodyPartType.LowerLeg, 0), (BodyPartType.Foot, 0) })
        {
            Assert.That(result[key].AnimPitch, Is.EqualTo(0f).Within(Tol),
                $"AnimPitch of {key.Item1} must be 0 when Prone");
        }
    }

    [Test]
    public void LegStrategy_SupineOrientation_AllAnimPitchesAreZero()
    {
        var (result, lookup) = BuildLegChain(elevation: MathF.PI / 4f);
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Supine);

        LegStrategy.PostProcess(result, lookup, context);

        foreach (var key in new[] { (BodyPartType.UpperLeg, 0), (BodyPartType.LowerLeg, 0), (BodyPartType.Foot, 0) })
        {
            Assert.That(result[key].AnimPitch, Is.EqualTo(0f).Within(Tol),
                $"AnimPitch of {key.Item1} must be 0 when Supine");
        }
    }

    [Test]
    public void LegStrategy_ProneOrientation_LimbOffsetStillFollowsAnimationPose()
    {
        // When Prone, limbs should still project to their animation-pose positions,
        // not collapse to rest (elevation = 0 would give projScale = 0).
        float elevation = MathF.PI / 3f;  // projScale = sin(60°) ≈ 0.866
        var (result, lookup) = BuildLegChain(elevation: elevation);

        var standingContext = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);
        var proneContext    = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Prone);

        var (resultStanding, lookupStanding) = BuildLegChain(elevation: elevation);
        var (resultProne,    lookupProne)    = BuildLegChain(elevation: elevation);

        LegStrategy.PostProcess(resultStanding, lookupStanding, standingContext);
        LegStrategy.PostProcess(resultProne,    lookupProne,    proneContext);

        // For elevation > 0, projScale > 0, so feet project away from rest.
        // Both Standing and Prone should place the foot at the same projected position
        // (position is identical; only pitch compression differs).
        var footStanding = resultStanding[(BodyPartType.Foot, 0)];
        var footProne    = resultProne[(BodyPartType.Foot,    0)];

        // Offsets should be close (the position-adjustment from chain-shift may differ slightly
        // because foreshortPitch is 0 in Prone so no basePitchScale compensation, but the core
        // projection should be in the same direction and non-trivially different from zero).
        Assert.That(footProne.AnimOffset.Length(), Is.GreaterThan(0.1f),
            "Prone foot must project away from rest (not collapse to origin)");
        Assert.That(footProne.AnimPitch, Is.EqualTo(0f).Within(Tol),
            "Prone foot must have zero pitch");
    }

    // ── ArmForeshorteningStrategy ────────────────────────────────────────────

    [Test]
    public void ArmStrategy_StandingOrientation_LowerArmHasNonZeroPitch()
    {
        var (result, lookup) = BuildArmChain();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);

        ArmStrategy.PostProcess(result, lookup, context);

        Assert.That(result[(BodyPartType.LowerArm, 0)].AnimPitch, Is.Not.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void ArmStrategy_ProneOrientation_AllAnimPitchesAreZero()
    {
        var (result, lookup) = BuildArmChain(elevation: MathF.PI / 4f);
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Prone);

        ArmStrategy.PostProcess(result, lookup, context);

        foreach (var key in new[] { (BodyPartType.UpperArm, 0), (BodyPartType.LowerArm, 0), (BodyPartType.Hand, 0) })
        {
            Assert.That(result[key].AnimPitch, Is.EqualTo(0f).Within(Tol),
                $"AnimPitch of {key.Item1} must be 0 when Prone");
        }
    }

    [Test]
    public void ArmStrategy_SupineOrientation_AllAnimPitchesAreZero()
    {
        var (result, lookup) = BuildArmChain(elevation: MathF.PI / 4f);
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Supine);

        ArmStrategy.PostProcess(result, lookup, context);

        foreach (var key in new[] { (BodyPartType.UpperArm, 0), (BodyPartType.LowerArm, 0), (BodyPartType.Hand, 0) })
        {
            Assert.That(result[key].AnimPitch, Is.EqualTo(0f).Within(Tol),
                $"AnimPitch of {key.Item1} must be 0 when Supine");
        }
    }

    [Test]
    public void ArmStrategy_ProneOrientation_LimbOffsetStillFollowsAnimationPose()
    {
        float elevation = MathF.PI / 3f;
        var (result, lookup) = BuildArmChain(elevation: elevation);
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Prone);

        ArmStrategy.PostProcess(result, lookup, context);

        var handPose = result[(BodyPartType.Hand, 0)];
        Assert.That(handPose.AnimOffset.Length(), Is.GreaterThan(0.1f),
            "Prone hand must project away from rest (not collapse to origin)");
        Assert.That(handPose.AnimPitch, Is.EqualTo(0f).Within(Tol),
            "Prone hand must have zero pitch");
    }

    // ── 2-param fallback delegates to Standing ────────────────────────────────

    [Test]
    public void LegStrategy_TwoParamPostProcess_BehavesSameAsStandingContext()
    {
        var (resultTwoParam, lookupTwoParam)     = BuildLegChain();
        var (resultThreeParam, lookupThreeParam) = BuildLegChain();

        LegStrategy.PostProcess(resultTwoParam, lookupTwoParam);

        var ctx = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);
        LegStrategy.PostProcess(resultThreeParam, lookupThreeParam, ctx);

        foreach (var key in new[] { (BodyPartType.UpperLeg, 0), (BodyPartType.LowerLeg, 0) })
        {
            Assert.That(resultTwoParam[key].AnimPitch,
                Is.EqualTo(resultThreeParam[key].AnimPitch).Within(Tol),
                $"2-param and Standing 3-param should produce identical pitch for {key.Item1}");
        }
    }

    [Test]
    public void ArmStrategy_TwoParamPostProcess_BehavesSameAsStandingContext()
    {
        var (resultTwoParam,   lookupTwoParam)   = BuildArmChain();
        var (resultThreeParam, lookupThreeParam) = BuildArmChain();

        ArmStrategy.PostProcess(resultTwoParam, lookupTwoParam);

        var ctx = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);
        ArmStrategy.PostProcess(resultThreeParam, lookupThreeParam, ctx);

        foreach (var key in new[] { (BodyPartType.UpperArm, 0), (BodyPartType.LowerArm, 0) })
        {
            Assert.That(resultTwoParam[key].AnimPitch,
                Is.EqualTo(resultThreeParam[key].AnimPitch).Within(Tol),
                $"2-param and Standing 3-param should produce identical pitch for {key.Item1}");
        }
    }
}
