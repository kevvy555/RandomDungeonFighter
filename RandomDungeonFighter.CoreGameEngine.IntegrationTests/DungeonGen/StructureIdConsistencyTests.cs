using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates structural metadata consistency: structure IDs are non-negative,
/// have registered display info, voxel directions are valid, and junction
/// subtypes map to valid enum ordinals.
/// </summary>
[TestFixture]
public class StructureIdConsistencyTests
{
    private SphereDungeonGenerator.GenerationResult _result;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        var sphere = CreateSphere(radius: 10.0);
        var config = DefaultConfig(roomCount: 15, minRoomCount: 3, minDungeonLevels: 3, maxDungeonLevels: 5);
        _result = GenerationTestHelper.RunGeneration(sphere: sphere, config: config);
    }

    [Test]
    public void VoxelsWithStructureIds_HaveNonNegativeIds()
    {
        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            var id = _result.DigState.GetStructureId(x, y, z);
            // id == -1 means no structure assigned (e.g., surface voxels), which is valid
            if (id != -1)
            {
                Assert.That(id, Is.GreaterThanOrEqualTo(0),
                    $"Voxel ({x},{y},{z}) has invalid structure ID {id}.");
            }
        }
    }

    [Test]
    public void VoxelsWithStructureIds_HaveRegisteredDisplayInfo()
    {
        var checkedIds = new HashSet<int>();

        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            var id = _result.DigState.GetStructureId(x, y, z);
            if (id == -1 || !checkedIds.Add(id)) continue;

            var info = _result.DigState.GetStructureInfo(id);
            Assert.That(info, Is.Not.Null,
                $"Structure ID {id} (at voxel ({x},{y},{z})) should have registered display info.");
        }
    }

    [Test]
    public void VoxelDirections_AreValidCardinalOrUnset()
    {
        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            var dir = _result.DigState.GetDirection(x, y, z);
            // 0=North, 1=East, 2=South, 3=West, 255=unset
            Assert.That(dir, Is.LessThanOrEqualTo(3).Or.EqualTo(255),
                $"Voxel ({x},{y},{z}) has invalid direction byte {dir}.");
        }
    }

    [Test]
    public void JunctionVoxelSubtypes_MapToValidJunctionType()
    {
        var validOrdinals = Enum.GetValues<JunctionType>()
            .Select(j => (byte)j)
            .ToHashSet();

        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (!_result.DigState.IsJunction(x, y, z)) continue;

            var sub = _result.DigState.GetJunctionSubtype(x, y, z);
            Assert.That(validOrdinals, Does.Contain(sub),
                $"Junction voxel ({x},{y},{z}) has subtype {sub} which is not a valid JunctionType ordinal.");
        }
    }

    [Test]
    public void CorridorVoxels_HaveDirectionSet()
    {
        var corridorVoxels = _result.DigState.DugPositions
            .Where(p => _result.DigState.IsCorridor(p.X, p.Y, p.Z))
            .ToList();

        if (corridorVoxels.Count == 0)
        {
            Assert.Inconclusive("No corridor voxels found.");
            return;
        }

        foreach (var (x, y, z) in corridorVoxels)
        {
            var dir = _result.DigState.GetDirection(x, y, z);
            Assert.That(dir, Is.LessThanOrEqualTo(3),
                $"Corridor voxel ({x},{y},{z}) should have a direction set (0-3), got {dir}.");
        }
    }

    [Test]
    public void StructureIdsOnTypedVoxels_AreAssigned()
    {
        // At least some room/corridor/door voxels should have a structure ID
        var hasRoomId = false;
        var hasCorridorId = false;

        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            var id = _result.DigState.GetStructureId(x, y, z);
            if (id == -1) continue;

            if (_result.DigState.IsRoom(x, y, z)) hasRoomId = true;
            if (_result.DigState.IsCorridor(x, y, z)) hasCorridorId = true;

            if (hasRoomId && hasCorridorId) break;
        }

        Assert.That(hasRoomId, Is.True, "At least one room voxel should have a structure ID assigned.");
        Assert.That(hasCorridorId, Is.True, "At least one corridor voxel should have a structure ID assigned.");
    }
}
