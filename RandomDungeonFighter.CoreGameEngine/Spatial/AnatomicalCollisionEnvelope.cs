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

    public void Validate()
    {
        if(!float.IsFinite(Radius)||!float.IsFinite(HalfHeight)||Radius<=0||HalfHeight<Radius)
            throw new ArgumentOutOfRangeException(nameof(Radius),"Invalid anatomical envelope.");
    }
}
