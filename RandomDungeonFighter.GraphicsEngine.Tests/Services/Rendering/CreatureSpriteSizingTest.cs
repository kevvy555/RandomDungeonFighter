using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CreatureSpriteSizingTest
{
    [Test]
    public void BaseBodyPixelSize_IsTileTimesScale()
    {
        Assert.That(CreatureSpriteSizing.BaseBodyPixelSize(72f, 1f), Is.EqualTo(72f));
        Assert.That(CreatureSpriteSizing.BaseBodyPixelSize(100f, 0.5f), Is.EqualTo(50f));
    }

    [Test]
    public void PlayerLimbBodyPixelSize_AppliesCorpseAndWalkBobOnTopOfBase()
    {
        var basePx = CreatureSpriteSizing.BaseBodyPixelSize(80f, 1.25f);
        var withMods = CreatureSpriteSizing.PlayerLimbBodyPixelSize(80f, 1.25f, 0.8f, 1.1f);
        Assert.That(withMods, Is.EqualTo(basePx * 0.8f * 1.1f).Within(1e-5f));
    }

    [Test]
    public void BaseBodyPixelSize_MatchesMonsterAndRemotePlayerTileConvention()
    {
        const float tile = 64f;
        const float scale = 0.75f;
        var body = CreatureSpriteSizing.BaseBodyPixelSize(tile, scale);
        Assert.That(body, Is.EqualTo(tile * scale));
    }
}
