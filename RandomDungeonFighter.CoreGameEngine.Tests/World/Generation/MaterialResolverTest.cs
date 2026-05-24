using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Generation;

[TestFixture]
public sealed class MaterialResolverTest
{
    [Test]
    public void Resolve_surface_tile_uses_primary_band_material()
    {
        var profile = new BodyMaterialProfile(
            new DefinitionId("mat_default"),
            [
                new DepthBand(0f, 1f, new DefinitionId("mat_stone"), Array.Empty<VeinEntry>())
            ]);
        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, radius: 10.0);

        var material = MaterialResolver.Resolve(profile, sphere, segSize: 32, absX: 16, absY: 16, absZ: 16);

        Assert.That(material.Value, Is.EqualTo("mat_stone"));
    }

    [Test]
    public void Resolve_unknown_depth_falls_back_to_default()
    {
        var profile = new BodyMaterialProfile(
            new DefinitionId("mat_fallback"),
            Array.Empty<DepthBand>());
        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, radius: 5.0);

        var material = MaterialResolver.Resolve(profile, sphere, segSize: 16, absX: 0, absY: 0, absZ: 0);

        Assert.That(material.Value, Is.EqualTo("mat_fallback"));
    }

    [Test]
    public void ComputeDepthFraction_center_is_near_one()
    {
        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, radius: 4.0);
        const int segSize = 32;
        var abs = (long)(0.5 * segSize);

        var depth = MaterialResolver.ComputeDepthFraction(sphere, segSize, abs, abs, abs);

        Assert.That(depth, Is.GreaterThan(0.9f));
    }

    [Test]
    public void ComputeDepthFraction_surface_point_is_near_zero()
    {
        var sphere = new SphereRegionShape(0.5, 0.5, 0.5, radius: 4.0);
        const int segSize = 32;
        var absX = (long)((0.5 + sphere.Radius) * segSize - 0.5);

        var depth = MaterialResolver.ComputeDepthFraction(sphere, segSize, absX, absX, absX);

        Assert.That(depth, Is.LessThan(0.1f));
    }
}
