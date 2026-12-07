using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Geology;

/// <summary>Analytic regional deformation of older horizons. Folding and uplift
/// vary continuously; fault displacement intentionally jumps across a seeded
/// curved fault trace. All horizons receive the same displacement so they
/// never intersect. This is not a geological time simulation.</summary>
public readonly record struct GeologyDeformation(double FoldMetres,double FaultMetres,double UpliftMetres)
{
    public double TotalMetres=>FoldMetres+FaultMetres+UpliftMetres;
    public static GeologyDeformation Evaluate(GeologySeed seed,Vector3D position,double radius,GeologyContext context)
    {
        double scale=Math.Clamp(radius/500_000d,.05,10);
        double regional=Math.Clamp(radius*.025,100,25_000);
        double foldWave=seed.Noise("fold",position,regional)*2-1;
        double upliftWave=seed.Noise("uplift",position,regional*3)*2-1;
        double faultTrace=seed.Noise("fault-trace",position,regional*.5)-.5;
        double faultStrength=Math.Max(context.Shear,context.Extension);
        double fold=foldWave*(12+180*context.Compression)*scale;
        double uplift=upliftWave*(20+250*Math.Max(context.Compression,context.Magmatism))*scale;
        // A signed offset across the zero contour, not an independent reroll
        // per column. No fault when the regional tectonic gate is zero.
        double fault=(faultTrace>=0?1:-1)*80*faultStrength*scale;
        return new(fold,fault,uplift);
    }
}
