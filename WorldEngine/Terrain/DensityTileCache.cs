using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Session-owned base-density tiles. A single serial lab worker owns this cache.
/// Edits never alter base tiles; the committed snapshot is evaluated after assembly.
/// Keys contain the canonical anchor and basis, not a float render origin or 1024m segment size.</summary>
public sealed class DensityTileCache
{
    private readonly record struct Key(MetricPosition Anchor,Vector3D East,Vector3D Up,Vector3D North,
        Vector3D Minimum,double Spacing,int NX,int NY,int NZ,(int X,int Y,int Z)? CellOrigin);
    private sealed record Entry(Key Key,double[] Samples);
    private readonly Dictionary<Key,LinkedListNode<Entry>> _entries=new();
    private readonly LinkedList<Entry> _lru=new();
    private readonly long _budget;
    private readonly int _tileCells;
    public long Bytes {get;private set;}
    public int Count=>_entries.Count;

    public DensityTileCache(long budgetBytes=16*1024*1024,int tileCells=16)
    {
        if(budgetBytes<0)throw new ArgumentOutOfRangeException(nameof(budgetBytes));
        if(tileCells<1||tileCells>64)throw new ArgumentOutOfRangeException(nameof(tileCells));
        _budget=budgetBytes;_tileCells=tileCells;
    }

    public void Clear(){_entries.Clear();_lru.Clear();Bytes=0;}

    public DensityGrid Sample(LocalPlanetFrame frame,Vector3D minimum,int cells,double spacing,
        Func<MetricPosition,double> field,CancellationToken token=default,Action<int,int>? progress=null,ExcavationExtent? lattice=null)
    {
        ArgumentNullException.ThrowIfNull(frame);ArgumentNullException.ThrowIfNull(field);
        if(cells<1||cells>ExcavationExtent.MaximumCells)throw new ArgumentOutOfRangeException(nameof(cells));
        if(!double.IsFinite(spacing)||spacing<=0)throw new ArgumentOutOfRangeException(nameof(spacing));
        if(lattice is { } region&&(region.Cells!=cells||region.Spacing!=spacing||region.Min!=minimum))
            throw new ArgumentException("Lattice does not match requested grid.");
        int edge=cells+1;
        var samples=new double[checked(edge*edge*edge)];
        int side=(cells+_tileCells-1)/_tileCells,completed=0,total=side*side*side;
        progress?.Invoke(0,total);
        for(int z=0;z<cells;z+=_tileCells)
        for(int y=0;y<cells;y+=_tileCells)
        for(int x=0;x<cells;x+=_tileCells)
        {
            token.ThrowIfCancellationRequested();
            int nx=Math.Min(_tileCells,cells-x),ny=Math.Min(_tileCells,cells-y),nz=Math.Min(_tileCells,cells-z);
            (int X,int Y,int Z)? origin=lattice is { } aligned?(aligned.X+x,aligned.Y+y,aligned.Z+z):null;
            var tileMin=origin is { } o?new Vector3D(o.X*spacing,o.Y*spacing,o.Z*spacing):minimum+new Vector3D(x*spacing,y*spacing,z*spacing);
            var key=new Key(frame.Anchor,frame.East,frame.Up,frame.North,tileMin,spacing,nx,ny,nz,origin);
            var tile=GetOrSample(key,frame,field,token);
            int i=0;
            for(int tz=0;tz<=nz;tz++)
            for(int ty=0;ty<=ny;ty++)
            for(int tx=0;tx<=nx;tx++)
                samples[((z+tz)*edge+y+ty)*edge+x+tx]=tile[i++];
            progress?.Invoke(++completed,total);
        }
        return DensityGrid.FromSamples(frame,minimum,cells,spacing,samples,lattice);
    }

    private double[] GetOrSample(Key key,LocalPlanetFrame frame,Func<MetricPosition,double> field,CancellationToken token)
    {
        if(_entries.TryGetValue(key,out var existing))
        {
            _lru.Remove(existing);_lru.AddFirst(existing);return existing.Value.Samples;
        }
        var tile=new double[checked((key.NX+1)*(key.NY+1)*(key.NZ+1))];int i=0;
        for(int z=0;z<=key.NZ;z++)
        for(int y=0;y<=key.NY;y++)
        {
            token.ThrowIfCancellationRequested();
            for(int x=0;x<=key.NX;x++)
            {
                // All tiles use the same integer lattice origin, including overlapping boundary planes.
                var p=key.CellOrigin is { } o?new Vector3D((o.X+x)*key.Spacing,(o.Y+y)*key.Spacing,(o.Z+z)*key.Spacing):
                    key.Minimum+new Vector3D(x*key.Spacing,y*key.Spacing,z*key.Spacing);
                var value=field(frame.ToWorld(p));
                if(!double.IsFinite(value))throw new InvalidOperationException("Non-finite density sample.");
                tile[i++]=value;
            }
        }
        long bytes=(long)tile.Length*sizeof(double);
        if(bytes>_budget)return tile;
        while(Bytes+bytes>_budget&&_lru.Last is { } last)
        {
            _entries.Remove(last.Value.Key);_lru.RemoveLast();
            Bytes-=(long)last.Value.Samples.Length*sizeof(double);
        }
        var node=_lru.AddFirst(new Entry(key,tile));_entries.Add(key,node);Bytes+=bytes;
        return tile;
    }
}
