using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class ContourRendererPolicyTest
{
    [TestCase(2, true)]
    [TestCase(5, false)]
    [TestCase(10, false)]
    public void ShouldSkipContour(int count, bool expected) =>
        Assert.That(ContourRendererPolicy.ShouldSkipContour(count), Is.EqualTo(expected));

    [TestCase(4, 1)]
    [TestCase(7, 0)]
    [TestCase(9, 2)]
    public void ResolveSmoothIterations(int count, int expected) =>
        Assert.That(ContourRendererPolicy.ResolveSmoothIterations(count), Is.EqualTo(expected));

    [Test]
    public void TriangulatePolygon_produces_triangles_for_square()
    {
        var square = new List<Vector2>
        {
            new(0, 0), new(10, 0), new(10, 10), new(0, 10)
        };
        ContourRendererPolicy.EnsureCounterClockwise(square);
        var tris = ContourRendererPolicy.TriangulatePolygon(square);
        Assert.That(tris.Count, Is.EqualTo(6));
    }

    [Test]
    public void SignedArea_is_positive_for_counter_clockwise_square()
    {
        var square = new List<Vector2> { new(0, 0), new(10, 0), new(10, 10), new(0, 10) };
        Assert.That(ContourRendererPolicy.SignedArea(square), Is.GreaterThan(0f));
    }

    [Test]
    public void IsExteriorContour_compares_to_largest_area()
    {
        Assert.That(ContourRendererPolicy.IsExteriorContour(60f, 100f), Is.True);
        Assert.That(ContourRendererPolicy.IsExteriorContour(40f, 100f), Is.False);
    }

    [TestCase(0, true)]
    [TestCase(15, true)]
    [TestCase(5, false)]
    public void IsSolidCellCase(int caseIndex, bool expected) =>
        Assert.That(ContourRendererPolicy.IsSolidCellCase(caseIndex), Is.EqualTo(expected));

    [Test]
    public void GetCellCase_encodes_four_corners()
    {
        float Sample(int x, int y) => (x, y) switch { (0, 0) => 1f, (1, 0) => 1f, (1, 1) => 1f, (0, 1) => 1f, _ => 0f };
        Assert.That(ContourRendererPolicy.GetCellCase(Sample, 0, 0), Is.EqualTo(15));
        Assert.That(ContourRendererPolicy.GetCellCase((_, _) => 0f, 0, 0), Is.EqualTo(0));
    }
}
