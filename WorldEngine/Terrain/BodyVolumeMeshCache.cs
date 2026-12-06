using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Budgeted derived meshes. A chunk is reusable only if its ordered halo operation
/// records are identical. The original sampler is immutable for this session.</summary>
public sealed class BodyVolumeMeshCache(long budgetBytes=64*1024*1024)
{
    private sealed record Entry(BodyVolumeChunk Key,IReadOnlyList<Excavation> Operations,DensityMesh Mesh,long Bytes);
    private readonly Dictionary<BodyVolumeChunk,LinkedListNode<Entry>> _entries=new();
    private readonly LinkedList<Entry> _lru=new();
    public long Bytes {get;private set;}
    public int Count=>_entries.Count;
    public int Hits {get;private set;}
    public int Misses {get;private set;}
    public void BeginBuild(){Hits=Misses=0;}
    public void Clear(){_entries.Clear();_lru.Clear();Bytes=0;BeginBuild();}
    public DensityMesh Get(BodyVolumeChunk key,BodyVolumeEditIndex index,Func<MetricPosition,double> field,CancellationToken token)
    {
        var signature=index.HaloOperations(key);
        if(_entries.TryGetValue(key,out var node))
        {
            if(node.Value.Operations.SequenceEqual(signature))
            {
                Hits++;_lru.Remove(node);_lru.AddFirst(node);
                return node.Value.Mesh with {Revision=index.Revision};
            }
            Remove(node);
        }
        Misses++;
        var mesh=MarchingCubes.BuildBodyChunk(key,index,field,token);
        long bytes=(mesh.Vertices.LongLength+mesh.Normals.LongLength)*24+mesh.Indices.LongLength*4+signature.Count*160L;
        if(bytes<=budgetBytes&&budgetBytes>0)
        {
            while(Bytes+bytes>budgetBytes&&_lru.Last is { } last)Remove(last);
            _entries.Add(key,_lru.AddFirst(new Entry(key,signature,mesh,bytes)));Bytes+=bytes;
        }
        return mesh;
    }
    private void Remove(LinkedListNode<Entry> node)
    {
        _entries.Remove(node.Value.Key);_lru.Remove(node);Bytes-=node.Value.Bytes;
    }
}
