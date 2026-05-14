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
    public void SerializeDeserialize_CelestialBodyState_PreservesExactErosionMaskBits()
    {
        var state = new CelestialBodyState();
        var width = 8;
        var height = 8;
        var stamp = new byte[VoxelErosionState.PackedByteCount(width, height)];
        VoxelErosionState.SetRemoved(stamp, width, 1, 2);
        VoxelErosionState.SetRemoved(stamp, width, 6, 5);
        state.ApplyErosionMask(10, 20, 30, width, height, stamp);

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

        Assert.That(restored.TryGetErosionState(10, 20, 30, out var erosion), Is.True);
        Assert.That(erosion.Width, Is.EqualTo(width));
        Assert.That(erosion.Height, Is.EqualTo(height));
        Assert.That(erosion.Revision, Is.EqualTo(1));
        Assert.That(erosion.RemovedPixelCount, Is.EqualTo(2));
        Assert.That(VoxelErosionState.IsRemoved(erosion.MaskBits, width, 1, 2), Is.True);
        Assert.That(VoxelErosionState.IsRemoved(erosion.MaskBits, width, 6, 5), Is.True);
        Assert.That(VoxelErosionState.IsRemoved(erosion.MaskBits, width, 0, 0), Is.False);
    }
}