using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.GraphicsTesting;

[TestFixture]
public sealed class ParticleGraphicsTestSerializationTests
{
    [Test]
    public void Json_round_trip_preserves_core_fields()
    {
        var original = new ParticleGraphicsTestSettings();
        ParticleGraphicsTestRecipes.Apply(1, original);
        original.EmitterVisualScale = 1.25f;
        original.LocalOffsetX = 12f;
        original.LocalOffsetY = -7f;
        original.CollisionLayersMask = Nez.Physics.AllLayers;

        var json = ParticleGraphicsTestSerialization.Serialize(original);
        var roundTrip = new ParticleGraphicsTestSettings();
        ParticleGraphicsTestSerialization.DeserializeInto(json, roundTrip);

        Assert.That(roundTrip.EmitterType, Is.EqualTo(original.EmitterType));
        Assert.That(roundTrip.EmissionRate, Is.EqualTo(original.EmissionRate).Within(1e-4));
        Assert.That(roundTrip.EmitterVisualScale, Is.EqualTo(original.EmitterVisualScale).Within(1e-6));
        Assert.That(roundTrip.LocalOffsetX, Is.EqualTo(original.LocalOffsetX).Within(1e-4));
        Assert.That(roundTrip.BlendPresetIndex, Is.EqualTo(original.BlendPresetIndex));
        Assert.That(roundTrip.SpriteMode, Is.EqualTo(original.SpriteMode));
        Assert.That(roundTrip.CollisionLayersMask, Is.EqualTo(original.CollisionLayersMask));
        Assert.That(roundTrip.StartColor, Is.EqualTo(original.StartColor));
    }

    [Test]
    public void Preset_colors_cover_ten_named_swatches()
    {
        Assert.That(ParticleGraphicsTestPresetColors.Count, Is.EqualTo(10));
        Assert.That(ParticleGraphicsTestPresetColors.Names.Length, Is.EqualTo(10));
        for (var i = 0; i < 10; i++)
            Assert.That(ParticleGraphicsTestPresetColors.Get(i), Is.Not.EqualTo(Color.Transparent));
    }

    [Test]
    public void Blend_presets_cover_four_modes()
    {
        Assert.That(ParticleGraphicsTestBlendPresets.Count, Is.EqualTo(4));
        for (var i = 0; i < ParticleGraphicsTestBlendPresets.Count; i++)
        {
            ParticleGraphicsTestBlendPresets.Apply(i, out var s, out var d);
            var idx = ParticleGraphicsTestBlendPresets.FindIndex(s, d);
            Assert.That(idx, Is.EqualTo(i));
        }
    }

    [Test]
    public void Apply_visual_scale_multiplies_particle_sizes()
    {
        ParticleGraphicsTestSettings.ApplyVisualScaleToParticleSizes(
            2f, 0.5f, 3f, 0.25f,
            2f,
            out var start, out var sv, out var finish, out var fv);

        Assert.That(start, Is.EqualTo(4f).Within(1e-5));
        Assert.That(sv, Is.EqualTo(1f).Within(1e-5));
        Assert.That(finish, Is.EqualTo(6f).Within(1e-5));
        Assert.That(fv, Is.EqualTo(0.5f).Within(1e-5));
    }
}
