using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Depth is the distance from the original hit to the far end of
/// the brush along aim. Width is independent. A rounded entrance may extend
/// up to one radius back through the hit. No separate overlapping edit series.</summary>
public static class MiningBrush
{
    public static Excavation Create(Guid id,MetricPosition hit,Vector3D aim,double depth,double radius)
    {
        if(!double.IsFinite(depth)||depth<1||depth>100||!double.IsFinite(radius)||radius<.5||radius>4||
            !double.IsFinite(aim.LengthSquared())||aim.LengthSquared()<1e-12)
            throw new ArgumentOutOfRangeException(nameof(depth));
        var y=aim.Normalize();
        var reference=Math.Abs(y.Y)<.9?new Vector3D(0,1,0):new Vector3D(1,0,0);
        var x=Vector3D.Cross(reference,y).Normalize();
        var z=Vector3D.Cross(x,y).Normalize();
        // For a depth shorter than the brush radius retain its transverse
        // width, with a flat-ended box rather than a capsule that overcuts.
        if(depth<=radius)
            return new(id,EditKind.Remove,BrushKind.Box,hit.Translate(y*(depth*.5)),
                new(radius,depth*.5,radius),new(x,y,z));
        double half=(depth-radius)*.5;
        return new(id,EditKind.Remove,BrushKind.Capsule,hit.Translate(y*half),
            new(radius,half,radius),new(x,y,z));
    }
}
