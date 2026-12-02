using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Stable conservative lying-rest bounds in canonical axes.
/// Anatomical loss does not silently shrink the reservation. Rotation is
/// identical to the shared rig's corpse posture and facing at death.</summary>
public readonly record struct PhysicalCorpseVolume(SpatialCoordinate Center,Vector3 HalfExtents)
{
    public static Vector3 HalfExtentsAtRest(CreatureRigLayout layout,float tilesPerMetre,float facing)
    {
        if(!float.IsFinite(tilesPerMetre)||tilesPerMetre<=0||!float.IsFinite(facing))
            throw new ArgumentOutOfRangeException(nameof(tilesPerMetre));
        var half=layout.BoundsSize*tilesPerMetre*.5f;
        var frame=PhysicalRigFrame.Underground(facing);
        // Lying root rotates +90 degrees around rig X: standing height
        // becomes forward extent, and original depth becomes vertical.
        return Vector3.Max(Vector3.Abs(frame.Right)*half.X+
            Vector3.Abs(frame.Forward)*half.Y+Vector3.Abs(frame.Up)*half.Z,new Vector3(.0001f));
    }

    public static PhysicalCorpseVolume FromCorpse(CelestialBodyState body,MonsterInstance corpse,int size,float tilesPerMetre)
    {
        var layout=CreatureRigLayout.Build(corpse.BodyParts);
        var facing=corpse.DeathState?.FacingAngleAtDeath??corpse.FacingAngle;
        return new(PhysicalCorpseStacks.PosePosition(body,corpse,size,tilesPerMetre),
            HalfExtentsAtRest(layout,tilesPerMetre,facing));
    }

    public bool Overlaps(SpatialCoordinate position,Vector3 half,int size)
    {
        var delta=Vector3.Abs(PhysicalSight.Difference(position,Center,size));
        var extent=half+HalfExtents;
        return delta.X<extent.X-1e-7f&&delta.Y<extent.Y-1e-7f&&delta.Z<extent.Z-1e-7f;
    }
}
