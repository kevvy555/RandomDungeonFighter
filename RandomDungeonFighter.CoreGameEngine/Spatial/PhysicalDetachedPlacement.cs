using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Doors;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Find a nearby unobstructed anchor for the whole detached branch.
/// Bounded deterministic placement, not a second rigid-body simulation.</summary>
public static class PhysicalDetachedPlacement
{
    public static bool IsClear(WorldVolumeQueries world,CelestialBodyState body,SpatialCoordinate anchor,Vector3 extent)
    {
        if(!anchor.IsValid||!float.IsFinite(extent.LengthSquared())||extent.X<=0||extent.Y<=0||extent.Z<=0)
            return false;
        var half=extent*.5f;
        var minimum=SpatialCoordinateMath.Translate(anchor,world.SegmentSize,-half.X,-half.Y,-half.Z);
        return world.HasClearance(minimum,extent.X,extent.Y,extent.Z)&&
            !PhysicalDoorCollision.IsBlocked(body.Doors,anchor,half,world.SegmentSize)&&
            !PhysicalCorpseStacks.BlocksVolume(body,anchor,half,world.SegmentSize);
    }

    public static bool TryFind(WorldVolumeQueries world,CelestialBodyState body,SpatialCoordinate hit,
        DetachedAnatomyShape anatomy,out SpatialCoordinate anchor)
    {
        anchor=hit;
        if(!hit.IsValid||!anatomy.IsValid())return false;
        var extent=anatomy.GroundExtent();
        if(IsClear(world,body,hit,extent))return true;
        // Nearest candidates first; prefer vertical lift at equal distance.
        // At most 342 nearby candidates; no search outside the hit neighborhood.
        var offsets=new List<Vector3>();
        for(var x=-3;x<=3;x++)
        for(var y=-3;y<=3;y++)
        for(var z=-3;z<=3;z++)
        {
            var d=new Vector3(x,y,z)*.25f;
            if(d.LengthSquared()>0&&d.LengthSquared()<=.75f*.75f)offsets.Add(d);
        }
        foreach(var d in offsets.OrderBy(d=>d.LengthSquared()).ThenByDescending(d=>d.Z).ThenBy(d=>d.X).ThenBy(d=>d.Y))
        {
            var candidate=SpatialCoordinateMath.Translate(hit,world.SegmentSize,d.X,d.Y,d.Z);
            if(!IsClear(world,body,candidate,extent)||
               !PhysicalSight.IsClear(world,body.Doors,hit,candidate)||
               PhysicalCorpseStacks.BlocksRay(body,hit,candidate,world.SegmentSize))continue;
            anchor=candidate;return true;
        }
        return false;
    }
}
