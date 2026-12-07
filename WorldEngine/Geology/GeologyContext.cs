using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;
using MineIT.WorldGeneration.Terrain.Geology;

namespace WorldEngine.Geology;

/// <summary>Original surface province is contextual evidence, not a deep-rock
/// classification. Continuous influences use signed angular distances and all
/// relevant boundary/hotspot records, not the identity of a nearest midpoint.</summary>
public sealed record GeologyContext(int PlateId,PlateCrustType? Crust,GeologyProvince SurfaceProvince,
    MountainFormationType? NearestFormation,double BoundaryDistanceMetres,
    double Compression,double Extension,double Shear,double Magmatism)
{
    public static GeologyContext Resolve(TectonicPlateLayout layout,Vector3D direction,double radius,GeologyProvince province)
    {
        if(!double.IsFinite(radius)||radius<=0||direction.LengthSquared()<1e-24)
            throw new ArgumentOutOfRangeException(nameof(radius));
        var unit=direction.Normalize();
        var plateId=layout.ResolvePlateId(unit);
        var plate=layout.Plates.FirstOrDefault(p=>p.PlateId==plateId);
        var nearest=layout.Boundaries.OrderBy(b=>AngularDistance(unit,b.MidpointDirection)).ThenBy(b=>b.SegmentId).FirstOrDefault();
        double distance=nearest is null?double.PositiveInfinity:AngularDistance(unit,nearest.MidpointDirection)*radius;
        double compression=0,extension=0,shear=0,magmatism=0;
        // Provisional regional kernels; fade to zero away from actual feature
        // directions. Midpoint proximity is not an exact plate-arc distance.
        double width=Math.Min(radius*.35,Math.Max(2000,radius*.08));
        double Influence(Vector3D centre,double stress)
        {
            double t=AngularDistance(unit,centre)*radius/width;
            if(t>=1)return 0;
            return Math.Clamp(stress,0,1)*(1-t*t)*(1-t*t);
        }
        foreach(var b in layout.Boundaries)
        {
            double w=Influence(b.MidpointDirection,b.BoundaryStress);
            switch(b.Kinematics)
            {
                case PlateBoundaryKinematics.Convergent: compression=Math.Max(compression,w);break;
                case PlateBoundaryKinematics.Divergent: extension=Math.Max(extension,w);break;
                case PlateBoundaryKinematics.Transform: shear=Math.Max(shear,w);break;
            }
            if(b.ForceCategory==MountainForceCategory.Volcanic||b.FormationType is MountainFormationType.IslandArc or MountainFormationType.VolcanicArc)
                magmatism=Math.Max(magmatism,w);
        }
        foreach(var h in layout.Hotspots)magmatism=Math.Max(magmatism,Influence(h.Direction,h.UpliftStress));
        return new(plateId,plate?.CrustType,province,nearest?.FormationType,distance,compression,extension,shear,magmatism);
    }

    public static double AngularDistance(Vector3D a,Vector3D b)
    {
        if(a.LengthSquared()<1e-24||b.LengthSquared()<1e-24)throw new ArgumentException("Zero direction.");
        // atan2 is stable near both coincident and antipodal directions.
        var u=a.Normalize();var v=b.Normalize();
        return Math.Atan2(Vector3D.Cross(u,v).Length(),Math.Clamp(Vector3D.Dot(u,v),-1,1));
    }
}
