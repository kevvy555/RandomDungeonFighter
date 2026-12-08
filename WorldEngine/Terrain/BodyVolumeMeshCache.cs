using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

public sealed record BaseDensityWarmup(int Samples,double Milliseconds,int ComparedSamples,double MaxObservedErrorMetres);

/// <summary>Budgeted derived meshes. A chunk is reusable only if its ordered halo operation
/// records are identical. The original sampler is immutable for this session.</summary>
public sealed class BodyVolumeMeshCache(long budgetBytes=64*1024*1024)
{
    private sealed record Entry(BodyVolumeChunk Key,double Spacing,IReadOnlyList<Excavation> Operations,DensityMesh Mesh,long Bytes);
    private object? _baseSource;
    public void SetBaseSource(object source)
    {
        if(ReferenceEquals(_baseSource,source))return;
        Clear();_baseSource=source;
    }
    private readonly Dictionary<BodyVolumeChunk,LinkedListNode<Entry>> _entries=new();
    private readonly LinkedList<Entry> _lru=new();
    // Immutable original density sampled on a canonical 4 m lattice. Excavation
    // itself is evaluated at every selected polygonisation sample.
    private const int BaseSpacing=4,BaseSampleLimit=65536;
    private readonly Dictionary<MetricPosition,double> _baseSamples=new();
    private readonly Queue<MetricPosition> _baseOrder=new();
    public int BaseSampleCount=>_baseSamples.Count;
    public long Bytes {get;private set;}
    public int Count=>_entries.Count;
    public int Hits {get;private set;}
    public int Misses {get;private set;}
    public void BeginBuild(){Hits=Misses=0;}
    public void Clear(){_baseSource=null;_entries.Clear();_lru.Clear();_baseSamples.Clear();_baseOrder.Clear();Bytes=0;BeginBuild();}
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
    /// <summary>Explicit bounded warmup for the existing 4 m source lattice.
    /// Runs on the same serialized build worker as normal volume sampling.
    /// The eight off-lattice comparisons measure error, not a mathematical bound.</summary>
    public BaseDensityWarmup WarmBase(MetricPosition centre,Func<MetricPosition,double> field,CancellationToken token)
    {
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var origin=BodyVolumeChunk.At(centre).Origin;
        var offset=centre.RelativeTo(origin);
        var anchor=origin.Translate(new(Math.Floor(offset.X/BaseSpacing)*BaseSpacing,
            Math.Floor(offset.Y/BaseSpacing)*BaseSpacing,Math.Floor(offset.Z/BaseSpacing)*BaseSpacing));
        int count=0;
        for(int z=-3;z<=3;z++)for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++)
        {
            token.ThrowIfCancellationRequested();
            _=SampleBase(anchor.Translate(new(x*BaseSpacing,y*BaseSpacing,z*BaseSpacing)),field);
            count++;
        }
        double error=0;int compared=0;
        foreach(int z in new[]{-2,2})foreach(int y in new[]{-2,2})foreach(int x in new[]{-2,2})
        {
            token.ThrowIfCancellationRequested();
            var p=anchor.Translate(new(x,y,z));
            var exact=field(p);
            if(!double.IsFinite(exact))throw new InvalidOperationException("Non-finite original density.");
            error=Math.Max(error,Math.Abs(exact-SampleBase(p,field)));compared++;
        }
        return new(count,watch.Elapsed.TotalMilliseconds,compared,error);
    }
    public DensityMesh Get(BodyVolumeChunk key,BodyVolumeEditIndex index,Func<MetricPosition,double> field,CancellationToken token,double spacing=1)
    {
        var signature=index.HaloOperations(key);
        if(_entries.TryGetValue(key,out var node))
        {
            if(node.Value.Spacing==spacing&&node.Value.Operations.SequenceEqual(signature))
            {
                Hits++;_lru.Remove(node);_lru.AddFirst(node);
                return node.Value.Mesh with {Revision=index.Revision};
            }
            Remove(node);
        }
        Misses++;
        var mesh=MarchingCubes.BuildBodyChunk(key,index,field,token,spacing);
        long bytes=(mesh.Vertices.LongLength+mesh.Normals.LongLength)*24+mesh.Indices.LongLength*4+signature.Count*160L;
        if(bytes<=budgetBytes&&budgetBytes>0)
        {
            while(Bytes+bytes>budgetBytes&&_lru.Last is { } last)Remove(last);
            _entries.Add(key,_lru.AddFirst(new Entry(key,spacing,signature,mesh,bytes)));Bytes+=bytes;
        }
        return mesh;
    }
    private void Remove(LinkedListNode<Entry> node)
    {
        _entries.Remove(node.Value.Key);_lru.Remove(node);Bytes-=node.Value.Bytes;
    }
}
