using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering.Animation;

[TestFixture]
public sealed class JointPoseApplierTest
{
    private const float Tol = 1e-4f;

    private static BodyPartComponent DummyPart(BodyPartType type, int sideIndex, float w = 0.2f, float h = 0.2f) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, 0.15) { SideIndex = sideIndex };

    /// <summary>
    /// One head at SideIndex 0 with left/right ears at 0 and 1 must both inherit head rotation.
    /// Regression: parent key (Head, 1) was missing so the right ear did not cascade rotation.
    /// </summary>
    [Test]
    public void Apply_RightEarInheritsHeadRotation_WhenHeadIsOnlySideZero()
    {
        var torsoCentre = new Vector2(0f, 0f);
        var headCentre = new Vector2(0f, -0.25f);
        var leftEarRest = new Vector2(-0.35f, -0.25f);
        var rightEarRest = new Vector2(0.35f, -0.25f);

        var layout = new LimbLayoutEntry[]
        {
            new()
            {
                Part = DummyPart(BodyPartType.Torso, 0, 1f, 0.4f),
                RestOffset = torsoCentre,
                NormSize = new Vector2(1f, 0.4f),
                SideIndex = 0,
                ParentPartType = BodyPartType.Torso,
                IsOrgan = false,
            },
            new()
            {
                Part = DummyPart(BodyPartType.Head, 0, 0.4f, 0.4f),
                RestOffset = headCentre,
                NormSize = new Vector2(0.4f, 0.4f),
                SideIndex = 0,
                ParentPartType = BodyPartType.Torso,
                IsOrgan = false,
            },
            new()
            {
                Part = DummyPart(BodyPartType.Ear, 0, 0.08f, 0.12f),
                RestOffset = leftEarRest,
                NormSize = new Vector2(0.08f, 0.12f),
                SideIndex = 0,
                ParentPartType = BodyPartType.Head,
                IsOrgan = false,
            },
            new()
            {
                Part = DummyPart(BodyPartType.Ear, 1, 0.08f, 0.12f),
                RestOffset = rightEarRest,
                NormSize = new Vector2(0.08f, 0.12f),
                SideIndex = 1,
                ParentPartType = BodyPartType.Head,
                IsOrgan = false,
            },
        };

        const float headLocalRotation = 0.42f;
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.Head, 0, headLocalRotation);

        var applier = new JointPoseApplier(Array.Empty<IForeshorteningStrategy>());
        var result = applier.Apply(pose, layout, constraints: null);

        Assert.That(result.TryGetValue((BodyPartType.Ear, 0), out var leftEar), Is.True);
        Assert.That(result.TryGetValue((BodyPartType.Ear, 1), out var rightEar), Is.True);

        Assert.That(rightEar.AnimRotation, Is.EqualTo(leftEar.AnimRotation).Within(Tol));
        Assert.That(rightEar.AnimRotation, Is.EqualTo(headLocalRotation).Within(Tol));
    }
}
