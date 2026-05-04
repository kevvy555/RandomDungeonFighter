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
/// Tests that LegForeshorteningStrategy writes the correct BodyOffset when two
/// planted feet have the same displacement, and leaves BodyOffset as Vector2.Zero
/// in cases where offset should not be applied (one leg lifted, airborne, Prone).
/// </summary>
[TestFixture]
public sealed class LegBodyOffsetTest
{
    private const float Tol = 1e-4f;
    private static readonly LegForeshorteningStrategy Strategy = new();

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

    /// <summary>
    /// Builds a minimal two-leg (UpperLeg + Foot per side) setup at
    /// elevation = π/2 (horizontal) so chain-shift compensation is zero.
    /// ULRest is the rest offset for each UpperLeg. Returns the result and lookup
    /// plus the <em>analytically expected</em> foot AnimOffset for one leg at this pose.
    /// </summary>
    private static (
        Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> Result,
        Dictionary<(BodyPartType, int), LimbLayoutEntry> Lookup,
        Vector2 ExpectedFootOffset)
    BuildTwoLegScene(float elevation = MathF.PI / 2f)
    {
        // Left = side 0, Right = side 1. Symmetric pose.
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>();
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();

        for (int side = 0; side <= 1; side++)
        {
            var ulKey   = (BodyPartType.UpperLeg, side);
            var footKey = (BodyPartType.Foot, side);

            float xSign = side == 0 ? -0.25f : 0.25f;
            var   ulRest   = new Vector2(xSign, 0f);
            var   footRest = new Vector2(xSign, 1.1f);

            result[ulKey]   = new(Vector2.Zero, 0f, elevation);
            result[footKey] = new(Vector2.Zero, 0f, 0f);

            lookup[ulKey]   = Entry(BodyPartType.UpperLeg, side, ulRest,   new Vector2(0.2f, 0.5f));
            lookup[footKey] = Entry(BodyPartType.Foot,     side, footRest, new Vector2(0.2f, 0.22f));
        }

        // Elevation = π/2, projScale = 1. Foot uses complementary elevation pitch (π/2 vs thigh 0),
        // so chain-shift compensation differs from the old all-chain-same-pitch analytic (−2.7).
        Vector2 expectedFootOffset = new(0f, -2.601f);

        return (result, lookup, expectedFootOffset);
    }

    // ── Happy path ───────────────────────────────────────────────────────────

    [Test]
    public void BothLegsPlanted_SameDisplacement_BodyOffsetEqualsFootOffset()
    {
        var (result, lookup, expectedFootOffset) = BuildTwoLegScene();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing,
            applyLegPlantBodyShift: true);

        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset.X, Is.EqualTo(expectedFootOffset.X).Within(Tol));
        Assert.That(context.BodyOffset.Y, Is.EqualTo(expectedFootOffset.Y).Within(Tol));
    }

    [Test]
    public void BodyOffset_IsAverageOfBothFootOffsets()
    {
        // Both feet at same pose → average = the common foot offset.
        var (result, lookup, expectedFootOffset) = BuildTwoLegScene();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing,
            applyLegPlantBodyShift: true);

        Strategy.PostProcess(result, lookup, context);

        // The average of two identical offsets equals the offset itself.
        Assert.That(context.BodyOffset, Is.EqualTo(expectedFootOffset).Using<Vector2>(
            (a, b) => MathF.Abs(a.X - b.X) < Tol && MathF.Abs(a.Y - b.Y) < Tol
                ? 0
                : 1));
    }

    [Test]
    public void BothLegsPlanted_BodyShiftDisabled_DefaultContext_LeavesBodyOffsetZero()
    {
        var (result, lookup, _) = BuildTwoLegScene();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);

        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset, Is.EqualTo(Vector2.Zero));
    }

    // ── No-offset conditions ─────────────────────────────────────────────────

    [Test]
    public void OneLegLifted_BodyOffsetIsZero()
    {
        var (result, lookup, _) = BuildTwoLegScene();

        // Mark the left leg as lifted (side 0).
        var contact = new GroundContactInfo(LegPlantState.Lifted, LegPlantState.Planted);
        var context = new ForeshorteningContext(contact, BodyOrientation.Standing);

        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void BothLegsAirborne_BodyOffsetIsZero()
    {
        var (result, lookup, _) = BuildTwoLegScene();
        var context = new ForeshorteningContext(GroundContactInfo.FullyAirborne, BodyOrientation.Standing);

        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void ProneOrientation_BodyOffsetIsZero()
    {
        var (result, lookup, _) = BuildTwoLegScene();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Prone);

        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void SupineOrientation_BodyOffsetIsZero()
    {
        var (result, lookup, _) = BuildTwoLegScene();
        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Supine);

        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset, Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void LessThanTwoFeetInResult_BodyOffsetIsZero()
    {
        // Only one leg in result → condition footAnimOffsets.Count >= 2 fails.
        int side  = 0;
        var ulKey = (BodyPartType.UpperLeg, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new(Vector2.Zero, 0f, MathF.PI / 2f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey] = Entry(BodyPartType.UpperLeg, side, new Vector2(0f, 0f), new Vector2(0.2f, 0.5f)),
        };

        var context = new ForeshorteningContext(GroundContactInfo.FullyGrounded, BodyOrientation.Standing);
        Strategy.PostProcess(result, lookup, context);

        Assert.That(context.BodyOffset, Is.EqualTo(Vector2.Zero));
    }
}
