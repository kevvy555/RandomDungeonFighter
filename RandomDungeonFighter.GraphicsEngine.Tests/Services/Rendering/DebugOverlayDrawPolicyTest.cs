using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class DebugOverlayDrawPolicyTest
{
    [Test]
    public void TryResolveMonsterRenderDepth_surface_without_layout_returns_zero_depth()
    {
        Assert.That(
            DebugOverlayDrawPolicy.TryResolveMonsterRenderDepth(null, isUndergroundMode: false, zSlice: 0f, segmentSizeTiles: 64,
                out var depth, out var dungeon),
            Is.True);
        Assert.That(depth, Is.EqualTo(0));
        Assert.That(dungeon, Is.EqualTo(0));
    }

    [Test]
    public void TryResolveMonsterRenderDepth_underground_without_layout_fails()
    {
        Assert.That(
            DebugOverlayDrawPolicy.TryResolveMonsterRenderDepth(null, isUndergroundMode: true, zSlice: 0f, segmentSizeTiles: 64,
                out _, out _),
            Is.False);
    }

    [Test]
    public void ComputeTorsoOutlineFilletRadius_clamps_narrow_hitboxes()
    {
        var large = DebugOverlayDrawPolicy.ComputeTorsoOutlineFilletRadius(40f, 20f);
        var narrow = DebugOverlayDrawPolicy.ComputeTorsoOutlineFilletRadius(0.6f, 0.4f);
        Assert.That(large, Is.GreaterThan(0.5f));
        Assert.That(narrow, Is.LessThanOrEqualTo(0.2f));
    }

    [Test]
    public void ComputeRotatedLocalOffset_rotates_local_axes()
    {
        var center = new Vector2(100f, 200f);
        var unrotated = DebugOverlayDrawPolicy.ComputeRotatedLocalOffset(center, 0f, 10f, 0f);
        Assert.That(unrotated.X, Is.EqualTo(110f).Within(0.01f));
        Assert.That(unrotated.Y, Is.EqualTo(200f).Within(0.01f));

        var rotated = DebugOverlayDrawPolicy.ComputeRotatedLocalOffset(center, MathF.PI * 0.5f, 10f, 0f);
        Assert.That(rotated.X, Is.EqualTo(100f).Within(0.1f));
        Assert.That(rotated.Y, Is.EqualTo(210f).Within(0.1f));
    }

    [Test]
    public void ComputeObbAxisAlignedBounds_encloses_rotated_corners()
    {
        DebugOverlayDrawPolicy.ComputeObbAxisAlignedBounds(
            new Vector2(50f, 50f), 20f, 10f, MathF.PI * 0.25f,
            out var minX, out var maxX, out var minY, out var maxY);

        Assert.That(minX, Is.LessThan(50f));
        Assert.That(maxX, Is.GreaterThan(50f));
        Assert.That(minY, Is.LessThan(50f));
        Assert.That(maxY, Is.GreaterThan(50f));
        Assert.That(maxX - minX, Is.GreaterThan(30f));
        Assert.That(maxY - minY, Is.GreaterThan(15f));
    }

    [TestCase(0.4f, 0.4f, false)]
    [TestCase(0.6f, 0.6f, true)]
    public void HasDrawableTorsoOutline_requires_minimum_half_extents(float halfW, float halfH, bool expected)
    {
        Assert.That(DebugOverlayDrawPolicy.HasDrawableTorsoOutline(halfW, halfH), Is.EqualTo(expected));
        Assert.That(DebugOverlayDrawPolicy.HasDrawableObbAxisAlignedBounds(halfW, halfH), Is.EqualTo(expected));
    }
}
