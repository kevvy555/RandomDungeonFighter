using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.GraphicsTesting;

[TestFixture]
public sealed class ParticleGraphicsTestBlendPresetsTest
{
    [Test]
    public void Apply_preset_zero_sets_blend_modes()
    {
        ParticleGraphicsTestBlendPresets.Apply(0, out var src, out var dst);
        Assert.That(src, Is.Not.EqualTo(default(Blend)));
        Assert.That(dst, Is.Not.EqualTo(default(Blend)));
    }

    [Test]
    public void FindIndex_round_trips_applied_preset()
    {
        ParticleGraphicsTestBlendPresets.Apply(1, out var src, out var dst);
        var index = ParticleGraphicsTestBlendPresets.FindIndex(src, dst);
        Assert.That(index, Is.EqualTo(1));
    }
}
