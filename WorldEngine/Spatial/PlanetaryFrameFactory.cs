using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.SolarSystem;

namespace WorldEngine.Spatial;

/// <summary>Physical solar-system subtree using the generated orbital headers. Galaxy and universe
/// absolute translations are deliberately not invented; they require physical catalogue placement.</summary>
public static class PlanetaryFrameFactory
{
    public const double AstronomicalUnitMetres=149_597_870_700d;

    public static ReferenceFrameRegistry Create(StarSystemRecord system,PlanetHeaderRecord active,string activeFrameId)
    {
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(active);
        ArgumentException.ThrowIfNullOrWhiteSpace(activeFrameId);
        var result=new ReferenceFrameRegistry();
        result.Add(new(system.StarSystemId,ReferenceFrameKind.StarSystem,null,null));
        foreach(var header in system.Planets)
        {
            if(header.PlanetId==active.PlanetId||header.PlanetId==activeFrameId)continue;
            Add(header,header.PlanetId);
        }
        Add(active,activeFrameId);
        return result;

        void Add(PlanetHeaderRecord header,string id)=>result.Add(new(id,ReferenceFrameKind.CelestialBody,
            system.StarSystemId,t=>Pose(system.StarSystemId,header,t)));
    }

    /// <summary>Kepler ellipse with source true anomaly at epoch zero; spin uses the source rotation
    /// period. Axial tilt is not yet applied. A missing period means fixed phase, not fabricated motion.</summary>
    public static FramePose Pose(string parent,PlanetHeaderRecord body,double epochSeconds)
    {
        if(!double.IsFinite(epochSeconds)||!double.IsFinite(body.OrbitDistanceAU)||body.OrbitDistanceAU<0||
            !double.IsFinite(body.Eccentricity)||body.Eccentricity<0||body.Eccentricity>=1||
            !double.IsFinite(body.OrbitalPhaseRadians)||!double.IsFinite(body.StaticMapAngleDegrees)||
            !double.IsFinite(body.OrbitalPeriodDays)||!double.IsFinite(body.RotationHours))
            throw new ArgumentOutOfRangeException(nameof(body));
        double a=body.OrbitDistanceAU*AstronomicalUnitMetres,e=body.Eccentricity;
        double theta=body.OrbitalPhaseRadians;
        double e0=Math.Atan2(Math.Sqrt(1-e*e)*Math.Sin(theta),e+Math.Cos(theta));
        double rate=body.OrbitalPeriodDays>0?Math.Tau/(body.OrbitalPeriodDays*86400):0;
        double mean=Math.IEEERemainder(e0-e*Math.Sin(e0)+rate*epochSeconds,Math.Tau);
        double eccentric=mean;
        for(int i=0;i<48;i++)
        {
            double error=eccentric-e*Math.Sin(eccentric)-mean;
            if(Math.Abs(error)<1e-13)break;
            eccentric-=error/(1-e*Math.Cos(eccentric));
        }
        var root=Math.Sqrt(1-e*e);
        double angle=body.StaticMapAngleDegrees*Math.PI/180;
        double c=Math.Cos(angle),s=Math.Sin(angle);
        Vector3D Rotate(double x,double z)=>new(x*c-z*s,0,x*s+z*c);
        var origin=Rotate(a*(Math.Cos(eccentric)-e),a*root*Math.Sin(eccentric));
        var derivative=rate/(1-e*Math.Cos(eccentric));
        var velocity=Rotate(-a*Math.Sin(eccentric)*derivative,a*root*Math.Cos(eccentric)*derivative);
        var spin=body.RotationHours>0?Math.Tau/(body.RotationHours*3600):0;
        return new(MetricPosition.FromMetres(parent,origin),
            FrameRotation.AroundY(Math.IEEERemainder(spin*epochSeconds,Math.Tau)),velocity,new(0,spin,0));
    }
}
