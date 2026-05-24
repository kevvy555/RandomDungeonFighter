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
public sealed class QuadrupedForeshorteningStrategyTest
{
    private static readonly QuadrupedLegForeshorteningStrategy Strategy = new();

    private static LimbLayoutEntry LegEntry(BodyPartType type, int side, Vector2 rest, Vector2 norm, BodyPartType parent) =>
        new()
        {
            Part = new BodyPartComponent(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, norm.X, norm.Y, 0.05f)
            {
                SideIndex = side
            },
            RestOffset = rest,
            NormSize = norm,
            SideIndex = side,
            ParentPartType = parent,
        };

    [Test]
    public void PostProcess_ForwardStride_CompressesUpperLegChain()
    {
        int side = 0;
        var ulKey = (BodyPartType.UpperLeg, side);
        var llKey = (BodyPartType.LowerLeg, side);
        var footKey = (BodyPartType.Foot, side);

        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 2f),
            [llKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0.2f),
            [footKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [ulKey] = LegEntry(BodyPartType.UpperLeg, side, new Vector2(0f, 0.2f), new Vector2(0.18f, 0.45f), BodyPartType.Torso),
            [llKey] = LegEntry(BodyPartType.LowerLeg, side, new Vector2(0f, 0.65f), new Vector2(0.16f, 0.4f), BodyPartType.UpperLeg),
            [footKey] = LegEntry(BodyPartType.Foot, side, new Vector2(0f, 1.05f), new Vector2(0.14f, 0.2f), BodyPartType.LowerLeg),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[ulKey].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
        Assert.That(result[footKey].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
    }
}
