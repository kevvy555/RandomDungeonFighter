using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Sampling;
using WorldEngine.Spatial;

namespace WorldEngine.Generation;

/// <summary>Bounded deterministic search for dry, reasonably level original surface.
/// Final native collider clearance is checked before disembarking.</summary>
public static class LabLandingSite
{
    public static CubeSphereSurfaceAddress Find(WorldLaboratorySession session,CancellationToken token,bool reuseKnown=true,CubeSphereSurfaceAddress? avoid=null)
    {
        if(reuseKnown&&session.Ledger.Site(session.World.Planet.PlanetId) is { } known)return known.Anchor;
        var planet=session.World.Planet;
        foreach(var face in Enum.GetValues<CubeSphereFaceId>())
        foreach(double u in new[]{0d,-.4,.4,-.8,.8})
        foreach(double v in new[]{0d,-.4,.4,-.8,.8})
        {
            token.ThrowIfCancellationRequested();
            var address=new CubeSphereSurfaceAddress(face,u,v,0);
            if(avoid is { } previous&&(CubeSphereProjection.ToUnitSphere(address)-CubeSphereProjection.ToUnitSphere(previous)).Length()*planet.RadiusMeters<2000)continue;
            var sample=session.Surface.Sample(new SurfaceSampleRequest(planet.PlanetId,address));
            if(sample.WaterDepthMeters>.01||sample.Slope>.25)continue;
            var anchor=address with {ElevationMeters=sample.HeightMeters};
            var frame=new LocalPlanetFrame(planet.PlanetId,planet.RadiusMeters,anchor);
            bool safe=true;
            foreach(var offset in new Vector3D[]{new(5,0,0),new(-5,0,0),new(0,0,5),new(0,0,-5)})
            {
                var probe=PlanetCoordinates.ToSurface(frame.ToWorld(offset),planet.RadiusMeters);
                var other=session.Surface.Sample(new SurfaceSampleRequest(planet.PlanetId,probe));
                if(other.WaterDepthMeters>.01||Math.Abs(other.HeightMeters-sample.HeightMeters)>1.5){safe=false;break;}
            }
            if(safe)return anchor;
        }
        throw new InvalidOperationException("No dry low-relief landing site found in the bounded search.");
    }
}
