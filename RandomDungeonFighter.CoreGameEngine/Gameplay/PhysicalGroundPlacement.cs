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
        var delta=up*(next.HalfHeight-previous.HalfHeight);
        var candidate=SpatialCoordinateMath.Translate(saved,terrain.SegmentSize,delta.X,delta.Y,delta.Z);
        if(!next.CanOccupy(terrain,candidate)||!GroundGravity.HasSupport(terrain,candidate,next,up))
            return false;
        position=candidate;
        return true;
    }
}
