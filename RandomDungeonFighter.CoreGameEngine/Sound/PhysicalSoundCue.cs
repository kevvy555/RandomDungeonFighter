using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Sound;

/// <summary>One presentation notification from a committed physical action.
/// Null position is listener-local; all world positions use the universal grid.</summary>
public readonly record struct PhysicalSoundCue(GameSoundId Id,SpatialCoordinate? Position=null);

/// <summary>Accumulates actual travelled distance, not requested movement.
/// Teleports, airborne motion and changed body contexts reset the cadence.</summary>
public sealed class PhysicalFootstepCadence
{
    public const double DistanceThreshold=.55;
    private double _distance;
    public bool Advance(double distance,bool grounded)
    {
        if(!grounded||!double.IsFinite(distance)||distance<=0||distance>2)
        { _distance=0;return false; }
        _distance+=distance;
        if(_distance<DistanceThreshold)return false;
        _distance%=DistanceThreshold;
        return true;
    }
    public void Reset()=>_distance=0;
}
