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
public sealed class SpiderForeshorteningStrategyTest
{
    private static readonly SpiderLegForeshorteningStrategy Strategy = new();

    private static LimbLayoutEntry LegEntry(int side, BodyPartType type, Vector2 rest, Vector2 norm) =>
        new()
        {
            Part = new BodyPartComponent(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, norm.X, norm.Y, 0.05f)
            {
                SideIndex = side
            },
            RestOffset = rest,
            NormSize = norm,
            SideIndex = side,
            ParentPartType = type == BodyPartType.UpperLeg ? BodyPartType.Torso : BodyPartType.UpperLeg,
        };

    [Test]
    public void PostProcess_RadialUpperLeg_ElevatesForeshorteningAlongLegAxis()
    {
        var torsoKey = (BodyPartType.Torso, 0);
        var ulKey = (BodyPartType.UpperLeg, 2);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [ulKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, MathF.PI / 3f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [torsoKey] = LegEntry(0, BodyPartType.Torso, Vector2.Zero, new Vector2(0.5f, 0.4f)),
            [ulKey] = LegEntry(2, BodyPartType.UpperLeg, new Vector2(0.7f, 0.1f), new Vector2(0.12f, 0.4f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[ulKey].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
        Assert.That(result[ulKey].AnimPitch, Is.GreaterThan(0f));
    }
}
