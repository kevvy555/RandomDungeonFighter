using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.GraphicsTesting;

[TestFixture]
public sealed class ParticleGraphicsTestSerializationTest
{
    [Test]
    public void TryRoundTrip_preserves_settings()
    {
        var original = new ParticleGraphicsTestSettings();
        ParticleGraphicsTestRecipes.Apply(0, original);

        var ok = ParticleGraphicsTestSerialization.TryRoundTrip(original, out var roundTrip);

        Assert.That(ok, Is.True);
        Assert.That(roundTrip.MaxParticles, Is.EqualTo(original.MaxParticles));
        Assert.That(roundTrip.EmissionRate, Is.EqualTo(original.EmissionRate).Within(0.001f));
    }
}
