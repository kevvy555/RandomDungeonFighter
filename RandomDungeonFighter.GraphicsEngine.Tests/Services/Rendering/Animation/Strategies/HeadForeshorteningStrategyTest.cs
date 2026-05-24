using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.Strategies;

[TestFixture]
public sealed class HeadForeshorteningStrategyTest
{
    private const float Tol = 1e-4f;
    private static readonly HeadForeshorteningStrategy Strategy = new();

    private static BodyPartComponent DummyPart(BodyPartType type, int sideIndex = 0) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, 0.2f, 0.2f, 0.1f) { SideIndex = sideIndex };

    private static LimbLayoutEntry Entry(BodyPartType type, Vector2 rest, Vector2 norm) =>
        new()
        {
            Part = DummyPart(type),
            RestOffset = rest,
            NormSize = norm,
            SideIndex = 0,
            ParentPartType = BodyPartType.Torso,
        };

    [Test]
    public void PostProcess_EmptyResult_DoesNotThrow()
    {
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>();
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>();
        Assert.DoesNotThrow(() => Strategy.PostProcess(result, lookup));
    }

    [Test]
    public void PostProcess_NoHead_LeavesOtherPartsUnchanged()
    {
        var key = (BodyPartType.Torso, 0);
        var before = new JointPoseApplier.AppliedPose(new Vector2(1f, 2f), 0.3f, 0.1f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> { [key] = before };
        Strategy.PostProcess(result, new Dictionary<(BodyPartType, int), LimbLayoutEntry>());
        Assert.That(result[key], Is.EqualTo(before));
    }

    [Test]
    public void PostProcess_HeadYawBeyondPiOver2_SetsBackFacing()
    {
        var headKey = (BodyPartType.Head, 0);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [headKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f, AnimYaw: MathF.PI * 0.75f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [headKey] = Entry(BodyPartType.Head, new Vector2(0f, 1.2f), new Vector2(0.3f, 0.35f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[headKey].IsBackFacing, Is.True);
    }

    [Test]
    public void PostProcess_HeadPitch_CompressesWidthViaOffset()
    {
        var headKey = (BodyPartType.Head, 0);
        var rest = new Vector2(0f, 1.2f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [headKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 4f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [headKey] = Entry(BodyPartType.Head, rest, new Vector2(0.3f, 0.35f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[headKey].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
        Assert.That(result[headKey].AnimPitch, Is.EqualTo(MathF.PI / 4f).Within(Tol));
    }
}
