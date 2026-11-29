using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class VoxelGeometryStateTest
{
    [Test]
    public void AllCarvingPathsNotifyOnlyWhenSolidityChanges()
    {
        var state = new VoxelGeometryState();
        var changes = new List<(long,long,long)>();
        state.VoxelChanged += (x,y,z)=>changes.Add((x,y,z));
        state.SetDug(1,2,3);
        state.SetDug(1,2,3);
        state.SetShaft(4,5,6);
        state.SetStairs(7,8,9);
        state.SetSurfaceDug(0,0,-1,2,3);
        state.UndoDug(1,2,3);
        state.UndoDug(1,2,3);
        Assert.That(changes, Is.EqualTo(new (long,long,long)[]{(1,2,3),(4,5,6),(7,8,9),(-1,2,3),(1,2,3)}));
    }
}
