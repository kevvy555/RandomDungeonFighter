using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

/// <summary>
/// Tests for <see cref="CreatureConditionEffectsController"/>.
/// Full instantiation requires MonoGame/Nez infrastructure (GPU + content pipeline), so these tests
/// verify constants and configuration values that have game-design significance.
/// </summary>
[TestFixture]
public sealed class CreatureConditionEffectsControllerTest
{
    [Test]
    public void Creature_bleed_floor_particle_render_layer_is_negative()
    {
        // Wound drip particles must render below the player and monsters (render layer 0),
        // so they appear on the dungeon floor.
        Assert.That(CreatureConditionEffectsController.CreatureBleedFloorParticleRenderLayer, Is.LessThan(0));
    }

    [Test]
    public void Creature_bleed_floor_particle_layer_is_below_hud_layer()
    {
        // The HUD render layer is 999; floor particles must never appear on top of the HUD.
        const int hudRenderLayer = 999;
        Assert.That(CreatureConditionEffectsController.CreatureBleedFloorParticleRenderLayer, Is.LessThan(hudRenderLayer));
    }
}
