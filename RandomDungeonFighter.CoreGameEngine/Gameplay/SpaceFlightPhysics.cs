using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public readonly record struct SpaceFlightState(SpatialCoordinate Position,(double X,double Y,double Z) Velocity);

/// <summary>Existing flight dynamics expressed in canonical coordinates and tile units per second.</summary>
public static class SpaceFlightPhysics
{
    public const double ThrustMultiplier=10;
    private const double GravityStrength=.1;
    private const double Friction=.5;
    private const double MaximumSpeedSegments=5;

    public static SpaceFlightState Step(SpaceFlightState state,InputState input,double seconds,
        double walkingSpeed,int segmentSize,IReadOnlyList<(Region Region,SphereRegionShape Sphere)> bodies)
    {
        if(!double.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(!double.IsFinite(walkingSpeed)||walkingSpeed<0)throw new ArgumentOutOfRangeException(nameof(walkingSpeed));
        if(segmentSize<=0)throw new ArgumentOutOfRangeException(nameof(segmentSize));
        var (vx,vy,vz)=state.Velocity;
        if(!double.IsFinite(vx)||!double.IsFinite(vy)||!double.IsFinite(vz))
            throw new ArgumentException("Flight velocity must be finite.",nameof(state));

        double tx=(input.Right?1:0)-(input.Left?1:0);
        double ty=(input.Down?1:0)-(input.Up?1:0);
        var thrustLength=Math.Sqrt(tx*tx+ty*ty);
        if(thrustLength>0)
        {
            var accel=walkingSpeed*ThrustMultiplier*seconds/thrustLength;
            vx+=tx*accel;vy+=ty*accel;
        }

        foreach(var (_,sphere) in bodies)
        {
            var center=SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,segmentSize);
            var relative=SpatialCoordinateMath.RelativeTo(center,state.Position,segmentSize);
            var gx=relative.X/segmentSize;var gy=relative.Y/segmentSize;var gz=relative.Z/segmentSize;
            var distanceSq=gx*gx+gy*gy+gz*gz;
            if(distanceSq<1e-6)continue;
            var force=GravityStrength*sphere.Radius*sphere.Radius/distanceSq;
            var gain=force*segmentSize*seconds/Math.Sqrt(distanceSq);
            vx+=gx*gain;vy+=gy*gain;vz+=gz*gain;
        }

        var damping=Math.Exp(-Friction*seconds);
        vx*=damping;vy*=damping;vz*=damping;
        var speed=Math.Sqrt(vx*vx+vy*vy+vz*vz);
        var cap=MaximumSpeedSegments*segmentSize;
        if(speed>cap)
        {
            var scale=cap/speed;
            vx*=scale;vy*=scale;vz*=scale;
        }
        var position=SpatialCoordinateMath.Translate(state.Position,segmentSize,vx*seconds,vy*seconds,vz*seconds);
        return new(position,(vx,vy,vz));
    }
}
