using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Explicit, non-mutating conversion of a saved actor center when
/// changing clearance calibration. Never searches for a different room or
/// silently relocates an airborne actor. The caller owns migration policy.</summary>
public static class PhysicalGroundPlacement
{
    public static bool TryAlignSavedCenter(TerrainMotionSolver terrain,SpatialCoordinate saved,
        PhysicalClearanceShape previous,PhysicalClearanceShape next,Vector3 up,
        out SpatialCoordinate position)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        position=saved;
        if(!saved.IsValid||!float.IsFinite(up.LengthSquared())||up.LengthSquared()<1e-8f)
            throw new ArgumentOutOfRangeException(nameof(saved));
        up=Vector3.Normalize(up);
        if(!previous.CanOccupy(terrain,saved))return false;
        if(!GroundGravity.HasSupport(terrain,saved,previous,up))
            return next.CanOccupy(terrain,saved);
        // Preserve the original support plane, including its small existing
        // contact tolerance. No terrain modification and no lateral relocation.
        // A radial up direction can meet an axis-aligned voxel face obliquely.
        // Preserve the supporting face's actual AABB extent, not capsule
        // height projected onto the radial direction.
        var oldHalf=previous.HalfExtents;var newHalf=next.HalfExtents;
        var shifts=new List<float>(3);
        void Probe(float component,float oldExtent,float newExtent,Vector3 axis)
        {
            if(Math.Abs(component)<1e-5f)return;
            var probe=axis*(-component*.025f);
            var below=SpatialCoordinateMath.Translate(saved,terrain.SegmentSize,probe.X,probe.Y,probe.Z);
            if(!previous.CanOccupy(terrain,below))
                shifts.Add((newExtent-oldExtent)/Math.Abs(component));
        }
        Probe(up.X,oldHalf.X,newHalf.X,Vector3.UnitX);
        Probe(up.Y,oldHalf.Y,newHalf.Y,Vector3.UnitY);
        Probe(up.Z,oldHalf.Z,newHalf.Z,Vector3.UnitZ);
        // Corner-only support with no identifiable face requires an explicit
        // migration decision; never guess a displacement.
        if(shifts.Count==0)return false;
        var delta=up*shifts.Max();
        var candidate=SpatialCoordinateMath.Translate(saved,terrain.SegmentSize,delta.X,delta.Y,delta.Z);
        if(!next.CanOccupy(terrain,candidate)||!GroundGravity.HasSupport(terrain,candidate,next,up))
            return false;
        position=candidate;
        return true;
    }
}
