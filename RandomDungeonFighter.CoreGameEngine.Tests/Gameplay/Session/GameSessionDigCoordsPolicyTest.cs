using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionDigCoordsPolicyTest
{
    [Test]
    public void GetPlayerVoxelCoords_maps_segment_and_local_tile()
    {
        var seg = new SegmentAddress(2, 3, 0);
        var (absX, absY, absZ) = GameSessionDigCoordsPolicy.GetPlayerVoxelCoords(
            seg, playerX: 10.7f, playerY: 20.2f, zSliceZ: 0.5, segmentSizeTiles: 64);
        Assert.That(absX, Is.EqualTo(2 * 64 + 10));
        Assert.That(absY, Is.EqualTo(3 * 64 + 20));
        Assert.That(absZ, Is.EqualTo(32));
    }

    [Test]
    public void GetFacingVoxelCoords_offsets_by_facing_angle()
    {
        var (fx, fy) = GameSessionDigCoordsPolicy.GetFacingVoxelCoords(10, 20, facingAngle: 0f);
        Assert.That(fx, Is.EqualTo(10));
        Assert.That(fy, Is.EqualTo(19));
    }
}
