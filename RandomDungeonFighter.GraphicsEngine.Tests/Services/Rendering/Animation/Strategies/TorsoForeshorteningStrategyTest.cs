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
public sealed class TorsoForeshorteningStrategyTest
{
    private static readonly TorsoForeshorteningStrategy Strategy = new();

    private static BodyPartComponent DummyPart(BodyPartType type, int side = 0) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, 0.3f, 0.4f, 0.1f) { SideIndex = side };

    private static LimbLayoutEntry Entry(BodyPartType type, int side, Vector2 rest, Vector2 norm) =>
        new()
        {
            Part = DummyPart(type, side),
            RestOffset = rest,
            NormSize = norm,
            SideIndex = side,
            ParentPartType = BodyPartType.Torso,
        };

    [Test]
    public void PostProcess_NoTorso_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => Strategy.PostProcess([], []));
    }

    [Test]
    public void PostProcess_TorsoYaw_ShiftsShoulderEntry()
    {
        var torsoKey = (BodyPartType.Torso, 0);
        var shoulderKey = (BodyPartType.Shoulder, 0);
        var result = new Dictionary<(BodyPartType, int), JointPoseApplier.AppliedPose>
        {
            [torsoKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f, AnimYaw: MathF.PI / 6f),
            [shoulderKey] = new JointPoseApplier.AppliedPose(Vector2.Zero, 0f, 0f),
        };
        var lookup = new Dictionary<(BodyPartType, int), LimbLayoutEntry>
        {
            [torsoKey] = Entry(BodyPartType.Torso, 0, new Vector2(0f, 1f), new Vector2(0.4f, 0.6f)),
            [shoulderKey] = Entry(BodyPartType.Shoulder, 0, new Vector2(-0.2f, 0.8f), new Vector2(0.15f, 0.12f)),
        };

        Strategy.PostProcess(result, lookup);

        Assert.That(result[shoulderKey].AnimOffset, Is.Not.EqualTo(Vector2.Zero));
    }
}
