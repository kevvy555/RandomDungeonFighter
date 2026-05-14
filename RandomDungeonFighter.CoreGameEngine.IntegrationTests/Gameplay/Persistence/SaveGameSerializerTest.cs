using System.Reflection;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Persistence;

[TestFixture]
public sealed class SaveGameSerializerTest
{
    [Test]
    public void SerializeDeserialize_CelestialBodyState_PreservesVoxelErosionState()
    {
        var state = new CelestialBodyState();
        state.RecordErosionHit(10, 20, 30, VoxelErosionSide.North, chipSteps: 2);
        state.RecordErosionHit(10, 20, 30, VoxelErosionSide.East, chipSteps: 3);

        var serializeMethod = typeof(SaveGameSerializer).GetMethod(
            "SerializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);
        var deserializeMethod = typeof(SaveGameSerializer).GetMethod(
            "DeserializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.That(serializeMethod, Is.Not.Null);
        Assert.That(deserializeMethod, Is.Not.Null);

        var dto = (CelestialBodyStateDto)serializeMethod!.Invoke(null, [state])!;
        var restored = (CelestialBodyState)deserializeMethod!.Invoke(null, [dto, null!])!;

        var hasErosion = restored.TryGetErosionState(10, 20, 30, out var erosion);
        Assert.That(hasErosion, Is.True);
        Assert.That(erosion.Seed, Is.Not.EqualTo(0));
        Assert.That(erosion.ChipSteps, Is.EqualTo(5));
        Assert.That(erosion.NorthHits, Is.EqualTo(1));
        Assert.That(erosion.EastHits, Is.EqualTo(1));
        Assert.That(erosion.SouthHits, Is.EqualTo(0));
        Assert.That(erosion.WestHits, Is.EqualTo(0));
        Assert.That(erosion.Revision, Is.EqualTo(2));
    }
}
