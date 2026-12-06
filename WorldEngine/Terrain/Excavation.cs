using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

public enum EditKind { Remove, Add }
public enum BrushKind { Sphere, Box, Capsule }

/// <summary>Brush coordinates in the same fixed physical frame as the density field.
/// Box dimensions are half extents; capsule dimensions use X radius and Y half-length (along Y).</summary>
public sealed record Excavation(Guid Id, EditKind Kind, BrushKind Shape, MetricPosition Centre, Vector3D Dimensions, BrushBasis? Basis = null)
{
    public double Distance(MetricPosition position)
    {
        var p = position.RelativeTo(Centre);
        if (Basis is { } basis) p = basis.ToLocal(p);
        return Shape switch
        {
            BrushKind.Sphere => p.Length() - Dimensions.X,
            BrushKind.Box => BoxDistance(p,Dimensions),
            BrushKind.Capsule => new Vector3D(p.X,p.Y-Math.Clamp(p.Y,-Dimensions.Y,Dimensions.Y),p.Z).Length()-Dimensions.X,
            _ => throw new ArgumentOutOfRangeException(nameof(Shape))
        };
    }

    public double ProjectedRadius(Vector3D axis)
    {
        var basis=Basis??new BrushBasis(new(1,0,0),new(0,1,0),new(0,0,1));
        return Shape switch
        {
            BrushKind.Sphere=>Dimensions.X,
            BrushKind.Capsule=>Dimensions.X+Math.Abs(Vector3D.Dot(axis,basis.Y))*Dimensions.Y,
            BrushKind.Box=>Math.Abs(Vector3D.Dot(axis,basis.X))*Dimensions.X+
                Math.Abs(Vector3D.Dot(axis,basis.Y))*Dimensions.Y+
                Math.Abs(Vector3D.Dot(axis,basis.Z))*Dimensions.Z,
            _=>throw new ArgumentOutOfRangeException(nameof(Shape))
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
        Basis?.Validate();
    }
}

/// <summary>Frozen orthonormal brush axes in the planetary frame, independent of the view origin.</summary>
public sealed record BrushBasis(Vector3D X, Vector3D Y, Vector3D Z)
{
    public static BrushBasis FromFrame(LocalPlanetFrame frame) => new(frame.East,frame.Up,frame.North);
    public Vector3D ToLocal(Vector3D delta) => new(Vector3D.Dot(delta,X),Vector3D.Dot(delta,Y),Vector3D.Dot(delta,Z));

    public void Validate()
    {
        const double tolerance=1e-8;
        static bool Finite(Vector3D v) => double.IsFinite(v.X)&&double.IsFinite(v.Y)&&double.IsFinite(v.Z);
        if(!Finite(X)||!Finite(Y)||!Finite(Z)||
           Math.Abs(X.LengthSquared()-1)>tolerance||Math.Abs(Y.LengthSquared()-1)>tolerance||
           Math.Abs(Z.LengthSquared()-1)>tolerance||Math.Abs(Vector3D.Dot(X,Y))>tolerance||
           Math.Abs(Vector3D.Dot(X,Z))>tolerance||Math.Abs(Vector3D.Dot(Y,Z))>tolerance)
            throw new ArgumentException("Brush basis must be finite and orthonormal.");
    }
}

/// <summary>In-memory laboratory edit ledger. Immutable snapshots permit deterministic CPU jobs.</summary>
public sealed class TerrainEdits
{
    private readonly string _frameId;
    private readonly List<Excavation> _edits = [];
    private readonly HashSet<Guid> _ids = [];
    public long Revision { get; private set; }
    public int Count=>_edits.Count;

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

    public TerrainEditSnapshot Propose(IReadOnlyList<Excavation> edits)
    {
        var ids=new HashSet<Guid>(_ids);var operations=new List<Excavation>(_edits);
        foreach(var edit in edits)
        {
            ArgumentNullException.ThrowIfNull(edit);edit.Validate();
            if(edit.Centre.FrameId!=_frameId||!ids.Add(edit.Id))
                throw new ArgumentException("Duplicate or foreign-frame edit.");
            operations.Add(edit);
        }
        return new(checked(Revision+edits.Count),Array.AsReadOnly(operations.ToArray()));
    }

    public void Publish(TerrainEditSnapshot candidate,long expectedRevision)
    {
        if(Revision!=expectedRevision||candidate.Revision<Revision)
            throw new InvalidOperationException("Stale terrain edit transaction.");
        var ids=new HashSet<Guid>();
        foreach(var edit in candidate.Operations)
        {
            edit.Validate();
            if(edit.Centre.FrameId!=_frameId||!ids.Add(edit.Id))throw new ArgumentException("Invalid edit snapshot.");
        }
        _edits.Clear();_edits.AddRange(candidate.Operations);_ids.Clear();_ids.UnionWith(ids);
        Revision=candidate.Revision;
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
