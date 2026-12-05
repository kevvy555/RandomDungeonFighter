using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

public enum EditKind { Remove, Add }
public enum BrushKind { Sphere, Box, Capsule }

/// <summary>Brush coordinates in the same fixed physical frame as the density field.
/// Box dimensions are half extents; capsule dimensions use X radius and Y half-length (along Y).</summary>
public sealed record Excavation(Guid Id, EditKind Kind, BrushKind Shape, MetricPosition Centre, Vector3D Dimensions)
{
    public double Distance(MetricPosition position)
    {
        var p = position.RelativeTo(Centre);
        return Shape switch
        {
            BrushKind.Sphere => p.Length() - Dimensions.X,
            BrushKind.Box => BoxDistance(p,Dimensions),
            BrushKind.Capsule => new Vector3D(p.X,p.Y-Math.Clamp(p.Y,-Dimensions.Y,Dimensions.Y),p.Z).Length()-Dimensions.X,
            _ => throw new ArgumentOutOfRangeException(nameof(Shape))
        };
    }

    private static double BoxDistance(Vector3D p, Vector3D half)
    {
        var x=Math.Abs(p.X)-half.X; var y=Math.Abs(p.Y)-half.Y; var z=Math.Abs(p.Z)-half.Z;
        return new Vector3D(Math.Max(x,0),Math.Max(y,0),Math.Max(z,0)).Length()+
            Math.Min(Math.Max(x,Math.Max(y,z)),0);
    }

    public void Validate()
    {
        if(Id==Guid.Empty || !Centre.IsPlaced || !Enum.IsDefined(Kind) || !Enum.IsDefined(Shape))
            throw new ArgumentException("Invalid excavation identity, operation or frame.");
        if(!double.IsFinite(Dimensions.X)||!double.IsFinite(Dimensions.Y)||!double.IsFinite(Dimensions.Z)||
           Dimensions.X<=0||Dimensions.Y<=0||Dimensions.Z<=0)
            throw new ArgumentOutOfRangeException(nameof(Dimensions));
    }
}

/// <summary>In-memory laboratory edit ledger. Immutable snapshots permit deterministic CPU jobs.</summary>
public sealed class TerrainEdits
{
    private readonly string _frameId;
    private readonly List<Excavation> _edits = [];
    private readonly HashSet<Guid> _ids = [];
    public long Revision { get; private set; }

    public TerrainEdits(string frameId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(frameId);
        _frameId=frameId;
    }

    public bool Commit(Excavation edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        edit.Validate();
        if(edit.Centre.FrameId!=_frameId) throw new ArgumentException("Edit targets another frame.");
        if(!_ids.Add(edit.Id)) return false;
        _edits.Add(edit);
        Revision=checked(Revision+1);
        return true;
    }

    public TerrainEditSnapshot Snapshot() => new(Revision,Array.AsReadOnly(_edits.ToArray()));
    public void Reset() { _edits.Clear(); _ids.Clear(); Revision=checked(Revision+1); }
}

public sealed record TerrainEditSnapshot(long Revision, IReadOnlyList<Excavation> Operations)
{
    public double Apply(MetricPosition position,double density)
    {
        foreach(var edit in Operations)
        {
            var d=edit.Distance(position);
            density=edit.Kind==EditKind.Remove ? Math.Max(density,-d) : Math.Min(density,d);
        }
        return density;
    }
}
