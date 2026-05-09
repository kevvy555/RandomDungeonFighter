using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

[TestFixture]
public class PhysicalBaseTests
{
    // Concrete test double — PhysicalBase is abstract
    private sealed class TestPhysical : PhysicalBase
    {
        public TestPhysical(double width, double height, double depth, double density)
        {
            Width = width;
            Height = height;
            Depth = depth;
            DensityResolver = _ => density;
        }

        /// <summary>Construction without setting a density resolver (resolver stays null).</summary>
        public TestPhysical(double width, double height, double depth)
        {
            Width = width;
            Height = height;
            Depth = depth;
            // DensityResolver left null intentionally
        }
    }

    [Test]
    public void Volume_IsWidthTimesHeightTimesDepth()
    {
        var obj = new TestPhysical(2.0, 3.0, 4.0, 1.0);
        Assert.That(obj.Volume, Is.EqualTo(24.0).Within(1e-10));
    }

    [Test]
    public void Mass_IsDensityTimesVolume()
    {
        var obj = new TestPhysical(2.0, 3.0, 4.0, density: 7800.0); // steel-ish
        Assert.That(obj.Mass, Is.EqualTo(7800.0 * 24.0).Within(1e-6));
    }

    [Test]
    public void Density_ResolvedFromDelegate()
    {
        var obj = new TestPhysical(1.0, 1.0, 1.0, density: 500.0);
        Assert.That(obj.Density, Is.EqualTo(500.0).Within(1e-10));
    }

    [Test]
    public void Mass_ZeroDimension_IsZero()
    {
        var obj = new TestPhysical(0.0, 3.0, 4.0, density: 7800.0);
        Assert.That(obj.Mass, Is.EqualTo(0.0));
    }

    [Test]
    public void Mass_NoDensityResolver_IsZero()
    {
        // No resolver set — density defaults to 0, so mass = 0
        var obj = new TestPhysical(2.0, 3.0, 4.0);
        Assert.That(obj.Mass, Is.EqualTo(0.0));
    }
}

[TestFixture]
public class CompositePhysicalTests
{
    private sealed class TestComponent : PhysicalBase
    {
        public TestComponent(double width, double height, double depth, double density)
        {
            Width = width;
            Height = height;
            Depth = depth;
            DensityResolver = _ => density;
        }
    }

    private sealed class TestComposite : PhysicalBase, IComposite<TestComponent>
    {
        private readonly List<TestComponent> _components;

        public TestComposite(IEnumerable<TestComponent> components)
        {
            _components = components.ToList();
        }

        public IReadOnlyList<TestComponent> Components => _components;

        // Composite mass = sum of component masses
        public override double Mass => _components.Sum(c => c.Mass);
    }

    [Test]
    public void CompositeMass_EqualsSumOfComponentMasses()
    {
        var c1 = new TestComponent(1.0, 1.0, 1.0, density: 100.0); // mass = 100
        var c2 = new TestComponent(2.0, 1.0, 1.0, density: 50.0);  // mass = 100
        var c3 = new TestComponent(1.0, 1.0, 1.0, density: 200.0); // mass = 200

        var composite = new TestComposite(new[] { c1, c2, c3 });

        Assert.That(composite.Mass, Is.EqualTo(400.0).Within(1e-6));
    }

    [Test]
    public void CompositeWithNoComponents_MassIsZero()
    {
        var composite = new TestComposite(Enumerable.Empty<TestComponent>());
        Assert.That(composite.Mass, Is.EqualTo(0.0));
    }
}

[TestFixture]
public class SpatialCoordinateTests
{
    [Test]
    public void None_IsNotValid()
    {
        Assert.That(SpatialCoordinate.None.IsValid, Is.False);
    }

    [Test]
    public void RegularCoordinate_IsValid()
    {
        var coord = new SpatialCoordinate(1, 2, 3, 10f, 20f, 0f);
        Assert.That(coord.IsValid, Is.True);
    }

    [Test]
    public void OriginCoordinate_IsValid()
    {
        var coord = new SpatialCoordinate(SegmentAddress.Origin, LocalPosition.Zero);
        Assert.That(coord.IsValid, Is.True);
    }

    [Test]
    public void None_ToStringReturnsNone()
    {
        Assert.That(SpatialCoordinate.None.ToString(), Is.EqualTo("None"));
    }

    [Test]
    public void ValidCoordinate_ToStringContainsSegAndLocal()
    {
        var coord = new SpatialCoordinate(1, 2, 3, 4f, 5f, 6f);
        Assert.That(coord.ToString(), Does.Contain("Seg").And.Contain("Local"));
    }

    [Test]
    public void None_SegmentIsInvalid()
    {
        Assert.That(SpatialCoordinate.None.Segment, Is.EqualTo(SegmentAddress.Invalid));
    }

    [Test]
    public void TwoNoneValues_AreEqual()
    {
        Assert.That(SpatialCoordinate.None, Is.EqualTo(SpatialCoordinate.None));
    }
}

[TestFixture]
public class SegmentAddressTests
{
    [Test]
    public void Invalid_HasMinLongCoordinates()
    {
        var invalid = SegmentAddress.Invalid;
        Assert.That(invalid.SegX, Is.EqualTo(long.MinValue));
        Assert.That(invalid.SegY, Is.EqualTo(long.MinValue));
        Assert.That(invalid.SegZ, Is.EqualTo(long.MinValue));
    }

    [Test]
    public void Origin_IsZero()
    {
        Assert.That(SegmentAddress.Origin.SegX, Is.EqualTo(0));
        Assert.That(SegmentAddress.Origin.SegY, Is.EqualTo(0));
        Assert.That(SegmentAddress.Origin.SegZ, Is.EqualTo(0));
    }

    [Test]
    public void Invalid_IsNotEqualToOrigin()
    {
        Assert.That(SegmentAddress.Invalid, Is.Not.EqualTo(SegmentAddress.Origin));
    }
}
