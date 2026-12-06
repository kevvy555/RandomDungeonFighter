namespace WorldEngine.Streaming;

/// <summary>Visual approximation, not atmospheric pressure or flight physics.</summary>
public static class AtmospherePresentation
{
    public static double SkyWeight(double height,double radius,double density)
    {
        if(!double.IsFinite(height)||!double.IsFinite(radius)||radius<=0||!double.IsFinite(density))
            throw new ArgumentOutOfRangeException();
        if(density<=0)return 0;
        var scaleHeight=Math.Clamp(radius*.0013,2000,18000)*Math.Clamp(density,.1,3);
        return Math.Clamp(density,0,1)*Math.Exp(-Math.Max(0,height)/scaleHeight);
    }
}
