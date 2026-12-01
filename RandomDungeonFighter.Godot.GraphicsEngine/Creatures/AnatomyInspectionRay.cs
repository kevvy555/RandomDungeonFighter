using Godot;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Pick local unit meshes without adding collision bodies to the preview world.
/// The transformed direction is intentionally not renormalized; t is world-ray distance.</summary>
public static class AnatomyInspectionRay
{
    public static float? IntersectUnit(Vector3 origin,Vector3 direction,bool rounded)
    {
        if(!origin.IsFinite()||!direction.IsFinite()||direction.LengthSquared()<1e-12f)return null;
        if(rounded)
        {
            var a=direction.LengthSquared();
            var b=origin.Dot(direction);
            var c=origin.LengthSquared()-.25f;
            if(c<=0)return 0;
            var disc=b*b-a*c;
            if(disc<0)return null;
            var t=(-b-MathF.Sqrt(disc))/a;
            return t>=0?t:null;
        }
        var enter=0f;var exit=float.PositiveInfinity;
        for(var axis=0;axis<3;axis++)
        {
            var o=origin[axis];var d=direction[axis];
            if(Math.Abs(d)<1e-8f)
            {
                if(o<-.5f||o>.5f)return null;
                continue;
            }
            var a=(-.5f-o)/d;var b=(.5f-o)/d;
            enter=Math.Max(enter,Math.Min(a,b));exit=Math.Min(exit,Math.Max(a,b));
            if(enter>exit)return null;
        }
        return enter;
    }
}
