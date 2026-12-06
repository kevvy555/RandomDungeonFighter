using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Immutable derived acceleration structure for the authoritative ordered ledger.
/// Each lattice sample uses its canonical owning key, even when read as a neighbour halo.
/// Outside a brush's indexed support its sign cannot change; the same local CSG evaluation
/// is used by both sides of a chunk boundary. Not a second editable state.</summary>
public sealed class BodyVolumeEditIndex
{
    private readonly Dictionary<BodyVolumeChunk,Excavation[]> _chunks;
    public string PlanetId {get;}
    public long Revision {get;}
    public int IndexedChunks=>_chunks.Count;
    public BodyVolumeEditIndex(string planetId,TerrainEditSnapshot snapshot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planetId);
        PlanetId=planetId;Revision=snapshot.Revision;
        var builders=new Dictionary<BodyVolumeChunk,List<Excavation>>();
        var ids=new HashSet<Guid>();
        foreach(var edit in snapshot.Operations)
        {
            if(edit.Centre.FrameId!=planetId||!ids.Add(edit.Id))throw new ArgumentException("Foreign or duplicate operation.");
            foreach(var key in BodyVolumeChunk.Affected(edit))
            {
                if(!builders.TryGetValue(key,out var list))builders.Add(key,list=[]);
                list.Add(edit);
            }
        }
        _chunks=builders.ToDictionary(x=>x.Key,x=>x.Value.ToArray());
    }
    public IEnumerable<BodyVolumeChunk> Keys=>_chunks.Keys;
    public bool Contains(BodyVolumeChunk key)=>_chunks.ContainsKey(key);
    public double Apply(MetricPosition sample,double density)
    {
        if(sample.FrameId!=PlanetId)throw new ArgumentException("Wrong planetary frame.");
        if(!_chunks.TryGetValue(BodyVolumeChunk.At(sample),out var edits))return density;
        foreach(var edit in edits)
        {
            double d=edit.Distance(sample);
            // Limit magnitude influence beyond a two-metre collar. This is a
            // narrow-band density field, not a global exact Euclidean SDF.
            if(d>2)continue;
            density=edit.Kind==EditKind.Remove?Math.Max(density,-d):Math.Min(density,d);
        }
        return density;
    }
}
