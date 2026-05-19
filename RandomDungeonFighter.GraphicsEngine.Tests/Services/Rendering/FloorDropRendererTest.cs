using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class FloorDropRendererTest
{
    [Test]
    public void MatchesDepth_returns_true_when_levels_equal()
    {
        Assert.That(FloorDropDepthFilter.MatchesDepth(2, 2), Is.True);
    }

    [Test]
    public void MatchesDepth_returns_false_when_levels_differ()
    {
        Assert.That(FloorDropDepthFilter.MatchesDepth(1, 2), Is.False);
    }
}
