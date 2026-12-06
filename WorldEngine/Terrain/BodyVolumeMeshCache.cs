using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Budgeted derived meshes. A chunk is reusable only if its ordered halo operation
/// records are identical. The original sampler is immutable for this session.</summary>
public sealed class BodyVolumeMeshCache(long budgetBytes=64*1024*1024)
{
    private sealed record Entry(BodyVolumeChunk Key,IReadOnlyList<Excavation> Operations,DensityMesh Mesh,long Bytes);
    private readonly Dictionary<BodyVolumeChunk,LinkedListNode<Entry>> _entries=new();
    private readonly LinkedList<Entry> _lru=new();
    // Immutable original density sampled on a canonical 4 m lattice. Excavation
    // itself is still evaluated at every 1 m polygonisation sample.
    private const int BaseSpacing=4,BaseSampleLimit=65536;
    private readonly Dictionary<MetricPosition,double> _baseSamples=new();
    private readonly Queue<MetricPosition> _baseOrder=new();
    public int BaseSampleCount=>_baseSamples.Count;
    public long Bytes {get;private set;}
    public int Count=>_entries.Count;
    public int Hits {get;private set;}
    public int Misses {get;private set;}
    public void BeginBuild(){Hits=Misses=0;}
    public void Clear(){_entries.Clear();_lru.Clear();_baseSamples.Clear();_baseOrder.Clear();Bytes=0;BeginBuild();}
    public double SampleBase(MetricPosition point,Func<MetricPosition,double> field)
    {
        var origin=BodyVolumeChunk.At(point).Origin;
        var offset=point.RelativeTo(origin);
        var x=Math.Floor(offset.X/BaseSpacing)*BaseSpacing;
        var y=Math.Floor(offset.Y/BaseSpacing)*BaseSpacing;
        var z=Math.Floor(offset.Z/BaseSpacing)*BaseSpacing;
        var start=origin.Translate(new(x,y,z));
        double tx=(offset.X-x)/BaseSpacing,ty=(offset.Y-y)/BaseSpacing,tz=(offset.Z-z)/BaseSpacing;
        double result=0;
        for(int k=0;k<2;k++)for(int j=0;j<2;j++)for(int i=0;i<2;i++)
        {
            double weight=(i==0?1-tx:tx)*(j==0?1-ty:ty)*(k==0?1-tz:tz);
            if(weight==0)continue;
            var sample=start.Translate(new(i*BaseSpacing,j*BaseSpacing,k*BaseSpacing));
            if(!_baseSamples.TryGetValue(sample,out var value))
            {
                value=field(sample);
                if(!double.IsFinite(value))throw new InvalidOperationException("Non-finite original density.");
                if(_baseSamples.Count>=BaseSampleLimit)_baseSamples.Remove(_baseOrder.Dequeue());
                _baseSamples.Add(sample,value);_baseOrder.Enqueue(sample);
            }
            result+=value*weight;
        }
        return result;
    }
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
