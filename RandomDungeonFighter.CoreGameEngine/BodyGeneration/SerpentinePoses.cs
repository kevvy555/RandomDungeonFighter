using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum SerpentineMotion { Idle,Slither,Sidewind,Coil,Uncoil,Rear,Strike,TongueFlick,JawOpen,HoodExpand }
public static class SerpentinePoses
{
    public static IReadOnlyDictionary<int,Quaternion> Rotations(SerpentineGeometry geometry,SerpentineMotion motion,
        float seconds,float jawDegrees=0,float tongueDegrees=0,float hoodExpansion=1)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        if(!Enum.IsDefined(motion)||!float.IsFinite(seconds)||!float.IsFinite(jawDegrees)||!float.IsFinite(tongueDegrees)||!float.IsFinite(hoodExpansion))
            throw new ArgumentOutOfRangeException(nameof(motion));
        var p=geometry.Parameters;var result=new Dictionary<int,Quaternion>();
        var phase=(seconds%1000)*3;var previous=Quaternion.Identity;
        for(var i=0;i<p.SpineBones;i++)
        {
            var t=(float)i/(p.SpineBones-1);
            var (yaw,pitch)=Target(motion,t,phase);
            var desired=Quaternion.CreateFromYawPitchRoll(yaw,pitch,0);
            var local=Quaternion.Normalize(Quaternion.Inverse(previous)*desired);
            var max=Math.Min(.7f,p.Length/(p.SpineBones-1)/Math.Max(.015f,p.Width*.65f));
            var angle=2*MathF.Acos(Math.Clamp(MathF.Abs(local.W),0,1));
            if(i>0&&angle>max)local=Quaternion.Slerp(Quaternion.Identity,local,max/angle);
            result[i]=local;previous=Quaternion.Normalize(previous*local);
        }
        // Limit local curvature first, then back off when non-neighbouring
        // spine samples approach within their approximate body diameter.
        for(var attempt=0;attempt<6&&Intersects(geometry,result);attempt++)
            for(var i=0;i<p.SpineBones;i++)result[i]=Quaternion.Slerp(Quaternion.Identity,result[i],.7f);
        if(Intersects(geometry,result))
            for(var i=0;i<p.SpineBones;i++)result[i]=Quaternion.Identity;
        if(motion==SerpentineMotion.TongueFlick)tongueDegrees+=22*MathF.Sin(phase*6);
        if(motion==SerpentineMotion.JawOpen||motion==SerpentineMotion.Strike)jawDegrees=Math.Max(jawDegrees,65*(.5f+.5f*MathF.Sin(phase)));
        if(motion==SerpentineMotion.HoodExpand)hoodExpansion=.5f+.5f*MathF.Sin(phase);
        foreach(var b in geometry.Geometry.Skeleton.Bones)
        {
            if(b.Name=="Jaw")result[b.Index]=Quaternion.CreateFromAxisAngle(Vector3.UnitX,-Math.Clamp(jawDegrees,0,85)*MathF.PI/180);
            if(b.Name=="Tongue")result[b.Index]=Quaternion.CreateFromAxisAngle(Vector3.UnitY,Math.Clamp(tongueDegrees,-30,30)*MathF.PI/180);
            if(b.Name.StartsWith("Hood_",StringComparison.Ordinal))
            {
                var side=b.Name.StartsWith("Hood_L_",StringComparison.Ordinal)?-1:1;
                result[b.Index]=Quaternion.CreateFromAxisAngle(Vector3.UnitZ,side*(1-Math.Clamp(hoodExpansion,0,1))*1.2f);
            }
        }
        return result;
    }

    private static (float Yaw,float Pitch) Target(SerpentineMotion motion,float t,float phase)=>motion switch
    {
        SerpentineMotion.Idle or SerpentineMotion.TongueFlick or SerpentineMotion.JawOpen or SerpentineMotion.HoodExpand=>(.06f*MathF.Sin(phase+t*3),0),
        SerpentineMotion.Slither=>(.8f*MathF.Sin(t*MathF.Tau*1.5f-phase),0),
        SerpentineMotion.Sidewind=>(.72f*MathF.Sin(t*MathF.Tau*1.5f-phase),.20f*MathF.Cos(t*MathF.Tau*1.5f-phase)),
        SerpentineMotion.Coil=>(t*MathF.Tau*1.15f,0),
        SerpentineMotion.Uncoil=>(t*MathF.Tau*1.15f*(.5f+.5f*MathF.Cos(phase)),0),
        SerpentineMotion.Rear=>(0,1.0f*MathF.Exp(-t*5)),
        SerpentineMotion.Strike=>(.18f*MathF.Sin(t*5),(.65f+.35f*MathF.Cos(phase))*MathF.Exp(-t*6)),
        _=>throw new ArgumentOutOfRangeException(nameof(motion))
    };

    private static bool Intersects(SerpentineGeometry g,IReadOnlyDictionary<int,Quaternion> rotations)
    {
        var skeleton=g.Geometry.Skeleton;var skin=skeleton.SkinMatrices(rotations);
        var count=g.Parameters.SpineBones;var min=g.Parameters.Width*.75f;
        var step=g.Parameters.Length/(count-1);var skip=Math.Max(3,(int)MathF.Ceiling(min/step)+1);
        for(var i=0;i<count;i++)
        for(var j=i+skip;j<count;j++)
        {
            var a=Vector3.Transform(skeleton.Bones[i].Pivot,skin[i]);
            var b=Vector3.Transform(skeleton.Bones[j].Pivot,skin[j]);
            if(Vector3.DistanceSquared(a,b)<min*min)return true;
        }
        return false;
    }
}
