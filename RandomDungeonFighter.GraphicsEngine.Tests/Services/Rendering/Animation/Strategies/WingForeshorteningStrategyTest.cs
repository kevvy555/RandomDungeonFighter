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
public sealed class WingForeshorteningStrategyTest
{
    private static readonly WingForeshorteningStrategy Strategy = new();

    private static LimbLayoutEntry WingEntry(int side, Vector2 rest) =>
        new()
        {
            Part = new BodyPartComponent(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.Wing, 0.5f, 0.15f, 0.05f)
            {
                SideIndex = side
            },
            RestOffset = rest,
            NormSize = new Vector2(0.5f, 0.15f),
            SideIndex = side,
            ParentPartType = BodyPartType.Torso,
        };

    [Test]
    public void PostProcess_NegativeElevation_SetsBackFacing()
    {
        var key = (BodyPartType.Wing, 0);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [key] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, -MathF.PI / 3f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [key] = WingEntry(0, new Vector2(-0.6f, 1f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[key].IsBackFacing, Is.True);
    }

    [Test]
    public void PostProcess_HorizontalWing_AppliesForeshorteningOffset()
    {
        var key = (BodyPartType.Wing, 1);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [key] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [key] = WingEntry(1, new Vector2(0.6f, 1f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[key].AnimOffset.X, Is.Not.EqualTo(0f).Within(1e-4f));
        Assert.That(result[key].AnimPitch, Is.EqualTo(MathF.PI / 2f).Within(1e-4f));
    }
}
