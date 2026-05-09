using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that all carved voxels fall within the sphere bounds and
/// belong to allocated segments.
/// </summary>
[TestFixture]
public class BoundsValidationTests
{
    [Test]
    public void AllDugVoxels_AreInsideSphereBounds()
    {
        var sphere = CreateSphere(radius: 5.0);
        var config = DefaultConfig();
        var result = RunGeneration(sphere: sphere, config: config);

        var radiusTiles = sphere.Radius * DefaultSegSize;
        var centerAbsX = sphere.CenterX * DefaultSegSize;
        var centerAbsY = sphere.CenterY * DefaultSegSize;
        var centerAbsZ = sphere.CenterZ * DefaultSegSize;

        // Allow some margin for boundary effects and rescue corridors
        var maxDistSq = (radiusTiles + 2) * (radiusTiles + 2);

        foreach (var (x, y, z) in result.DigState.DugPositions)
        {
            var dx = x - centerAbsX;
            var dy = y - centerAbsY;
            var dz = z - centerAbsZ;
            var distSq = dx * dx + dy * dy + dz * dz;

            Assert.That(distSq, Is.LessThanOrEqualTo(maxDistSq),
                $"Dug voxel ({x},{y},{z}) is outside the sphere bounds (dist^2={distSq:F1}, max={maxDistSq:F1}).");
        }
    }

    [Test]
    public void AllRoomCentres_AreInsideSphere()
    {
        var sphere = CreateSphere(radius: 5.0);
        var config = DefaultConfig();
        var result = RunGeneration(sphere: sphere, config: config);

        var radiusTiles = sphere.Radius * DefaultSegSize;
        var centerAbsX = sphere.CenterX * DefaultSegSize;
        var centerAbsY = sphere.CenterY * DefaultSegSize;

        foreach (var room in result.Layout.Rooms)
        {
            var dx = room.CenterAbsX - centerAbsX;
            var dy = room.CenterAbsY - centerAbsY;
            var dist = Math.Sqrt(dx * dx + dy * dy);

            Assert.That(dist, Is.LessThan(radiusTiles + 1),
                $"Room centre ({room.CenterAbsX},{room.CenterAbsY}) on level {room.LevelIndex} " +
                $"is outside the sphere XY cross-section (dist={dist:F1}, radiusTiles={radiusTiles:F1}).");
        }
    }

    [Test]
    public void AllLevels_AbsZ_AreWithinSphereZRange()
    {
        var sphere = CreateSphere(radius: 5.0);
        var config = DefaultConfig();
        var result = RunGeneration(sphere: sphere, config: config);

        var sphereMinAbsZ = (long)Math.Ceiling((sphere.CenterZ - sphere.Radius) * DefaultSegSize);
        var sphereMaxAbsZ = (long)Math.Floor((sphere.CenterZ + sphere.Radius) * DefaultSegSize);

        foreach (var level in result.Layout.Levels)
        {
            Assert.That(level.AbsZ, Is.GreaterThanOrEqualTo(sphereMinAbsZ),
                $"Level {level.Index} AbsZ={level.AbsZ} is below sphere min Z={sphereMinAbsZ}.");
            Assert.That(level.AbsZ, Is.LessThanOrEqualTo(sphereMaxAbsZ),
                $"Level {level.Index} AbsZ={level.AbsZ} is above sphere max Z={sphereMaxAbsZ}.");
        }
    }

    [Test]
    public void AllocatedSegments_AllOverlapSphere()
    {
        var sphere = CreateSphere(radius: 5.0);
        var config = DefaultConfig();
        var result = RunGeneration(sphere: sphere, config: config);

        foreach (var seg in result.Layout.AllocatedSegments)
        {
            Assert.That(sphere.Overlaps(seg), Is.True,
                $"Allocated segment {seg} does not overlap the sphere.");
        }
    }
}
