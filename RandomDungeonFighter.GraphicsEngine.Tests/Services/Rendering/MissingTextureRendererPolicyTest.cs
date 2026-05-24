using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class MissingTextureRendererPolicyTest
{
    [Test]
    public void ShouldSkipDraw_EmptyName_ReturnsTrue()
    {
        Assert.That(
            MissingTextureRendererPolicy.ShouldSkipDraw("", new Vector2(10, 10), new Vector2(20, 20)),
            Is.True);
    }

    [Test]
    public void ComputeTextScale_NeverUpsizesBeyondOne()
    {
        var scale = MissingTextureRendererPolicy.ComputeTextScale(new Vector2(5, 5), new Vector2(100, 100));
        Assert.That(scale, Is.EqualTo(1f));
    }

    [Test]
    public void ComputeCenteredTextPosition_CentersInRect()
    {
        var rect = new Rectangle(0, 0, 100, 50);
        var pos = MissingTextureRendererPolicy.ComputeCenteredTextPosition(rect, new Vector2(40, 20));
        Assert.That(pos.X, Is.EqualTo(30f));
        Assert.That(pos.Y, Is.EqualTo(15f));
    }
}
