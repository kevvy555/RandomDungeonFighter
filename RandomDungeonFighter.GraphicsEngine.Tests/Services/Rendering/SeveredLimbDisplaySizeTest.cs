using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SeveredLimbDisplaySizeTest
{
    [Test]
    public void ComputeDrawPixels_TorsoLargerThanFinger()
    {
        const float tileSize = 64f;
        var torso = SeveredLimbDisplaySize.ComputeDrawPixels(BodyPartType.Torso, tileSize);
        var finger = SeveredLimbDisplaySize.ComputeDrawPixels(BodyPartType.Finger, tileSize);
        Assert.That(torso, Is.GreaterThan(finger));
    }

    [Test]
    public void ComputeDrawPixels_ScalesWithTileSize()
    {
        var small = SeveredLimbDisplaySize.ComputeDrawPixels(BodyPartType.Head, 32f);
        var large = SeveredLimbDisplaySize.ComputeDrawPixels(BodyPartType.Head, 64f);
        Assert.That(large, Is.EqualTo(small * 2f).Within(0.01f));
    }
}
