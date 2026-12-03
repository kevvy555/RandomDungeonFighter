using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Local integrated soft-tissue POC deformations. Each offset is
/// sampled on the immutable source; imported models have zero offset at neutral.</summary>
public static class FacialDetailOffsets
{
    private static float Smooth(float value)
    {
        var t=Math.Clamp(value,0,1);return t*t*(3-2*t);
    }

    private static float Oval(float x,float y,float rx,float ry)
        =>Smooth(1-x*x/(rx*rx)-y*y/(ry*ry));

    public static Vector3 Mouth(Vector3 p,HeadLandmarks landmarks,float weight,bool imported)
    {
        var y=p.Y-landmarks.MouthHeight;
        var front=Smooth(p.Z/.3f);
        if(imported)
        {
            var region=Oval(p.X,y,.4f,.18f)*front;
            return new Vector3(p.X*.75f,y*.25f,.07f)*((weight-.5f)*region);
        }
        var halfWidth=.19f+.20f*weight;
        var lipWidth=Smooth(1-p.X*p.X/(halfWidth*halfWidth));
        var creaseY=y+.025f*(p.X/halfWidth)*(p.X/halfWidth);
        // Upper/lower lip ridges and the recessed closed-mouth line.
        var upper=Smooth(1-Math.Abs(creaseY-.055f)/.065f);
        var lower=Smooth(1-Math.Abs(creaseY+.062f)/.072f);
        var crease=Smooth(1-Math.Abs(creaseY)/.043f);
        var protrusion=(.064f*upper+.078f*lower-.055f*crease)*lipWidth*front;
        return new Vector3(0,0,protrusion);
    }

    public static Vector3 Ear(Vector3 p,HeadLandmarks landmarks,float weight,bool imported)
    {
        var side=MathF.Sign(p.X);
        var sideGate=Smooth((Math.Abs(p.X)-.32f)/.26f);
        var y=p.Y-landmarks.EarHeight;
        if(imported)
        {
            // Scale the existing ear relative to its lateral attachment.
            var region=Oval(p.Z,y,.35f,.36f)*sideGate;
            return new Vector3(side*.24f,y*.7f,p.Z*.4f)*((weight-.5f)*region);
        }
        var height=.20f+.14f*weight;
        var outer=Oval(p.Z-.02f,y,.21f,height);
        var bowl=Oval(p.Z-.055f,y-.015f,.10f,height*.62f);
        var lift=(.105f+.26f*weight)*(outer-.58f*bowl)*sideGate;
        return new Vector3(side*lift,0,0);
    }

    public static Vector3 Chin(Vector3 p,HeadLandmarks landmarks,float weight,bool imported)
    {
        var y=p.Y-landmarks.ChinHeight;
        var w=Oval(p.X,y,.44f,.32f)*Smooth(p.Z/.22f);
        var strength=imported?weight-.5f:.16f+.84f*weight;
        return new Vector3(p.X*.18f,-.15f,.18f)*(strength*w);
    }
}
