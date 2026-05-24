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
public sealed class TailForeshorteningStrategyTest
{
    private static readonly TailForeshorteningStrategy Strategy = new();

    private static LimbLayoutEntry TailEntry(Vector2 rest) =>
        new()
        {
            Part = new BodyPartComponent(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.Tail, 0.1f, 0.5f, 0.05f),
            RestOffset = rest,
            NormSize = new Vector2(0.12f, 0.5f),
            SideIndex = 0,
            ParentPartType = BodyPartType.Torso,
        };

    [Test]
    public void PostProcess_ZeroPitchAndYaw_LeavesPoseUnchanged()
    {
        var key = (BodyPartType.Tail, 0);
        var before = new JointPoseApplier.AppliedPose(new Vector2(0.1f, 0.2f), 0.4f, 0f);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose> { [key] = before };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry> { [key] = TailEntry(new Vector2(0f, -0.8f)) };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[key], Is.EqualTo(before));
    }

    [Test]
    public void PostProcess_PositivePitch_ForeshortensTailOffset()
    {
        var key = (BodyPartType.Tail, 0);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [key] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 3f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry> { [key] = TailEntry(new Vector2(0f, -0.8f)) };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[key].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
        Assert.That(result[key].AnimPitch, Is.GreaterThan(0f));
    }
}
