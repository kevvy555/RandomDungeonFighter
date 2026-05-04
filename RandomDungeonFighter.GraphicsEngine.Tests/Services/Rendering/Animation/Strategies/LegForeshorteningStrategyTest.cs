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

[TestFixture]
public sealed class LegForeshorteningStrategyTest
{
    private const float Tol = 1e-4f;
    private static readonly LegForeshorteningStrategy Strategy = new();

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static BodyPartComponent DummyPart(BodyPartType type, int sideIndex, float w = 0.2f, float h = 0.5f) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, 0.15) { SideIndex = sideIndex };

    private static LimbLayoutEntry Entry(BodyPartType type, int side, Vector2 rest, Vector2 norm) =>
        new()
        {
            Part = DummyPart(type, side),
            RestOffset = rest,
            NormSize = norm,
            SideIndex = side,
            ParentPartType = BodyPartType.Torso,
        };

    private static void AssertVec2(Vector2 expected, Vector2 actual, string? message = null)
    {
        Assert.That(actual.X, Is.EqualTo(expected.X).Within(Tol), message ?? "X");
        Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(Tol), message ?? "Y");
    }

    /// <summary>
    /// Builds a standard left-leg chain: UpperLeg → LowerLeg → Foot with
    /// configurable local pitches for LowerLeg and Foot, plus one toe.
    /// All parts are at rest X=0 (centred), increasing Y.
    /// </summary>
    private static (
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> Result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> Lookup)
    BuildFullChain(
        int side = 0,
        float upperLegElevation = MathF.PI / 2f,
        float lowerLegLocalPitch = 0f,
        float footLocalPitch = 0f,
        float toeLocalPitch = 0f)
    {
        var ulKey   = (BodyPartType.UpperLeg, side);
        var llKey   = (BodyPartType.LowerLeg, side);
        var footKey = (BodyPartType.Foot, side);
        var toeKey  = (BodyPartType.Toe, side);    // same parity as side

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey]   = new(Vector2.Zero, 0f, upperLegElevation),
            [llKey]   = new(Vector2.Zero, 0f, lowerLegLocalPitch),
            [footKey] = new(Vector2.Zero, 0f, footLocalPitch),
            [toeKey]  = new(Vector2.Zero, 0f, toeLocalPitch),
        };

        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey]   = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f),    new Vector2(0.2f, 0.5f)),
            [llKey]   = Entry(BodyPartType.LowerLeg, side, new Vector2(0f, 0.55f), new Vector2(0.18f, 0.5f)),
            [footKey] = Entry(BodyPartType.Foot,     side, new Vector2(0f, 1.1f),  new Vector2(0.2f, 0.22f)),
            [toeKey]  = Entry(BodyPartType.Toe,      side, new Vector2(0f, 1.32f), new Vector2(0.05f, 0.09f)),
        };

        return (result, lookup);
    }

    // ── Basic algorithm tests ────────────────────────────────────────────────

    [Test]
    public void PostProcess_EmptyResult_DoesNotThrow()
    {
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>();
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();
        Assert.DoesNotThrow(() => Strategy.PostProcess(result, lookup));
    }

    [Test]
    public void PostProcess_NoUpperLeg_LeavesEntriesUnchanged()
    {
        var key    = (BodyPartType.Torso, 0);
        var before = new JointPoseApplier.AppliedPose(new Vector2(3f, 4f), 0.7f, 0.2f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> { [key] = before };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();

        Strategy.PostProcess(result, lookup);

        Assert.That(result[key], Is.EqualTo(before));
    }

    [Test]
    public void PostProcess_UpperLegMissingEntryLookup_SkipsThatLeg()
    {
        var ulKey  = (BodyPartType.UpperLeg, 0);
        var before = new JointPoseApplier.AppliedPose(Vector2.One, 0f, MathF.PI / 2f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> { [ulKey] = before };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();

        Strategy.PostProcess(result, lookup);

        Assert.That(result[ulKey], Is.EqualTo(before));
    }

    [Test]
    public void PostProcess_UpperLegOnly_HorizontalElevation_ReprojectsOffsetAndPitch()
    {
        int side    = 0;
        var ulKey   = (BodyPartType.UpperLeg, side);
        var ulRest  = new Vector2(0f, 0f);
        var ulNorm  = new Vector2(0.2f, 0.5f);
        float elevation = MathF.PI / 2f;

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new(Vector2.Zero, 0f, elevation),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey] = Entry(BodyPartType.UpperLeg, side, ulRest, ulNorm),
        };

        Strategy.PostProcess(result, lookup);

        var pose = result[ulKey];
        // At elevation π/2: foreshortPitch = 0, projScale = 1 → full extension, no compression.
        Assert.That(pose.AnimPitch, Is.EqualTo(0f).Within(Tol));
        Assert.That(pose.IsBackFacing, Is.False);
    }

    [Test]
    public void PostProcess_NegativeElevation_SetsBackFacing()
    {
        int side  = 0;
        var ulKey = (BodyPartType.UpperLeg, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new(Vector2.Zero, 0f, -MathF.PI / 4f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey] = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[ulKey].IsBackFacing, Is.True);
    }

    [Test]
    public void PostProcess_PositiveElevation_IsNotBackFacing()
    {
        int side  = 0;
        var ulKey = (BodyPartType.UpperLeg, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new(Vector2.Zero, 0f, MathF.PI / 4f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey] = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[ulKey].IsBackFacing, Is.False);
    }

    [Test]
    public void PostProcess_ChainPartMissingFromResult_IsSkipped_OtherPartsStillUpdated()
    {
        int side  = 0;
        var ulKey = (BodyPartType.UpperLeg, side);
        var llKey = (BodyPartType.LowerLeg, side);
        // Deliberately omit Foot from result.

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new(Vector2.Zero, 0f, MathF.PI / 2f),
            [llKey] = new(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey] = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f),    new Vector2(0.2f, 0.5f)),
            [llKey] = Entry(BodyPartType.LowerLeg, side, new Vector2(0f, 0.55f), new Vector2(0.18f, 0.5f)),
        };

        Assert.DoesNotThrow(() => Strategy.PostProcess(result, lookup));

        // LowerLeg should still be updated (offset non-zero at π/2 elevation).
        Assert.That(result[llKey].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
    }

    // ── Local pitch / chain-shift compensation tests ─────────────────────────

    [Test]
    public void PostProcess_LowerLegLocalPitch_ChangesFinalPitchAndOffset()
    {
        float localPitch = 0.4f;
        var (resultWith, lookupWith) = BuildFullChain(lowerLegLocalPitch: localPitch);
        var (resultWithout, lookupWithout) = BuildFullChain(lowerLegLocalPitch: 0f);

        Strategy.PostProcess(resultWith, lookupWith);
        Strategy.PostProcess(resultWithout, lookupWithout);

        var llKey = (BodyPartType.LowerLeg, 0);

        // Final pitch should include the local pitch contribution.
        Assert.That(resultWith[llKey].AnimPitch, Is.Not.EqualTo(resultWithout[llKey].AnimPitch).Within(Tol));
        // Chain shift should change the position to close the gap.
        Assert.That(resultWith[llKey].AnimOffset, Is.Not.EqualTo(resultWithout[llKey].AnimOffset));
    }

    [Test]
    public void PostProcess_FootLocalPitch_ChangesFinalPitchAndOffset()
    {
        // Use mid elevation so cos(pitch) stays off the renderer floor and ankle flex moves the foot.
        float elevation = MathF.PI / 4f;
        float localPitch = 0.5f;
        var (resultWith, lookupWith) = BuildFullChain(upperLegElevation: elevation, footLocalPitch: localPitch);
        var (resultWithout, lookupWithout) = BuildFullChain(upperLegElevation: elevation, footLocalPitch: 0f);

        Strategy.PostProcess(resultWith, lookupWith);
        Strategy.PostProcess(resultWithout, lookupWithout);

        var footKey = (BodyPartType.Foot, 0);

        Assert.That(resultWith[footKey].AnimPitch, Is.Not.EqualTo(resultWithout[footKey].AnimPitch).Within(Tol));
        Assert.That(resultWith[footKey].AnimOffset, Is.Not.EqualTo(resultWithout[footKey].AnimOffset));
    }

    [Test]
    public void PostProcess_FootOffset_DependsOnLowerLegLocalPitch()
    {
        // Cumulative chain shift: ancestor (LowerLeg) pitch changes affect descendant (Foot) offset.
        var (resultWith, lookupWith) = BuildFullChain(lowerLegLocalPitch: 0.5f);
        var (resultWithout, lookupWithout) = BuildFullChain(lowerLegLocalPitch: 0f);

        Strategy.PostProcess(resultWith, lookupWith);
        Strategy.PostProcess(resultWithout, lookupWithout);

        var footKey = (BodyPartType.Foot, 0);

        // Foot position must differ because the ancestor shift accumulated.
        Assert.That(resultWith[footKey].AnimOffset, Is.Not.EqualTo(resultWithout[footKey].AnimOffset));
    }

    [Test]
    public void PostProcess_ToeInheritsFootRotation()
    {
        float footRot = 0.6f;
        int side = 0;
        var ulKey   = (BodyPartType.UpperLeg, side);
        var footKey = (BodyPartType.Foot, side);
        var toeKey  = (BodyPartType.Toe, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey]   = new(Vector2.Zero, 0f, MathF.PI / 2f),
            [footKey] = new(Vector2.Zero, footRot, 0f),
            [toeKey]  = new(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey]   = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f),    new Vector2(0.2f, 0.5f)),
            [footKey] = Entry(BodyPartType.Foot,     side, new Vector2(0f, 1.1f),  new Vector2(0.2f, 0.22f)),
            [toeKey]  = Entry(BodyPartType.Toe,      side, new Vector2(0f, 1.32f), new Vector2(0.05f, 0.09f)),
        };

        Strategy.PostProcess(result, lookup);

        // Toes should inherit foot's world rotation.
        Assert.That(result[toeKey].AnimRotation, Is.EqualTo(footRot).Within(Tol));
    }

    [Test]
    public void PostProcess_TwoSides_ProcessedIndependently()
    {
        // Left leg elevated, right leg at rest.
        int leftSide  = 0;
        int rightSide = 1;
        var ulLeft    = (BodyPartType.UpperLeg, leftSide);
        var ulRight   = (BodyPartType.UpperLeg, rightSide);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulLeft]  = new(Vector2.Zero, 0f, MathF.PI / 2f),
            [ulRight] = new(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulLeft]  = Entry(BodyPartType.UpperLeg, leftSide,  new Vector2(-0.25f, 0f), new Vector2(0.2f, 0.5f)),
            [ulRight] = Entry(BodyPartType.UpperLeg, rightSide, new Vector2( 0.25f, 0f), new Vector2(0.2f, 0.5f)),
        };

        Strategy.PostProcess(result, lookup);

        // Left leg at π/2: offset non-zero (projected forward). Right leg at 0: collapsed (offset near zero).
        Assert.That(result[ulLeft].AnimOffset.Length(), Is.GreaterThan(0.1f));
        Assert.That(result[ulLeft].IsBackFacing, Is.False);
        Assert.That(result[ulRight].IsBackFacing, Is.False);
    }

    // ── Elevation clamp tests ────────────────────────────────────────────────

    [Test]
    public void PostProcess_ElevationClampedAtPi_DoesNotThrow()
    {
        var (result, lookup) = BuildFullChain(upperLegElevation: 9f);  // Way beyond π
        Assert.DoesNotThrow(() => Strategy.PostProcess(result, lookup));
    }

    /// <summary>
    /// Humanoid layout stacks thigh, shin, and foot at the same RestOffset.Y; projection must
    /// still advance each link along the chain when the leg extends (e.g. kick forward).
    /// </summary>
    [Test]
    public void PostProcess_FootPitch_ComplementsThigh_AtVerticalLeg_FullSole()
    {
        var (result, lookup) = BuildFullChain(upperLegElevation: 0f);
        Strategy.PostProcess(result, lookup);
        var footKey = (BodyPartType.Foot, 0);
        Assert.That(result[footKey].AnimPitch, Is.EqualTo(0f).Within(Tol));
    }

    [Test]
    public void PostProcess_FootPitch_ComplementsThigh_AtHorizontalLeg_EdgeOnFoot()
    {
        var (result, lookup) = BuildFullChain(upperLegElevation: MathF.PI / 2f);
        Strategy.PostProcess(result, lookup);
        var footKey = (BodyPartType.Foot, 0);
        Assert.That(result[footKey].AnimPitch, Is.EqualTo(MathF.PI / 2f).Within(Tol));
    }

    [Test]
    public void PostProcess_OverlappedRestY_ChainPartsSeparateAlongKickDirection()
    {
        int side = 0;
        var ulKey   = (BodyPartType.UpperLeg, side);
        var llKey   = (BodyPartType.LowerLeg, side);
        var footKey = (BodyPartType.Foot, side);

        float elevation = MathF.PI / 2f;
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey]   = new(Vector2.Zero, 0f, elevation),
            [llKey]   = new(Vector2.Zero, 0f, 0f),
            [footKey] = new(Vector2.Zero, 0f, 0f),
        };

        // All three share Y = 0 (overlapped column) but have distinct segment lengths.
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey]   = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f), new Vector2(0.2f, 0.5f)),
            [llKey]   = Entry(BodyPartType.LowerLeg, side, new Vector2(0f, 0f), new Vector2(0.18f, 0.45f)),
            [footKey] = Entry(BodyPartType.Foot,     side, new Vector2(0f, 0f), new Vector2(0.2f, 0.2f)),
        };

        Strategy.PostProcess(result, lookup);

        // chainDir at rot 0 is (0, -1): larger chain depth => more negative AnimOffset.Y.
        float ulY = result[ulKey].AnimOffset.Y;
        float llY = result[llKey].AnimOffset.Y;
        float ftY = result[footKey].AnimOffset.Y;

        Assert.That(llY, Is.LessThan(ulY));
        Assert.That(ftY, Is.LessThan(llY));
    }
}
