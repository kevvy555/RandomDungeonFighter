using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using static RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen.GenerationTestHelper;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.DungeonGen;

/// <summary>
/// Validates that VoxelDigState tile types are internally consistent.
/// Every SetRoom/SetCorridor/SetDoor/SetStairs call should also set IsDug.
/// </summary>
[TestFixture]
public class VoxelDigStateConsistencyTests
{
    private SphereDungeonGenerator.GenerationResult _result;

    [OneTimeSetUp]
    public void RunGeneration()
    {
        _result = GenerationTestHelper.RunGeneration(config: DefaultConfig(roomCount: 12));
    }

    [Test]
    public void AllRoomVoxels_AreAlsoDug()
    {
        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (_result.DigState.IsRoom(x, y, z))
            {
                Assert.That(_result.DigState.IsDug(x, y, z), Is.True,
                    $"Room voxel ({x},{y},{z}) should also be marked as dug.");
            }
        }
    }

    [Test]
    public void AllCorridorVoxels_AreAlsoDug()
    {
        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (_result.DigState.IsCorridor(x, y, z))
            {
                Assert.That(_result.DigState.IsDug(x, y, z), Is.True,
                    $"Corridor voxel ({x},{y},{z}) should also be marked as dug.");
            }
        }
    }

    [Test]
    public void AllDoorVoxels_AreAlsoDug()
    {
        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (_result.DigState.IsDoor(x, y, z))
            {
                Assert.That(_result.DigState.IsDug(x, y, z), Is.True,
                    $"Door voxel ({x},{y},{z}) should also be marked as dug.");
            }
        }
    }

    [Test]
    public void AllStairsVoxels_AreAlsoDug()
    {
        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (_result.DigState.IsStairs(x, y, z))
            {
                Assert.That(_result.DigState.IsDug(x, y, z), Is.True,
                    $"Stairs voxel ({x},{y},{z}) should also be marked as dug.");
            }
        }
    }

    [Test]
    public void DugCount_IsPositive()
    {
        Assert.That(_result.DigState.DugCount, Is.GreaterThan(0));
    }

    [Test]
    public void TypedVoxels_Exist_InDugPositions()
    {
        var hasRoom = false;
        var hasCorridor = false;

        foreach (var (x, y, z) in _result.DigState.DugPositions)
        {
            if (_result.DigState.IsRoom(x, y, z)) hasRoom = true;
            if (_result.DigState.IsCorridor(x, y, z)) hasCorridor = true;
            if (hasRoom && hasCorridor) break;
        }

        Assert.That(hasRoom, Is.True, "At least one dug voxel should be typed as Room.");
        Assert.That(hasCorridor, Is.True, "At least one dug voxel should be typed as Corridor.");
    }
}
