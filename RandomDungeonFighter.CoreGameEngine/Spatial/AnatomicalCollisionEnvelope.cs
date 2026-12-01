using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Candidate upright capsule envelope derived from standing anatomy.
/// This is an experimental terrain contract, not the live actor's collision size.
/// Existing worlds remain in their established tile coordinate system.</summary>
public readonly record struct AnatomicalCollisionEnvelope(float Radius,float HalfHeight)
{
    // Current physical stairs and shafts contain one-tile clearance. The tallest
    // seeded species reaches 2.75 m, so a 3 m tile leaves 0.25 m nominal headroom.
    public const float CandidateMetresPerTile=3f;

    public static AnatomicalCollisionEnvelope FromStandingRig(CreatureRigLayout layout,
        float metresPerTile=CandidateMetresPerTile)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if(!float.IsFinite(metresPerTile)||metresPerTile<=0||
           layout.Parts.Count==0||layout.BoundsSize.X<=0||layout.BoundsSize.Y<=0||layout.BoundsSize.Z<=0)
            throw new ArgumentOutOfRangeException(nameof(metresPerTile),"Invalid physical scale or standing anatomy.");
        var radius=Math.Max(layout.BoundsSize.X,layout.BoundsSize.Z)/(2*metresPerTile);
        var halfHeight=Math.Max(radius,layout.BoundsSize.Y/(2*metresPerTile));
        var result=new AnatomicalCollisionEnvelope(radius,halfHeight);
        result.Validate();
        return result;
    }

    public float Height=>2*HalfHeight;

    /// <summary>Conservative AABB of an oriented capsule. It contains the
    /// complete capsule, so diagonal orientations can reject otherwise clear corners.</summary>
    public Vector3 ConservativeHalfExtents(Vector3 up)
    {
        Validate();
        if(!float.IsFinite(up.LengthSquared())||up.LengthSquared()<1e-8f)
            throw new ArgumentOutOfRangeException(nameof(up));
        return new Vector3(Radius)+Vector3.Abs(Vector3.Normalize(up))*(HalfHeight-Radius);
    }

    /// <summary>Conservative bounds for every orientation along the shortest
    /// directed rotation between two up vectors. Near-antipodal rotation has
    /// no unique bend plane, so reserve the full enclosing cube instead.</summary>
    public Vector3 ReorientationHalfExtents(Vector3 fromUp,Vector3 toUp)
    {
        var first=ConservativeHalfExtents(fromUp);
        var last=ConservativeHalfExtents(toUp);
        var a=Vector3.Normalize(fromUp);var b=Vector3.Normalize(toUp);
        if(a==b)return first;
        var dot=Math.Clamp(Vector3.Dot(a,b),-1f,1f);
        var tangent=b-a*dot;
        var sine=tangent.Length();
        if(sine<1e-5f)
            return dot<0?new Vector3(HalfHeight):Vector3.Min(new Vector3(HalfHeight),
                Vector3.Max(first,last)+new Vector3((HalfHeight-Radius)*1e-5f));
        tangent/=sine;
        var angle=MathF.Atan2(sine,dot);
        var maximum=new Vector3(
            ArcMaximum(a.X,tangent.X,b.X,angle),
            ArcMaximum(a.Y,tangent.Y,b.Y,angle),
            ArcMaximum(a.Z,tangent.Z,b.Z,angle));
        return new Vector3(Radius)+maximum*(HalfHeight-Radius);
    }

    private static float ArcMaximum(float a,float tangent,float b,float angle)
    {
        var result=Math.Max(Math.Abs(a),Math.Abs(b));
        // The absolute extrema of a*cos(t)+tangent*sin(t) recur every pi.
        var extremum=MathF.Atan2(tangent,a);
        if(extremum<0)extremum+=MathF.PI;
        if(extremum>=MathF.PI)extremum-=MathF.PI;
        if(extremum<=angle)
            result=Math.Max(result,MathF.Sqrt(a*a+tangent*tangent));
        return Math.Min(1,result);
    }

    public void Validate()
    {
        if(!float.IsFinite(Radius)||!float.IsFinite(HalfHeight)||Radius<=0||HalfHeight<Radius)
            throw new ArgumentOutOfRangeException(nameof(Radius),"Invalid anatomical envelope.");
    }
}
