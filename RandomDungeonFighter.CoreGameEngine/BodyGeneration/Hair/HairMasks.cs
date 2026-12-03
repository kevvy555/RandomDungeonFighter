using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

/// <summary>Head-specific region classification, separate from generic surface sampling.
/// Smooth masks use the immutable normalized head coordinates and calibrated landmarks.</summary>
public static class HairMasks
{
    private static float Smooth(float x){var t=Math.Clamp(x,0,1);return t*t*(3-2*t);}
    private static float Oval(float x,float y,float rx,float ry)=>Smooth(1-x*x/(rx*rx)-y*y/(ry*ry));

    public static float Weight(HairRegion region,Vector3 p,HeadLandmarks l)
    {
        var x=Math.Abs(p.X);var front=Smooth((p.Z-.08f)/.22f);
        var side=Smooth((x-.34f)/.24f);
        var rear=Smooth((-p.Z+.12f)/.35f);
        // Protect the eye and lip surfaces even for fully furred creatures.
        var eye=Oval(x-l.EyeSpacing,p.Y-l.EyeHeight,.26f,.20f)*front;
        var lip=Oval(p.X,p.Y-l.MouthHeight,.37f,.14f)*front;
        var nose=Oval(p.X,p.Y-l.NoseHeight,.16f,.24f)*front;
        var protect=(1-eye)*(1-lip)*(1-nose);
        var w=region switch
        {
            HairRegion.ScalpTop=>Smooth((p.Y-.50f)/.22f)*Smooth((.46f-x)/.25f),
            HairRegion.ScalpSides=>Smooth((p.Y-.25f)/.22f)*side*(1-rear*.5f),
            HairRegion.ScalpRear=>Smooth((p.Y+.22f)/.35f)*rear,
            HairRegion.Brows=>Oval(x-l.EyeSpacing,p.Y-l.EyeHeight-.24f,.24f,.075f)*front,
            HairRegion.Sideburns=>Oval(x-.56f,p.Y-.08f,.18f,.40f)*(1-rear),
            HairRegion.Moustache=>Oval(p.X,p.Y-l.MouthHeight-.16f,.32f,.095f)*front,
            HairRegion.Chin=>Oval(p.X,p.Y-l.ChinHeight,.40f,.32f)*front,
            HairRegion.Jaw=>Oval(x-.39f,p.Y+.62f,.32f,.31f)*front,
            HairRegion.Cheeks=>Oval(x-.43f,p.Y+.23f,.26f,.30f)*front,
            HairRegion.Ears=>Oval(p.Z-.02f,p.Y-l.EarHeight,.23f,.30f)*side,
            HairRegion.FullHead=>1f,
            _=>throw new ArgumentOutOfRangeException(nameof(region))
        };
        return w*protect;
    }

    public static (float Density,float Length,HairRegion Region) Sample(Vector3 p,HeadLandmarks l,HairSettings settings)
    {
        float best=0,length=0;var selected=HairRegion.FullHead;
        for(var i=0;i<settings.Regions.Count;i++)
        {
            var growth=settings.Regions[i];
            var weight=Weight((HairRegion)i,p,l)*growth.Density;
            if(growth.Length>0&&weight>best){best=weight;length=growth.Length;selected=(HairRegion)i;}
        }
        return(best,length,selected);
    }
}
