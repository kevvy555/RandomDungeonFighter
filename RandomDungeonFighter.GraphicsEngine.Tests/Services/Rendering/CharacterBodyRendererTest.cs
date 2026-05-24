using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;
namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CharacterBodyRendererTest
{
    [Test]
    public void Update_advances_walk_cycle_when_moving()
    {
        var renderer = new CharacterBodyRenderer();
        renderer.Update(0.1f, isMoving: true);
        Assert.That(renderer.WalkCyclePhase, Is.GreaterThan(0f));
    }

    [Test]
    public void Update_returns_phase_to_zero_when_idle_long_enough()
    {
        var renderer = new CharacterBodyRenderer { WalkCyclePhase = MathHelper.Pi };
        renderer.Update(2f, isMoving: false);
        Assert.That(renderer.WalkCyclePhase, Is.EqualTo(0f));
    }

    [Test]
    public void TryLoad_with_null_textures_leaves_not_loaded()
    {
        var renderer = new CharacterBodyRenderer();
        Assert.That(renderer.TryLoad(_ => null), Is.False);
        Assert.That(renderer.IsLoaded, Is.False);
    }

    [Test]
    public void SetBodyLayout_with_empty_parts_keeps_renderer_constructible()
    {
        var renderer = new CharacterBodyRenderer();
        Assert.DoesNotThrow(() => renderer.SetBodyLayout(Array.Empty<BodyPartComponent>()));
    }

    [Test]
    public void Walk_cycle_policy_matches_renderer_update()
    {
        var phase = 0f;
        phase = CharacterWalkCyclePolicy.AdvanceWalkCyclePhase(phase, 0.05f, isMoving: true);
        var renderer = new CharacterBodyRenderer();
        renderer.Update(0.05f, isMoving: true);
        Assert.That(renderer.WalkCyclePhase, Is.EqualTo(phase).Within(0.0001f));
    }

    [TestCase(0.5f, 1.3f)]
    [TestCase(0f, 1f)]
    [TestCase(1f, 1f)]
    public void ComputeJumpBodyScale_peaks_mid_arc(float progress, float expectedScale)
    {
        Assert.That(CharacterWalkCyclePolicy.ComputeJumpBodyScale(progress), Is.EqualTo(expectedScale).Within(0.001f));
    }

    [Test]
    public void ComputeFallbackBodyRect_is_square_around_centre()
    {
        var rect = CharacterWalkCyclePolicy.ComputeFallbackBodyRect(new Vector2(100, 120), 40f);
        Assert.That(rect.Width, Is.EqualTo(40));
        Assert.That(rect.X, Is.EqualTo(80));
        Assert.That(rect.Y, Is.EqualTo(100));
    }
}
