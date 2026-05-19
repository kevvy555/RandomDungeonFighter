using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.World.Pickup;

[TestFixture]
public sealed class LocalTileBoundsTest
{
    [Test]
    public void Contains_returns_true_at_center()
    {
        var bounds = LocalTileBounds.FromUniformHalfExtent(5f, 5f, 0.25f);
        Assert.That(bounds.Contains(5f, 5f), Is.True);
    }

    [Test]
    public void Contains_returns_true_on_edge()
    {
        var bounds = LocalTileBounds.FromUniformHalfExtent(0f, 0f, 0.25f);
        Assert.That(bounds.Contains(0.25f, 0f), Is.True);
        Assert.That(bounds.Contains(-0.25f, 0f), Is.True);
    }

    [Test]
    public void Contains_returns_false_outside_bounds()
    {
        var bounds = LocalTileBounds.FromUniformHalfExtent(0f, 0f, 0.25f);
        Assert.That(bounds.Contains(0.26f, 0f), Is.False);
        Assert.That(bounds.Contains(0f, 0.26f), Is.False);
    }

    [Test]
    public void FromPixelDrawSize_matches_half_extent_in_tiles()
    {
        var bounds = LocalTileBounds.FromPixelDrawSize(10f, 10f, 24f, 72f);
        Assert.That(bounds.Contains(10.16f, 10f), Is.True);
        Assert.That(bounds.Contains(10.18f, 10f), Is.False);
    }
}
