using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Bounded per-session chunk mesh reuse. An exact comparison of all density samples,
/// including the one-sample normal halo, and the surface partition mask prevents stale reuse.</summary>
public sealed class DensityChunkMeshCache(long budgetBytes=32*1024*1024)
{
    private readonly record struct Key(MetricPosition Anchor,Vector3D East,Vector3D Up,Vector3D North,
        Vector3D Min,double Spacing,int NX,int NY,int NZ,int HX,int HY,int HZ,int EX,int EY,int EZ);
    private sealed record Entry(Key Key,double[] Values,bool[] Shell,DensityMesh Volume,DensityMesh Height,long Bytes);
    private readonly Dictionary<Key,LinkedListNode<Entry>> _entries=new();
    private readonly LinkedList<Entry> _lru=new();
    public long Bytes {get;private set;}
    public int Count=>_entries.Count;
    public int Hits {get;private set;}
    public int Misses {get;private set;}
    public void BeginBuild(){Hits=0;Misses=0;}
    public void Clear(){_entries.Clear();_lru.Clear();Bytes=0;BeginBuild();}

    internal (DensityMesh Volume,DensityMesh Height) GetOrBuild(DensityGrid grid,double[] values,bool[,] shell,
        (int X,int Y,int Z,int EndX,int EndY,int EndZ) bounds,long revision,
        Func<(DensityMesh Volume,DensityMesh Height)> build)
    {
        var b=bounds;
        int x0=Math.Max(0,b.X-1),y0=Math.Max(0,b.Y-1),z0=Math.Max(0,b.Z-1);
        int x1=Math.Min(grid.Cells,b.EndX+1),y1=Math.Min(grid.Cells,b.EndY+1),z1=Math.Min(grid.Cells,b.EndZ+1);
        var key=new Key(grid.Frame.Anchor,grid.Frame.East,grid.Frame.Up,grid.Frame.North,grid.Position(b.X,b.Y,b.Z),
            grid.Spacing,b.EndX-b.X,b.EndY-b.Y,b.EndZ-b.Z,b.X-x0,b.Y-y0,b.Z-z0,x1-b.EndX,y1-b.EndY,z1-b.EndZ);
        var signature=new double[(x1-x0+1)*(y1-y0+1)*(z1-z0+1)];
        int i=0;
        for(int z=z0;z<=z1;z++)for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)signature[i++]=values[grid.Index(x,y,z)];
        var partition=new bool[(b.EndX-b.X)*(b.EndZ-b.Z)];i=0;
        for(int z=b.Z;z<b.EndZ;z++)for(int x=b.X;x<b.EndX;x++)partition[i++]=shell[x,z];
        if(_entries.TryGetValue(key,out var existing))
        {
            var entry=existing.Value;
            if(signature.AsSpan().SequenceEqual(entry.Values)&&partition.AsSpan().SequenceEqual(entry.Shell))
            {
                Hits++;_lru.Remove(existing);_lru.AddFirst(existing);
                return (entry.Volume with {Revision=revision},entry.Height with {Revision=revision});
            }
            Remove(existing);
        }
        Misses++;
        var meshes=build();
        long bytes=signature.LongLength*sizeof(double)+partition.LongLength+
            Size(meshes.Volume)+Size(meshes.Height);
        if(bytes<=budgetBytes&&budgetBytes>0)
        {
            while(Bytes+bytes>budgetBytes&&_lru.Last is { } last)Remove(last);
            var node=_lru.AddFirst(new Entry(key,signature,partition,meshes.Volume,meshes.Height,bytes));
            _entries.Add(key,node);Bytes+=bytes;
        }
        return meshes;
    }
    private void Remove(LinkedListNode<Entry> node){Bytes-=node.Value.Bytes;_entries.Remove(node.Value.Key);_lru.Remove(node);}
    private static long Size(DensityMesh mesh)=>(mesh.Vertices.LongLength+mesh.Normals.LongLength)*24+mesh.Indices.LongLength*4;
}
