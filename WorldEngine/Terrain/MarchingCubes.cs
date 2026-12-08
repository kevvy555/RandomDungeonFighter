using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

public sealed record DensityMesh(Vector3D[] Vertices,Vector3D[] Normals,int[] Indices,long Revision);
public sealed record HybridDensityPatch(DensityMesh Volume,DensityMesh HeightShell,int PromotedColumns,
    IReadOnlyList<DensityMesh>? VolumeChunks=null,IReadOnlyList<DensityMesh>? ShellChunks=null);

/// <summary>
/// Cube-edge isosurface polygoniser. Face ambiguity is resolved from the bilinear saddle sign,
/// shared by adjacent cubes. Closed edge loops are triangulated with a centre fan.
/// This is the initial Marching Cubes variant; interior ambiguity and mixed LOD are later work.
/// </summary>
public static class MarchingCubes
{
    private static readonly (int X,int Y,int Z)[] Corners=
        [(0,0,0),(1,0,0),(1,1,0),(0,1,0),(0,0,1),(1,0,1),(1,1,1),(0,1,1)];
    private static readonly (int A,int B)[] Edges=
        [(0,1),(1,2),(2,3),(3,0),(4,5),(5,6),(6,7),(7,4),(0,4),(1,5),(2,6),(3,7)];
    private static readonly int[][] FaceCorners=
        [[0,1,2,3],[4,5,6,7],[0,1,5,4],[3,2,6,7],[0,3,7,4],[1,2,6,5]];
    private static readonly int[][] FaceEdges=
        [[0,1,2,3],[4,5,6,7],[0,9,4,8],[2,10,6,11],[3,11,7,8],[1,10,5,9]];

    public static DensityMesh Build(DensityGrid grid,TerrainEditSnapshot edits,CancellationToken cancellation=default)
    {
        var values=grid.Evaluate(edits,cancellation);
        return BuildPartition(grid,values,edits.Revision,null,cancellation);
    }

    /// <summary>Equal-resolution laboratory transition. Outer columns with a single-valued
    /// surface use a separate height-representable shell; other columns stay volumetric.
    /// Both partitions share the exact lattice and face contour decisions. This is not
    /// the production height renderer or a mixed-LOD transition.</summary>
    public static HybridDensityPatch BuildHybrid(DensityGrid grid,TerrainEditSnapshot edits,
        int collarCells=2,CancellationToken cancellation=default,DensityChunkMeshCache? cache=null)
    {
        if(collarCells<1||collarCells*2>=grid.Cells)throw new ArgumentOutOfRangeException(nameof(collarCells));
        var values=grid.Evaluate(edits,cancellation);
        var shell=new bool[grid.Cells,grid.Cells];
        int promoted=0;
        for(int z=0;z<grid.Cells;z++)
        for(int x=0;x<grid.Cells;x++)
        {
            cancellation.ThrowIfCancellationRequested();
            if(x>=collarCells&&z>=collarCells&&x<grid.Cells-collarCells&&z<grid.Cells-collarCells)continue;
            shell[x,z]=IsSingleSurface(grid,values,x,z)&&IsSingleSurface(grid,values,x+1,z)&&
                IsSingleSurface(grid,values,x,z+1)&&IsSingleSurface(grid,values,x+1,z+1);
            if(!shell[x,z])promoted++;
        }
        cache?.BeginBuild();
        var volumeChunks=new List<DensityMesh>();var shellChunks=new List<DensityMesh>();
        for(int z=0;z<grid.Cells;z+=ExcavationExtent.TileCells)
        for(int y=0;y<grid.Cells;y+=ExcavationExtent.TileCells)
        for(int x=0;x<grid.Cells;x+=ExcavationExtent.TileCells)
        {
            cancellation.ThrowIfCancellationRequested();
            var bounds=(x,y,z,Math.Min(x+ExcavationExtent.TileCells,grid.Cells),
                Math.Min(y+ExcavationExtent.TileCells,grid.Cells),Math.Min(z+ExcavationExtent.TileCells,grid.Cells));
            (DensityMesh Volume,DensityMesh Height) BuildChunk()=>(
                BuildPartition(grid,values,edits.Revision,(cx,cz)=>!shell[cx,cz],cancellation,bounds),
                BuildPartition(grid,values,edits.Revision,(cx,cz)=>shell[cx,cz],cancellation,bounds));
            var (volume,height)=cache is null?BuildChunk():cache.GetOrBuild(grid,values,shell,bounds,edits.Revision,BuildChunk);
            if(volume.Indices.Length>0)volumeChunks.Add(volume);
            if(height.Indices.Length>0)shellChunks.Add(height);
        }
        return new(Combine(volumeChunks,edits.Revision),Combine(shellChunks,edits.Revision),promoted,volumeChunks,shellChunks);
    }

    /// <summary>Polygonise one body-fixed chunk using a one-cell halo, in chunk-local
    /// Cartesian axes. The halo is used only for normal gradients, never extra geometry.</summary>
    public static DensityMesh BuildBodyChunk(BodyVolumeChunk chunk,BodyVolumeEditIndex edits,
        Func<WorldEngine.Spatial.MetricPosition,double> baseDensity,CancellationToken token=default,double spacing=1)
    {
        if(chunk.PlanetId!=edits.PlanetId)throw new ArgumentException("Wrong planetary frame.");
        var lattice=new BodyChunkLattice(spacing);
        int side=lattice.Cells+1;
        var values=new double[side*side*side];
        for(int z=0;z<side;z++)for(int y=0;y<side;y++)
        {
            token.ThrowIfCancellationRequested();
            for(int x=0;x<side;x++)
            {
                var point=chunk.Origin.Translate(lattice.Position(x,y,z));
                var value=edits.Apply(point,baseDensity(point));
                if(!double.IsFinite(value))throw new InvalidOperationException("Non-finite density.");
                values[lattice.Index(x,y,z)]=value;
            }
        }
        int end=lattice.Cells-1;
        return BuildPartition(lattice,values,edits.Revision,null,token,(1,1,1,end,end,end));
    }

    public static int BodyChunkCells(double spacing)
    {
        if(spacing is not (.5 or 1 or 2 or 4))throw new ArgumentOutOfRangeException(nameof(spacing));
        return (int)(BodyVolumeChunk.Metres/spacing);
    }

    private sealed class BodyChunkLattice(double spacing) : IDensityLattice
    {
        public int Cells {get;}=BodyChunkCells(spacing)+2;
        public double Spacing=>spacing;
        public int Index(int x,int y,int z)=>(z*(Cells+1)+y)*(Cells+1)+x;
        public Vector3D Position(int x,int y,int z)=>new((x-1)*spacing,(y-1)*spacing,(z-1)*spacing);
    }

    private static bool IsSingleSurface(DensityGrid grid,double[] values,int x,int z)
    {
        if(values[grid.Index(x,0,z)]>=0||values[grid.Index(x,grid.Cells,z)]<0)return false;
        bool air=false;
        for(int y=1;y<=grid.Cells;y++)
        {
            if(values[grid.Index(x,y,z)]>=0)air=true;
            else if(air)return false;
        }
        return air;
    }

    private static DensityMesh Combine(IReadOnlyList<DensityMesh> chunks,long revision)
    {
        var vertices=new List<Vector3D>();var normals=new List<Vector3D>();var indices=new List<int>();
        foreach(var chunk in chunks)
        {
            int offset=vertices.Count;
            vertices.AddRange(chunk.Vertices);normals.AddRange(chunk.Normals);
            indices.AddRange(chunk.Indices.Select(i=>i+offset));
        }
        return new(vertices.ToArray(),normals.ToArray(),indices.ToArray(),revision);
    }

    private static DensityMesh BuildPartition(IDensityLattice grid,double[] values,long revision,
        Func<int,int,bool>? include,CancellationToken cancellation,(int X,int Y,int Z,int EndX,int EndY,int EndZ)? bounds=null)
    {
        var vertices=new List<Vector3D>();
        var normals=new List<Vector3D>();
        var indices=new List<int>();
        var d=new double[8];
        var positions=new Vector3D[8];
        var gradients=new Vector3D[8];
        var range=bounds??(0,0,0,grid.Cells,grid.Cells,grid.Cells);
        for(int z=range.Z;z<range.EndZ;z++)
        for(int y=range.Y;y<range.EndY;y++)
        {
            cancellation.ThrowIfCancellationRequested();
            for(int x=range.X;x<range.EndX;x++)
            {
                if(include is not null&&!include(x,z))continue;
                int count=0;
                for(int i=0;i<8;i++)
                {
                    var c=Corners[i];
                    d[i]=values[grid.Index(x+c.X,y+c.Y,z+c.Z)];
                    if(d[i]<0) count++;
                }
                if(count==0||count==8) continue;
                for(int i=0;i<8;i++)
                {
                    var c=Corners[i];
                    positions[i]=grid.Position(x+c.X,y+c.Y,z+c.Z);
                    gradients[i]=Gradient(grid,values,x+c.X,y+c.Y,z+c.Z);
                }
                Polygonise(d,positions,gradients,vertices,normals,indices);
            }
        }
        return new(vertices.ToArray(),normals.ToArray(),indices.ToArray(),revision);
    }

    private static Vector3D Gradient(IDensityLattice grid,double[] values,int x,int y,int z)
    {
        int x0=Math.Max(0,x-1),x1=Math.Min(grid.Cells,x+1);
        int y0=Math.Max(0,y-1),y1=Math.Min(grid.Cells,y+1);
        int z0=Math.Max(0,z-1),z1=Math.Min(grid.Cells,z+1);
        return new((values[grid.Index(x1,y,z)]-values[grid.Index(x0,y,z)])/((x1-x0)*grid.Spacing),
            (values[grid.Index(x,y1,z)]-values[grid.Index(x,y0,z)])/((y1-y0)*grid.Spacing),
            (values[grid.Index(x,y,z1)]-values[grid.Index(x,y,z0)])/((z1-z0)*grid.Spacing));
    }

    private static void Polygonise(double[] d,Vector3D[] p,Vector3D[] gradients,List<Vector3D> vertices,List<Vector3D> normals,List<int> indices)
    {
        var crossings=new Vector3D[12];
        var crossingNormals=new Vector3D[12];
        var links=new List<int>?[12];
        for(int e=0;e<12;e++)
        {
            var (a,b)=Edges[e];
            if((d[a]<0)==(d[b]<0)) continue;
            var t=d[a]/(d[a]-d[b]);
            t=Math.Clamp(t,0,1);
            crossings[e]=p[a]+(p[b]-p[a])*t;
            crossingNormals[e]=(gradients[a]+(gradients[b]-gradients[a])*t).Normalize();
            links[e]=new List<int>(2);
        }
        for(int f=0;f<6;f++) LinkFace(f,d,links);
        var visited=new bool[12];
        var gradient=new Vector3D(d[1]+d[2]+d[5]+d[6]-d[0]-d[3]-d[4]-d[7],
            d[2]+d[3]+d[6]+d[7]-d[0]-d[1]-d[4]-d[5],
            d[4]+d[5]+d[6]+d[7]-d[0]-d[1]-d[2]-d[3]);
        for(int e=0;e<12;e++)
        {
            if(visited[e]||links[e]?.Count!=2) continue;
            var loop=new List<Vector3D>(12);
            var loopNormals=new List<Vector3D>(12);
            int current=e,previous=-1;
            do
            {
                if(visited[current]||links[current]?.Count!=2) break;
                visited[current]=true;
                loop.Add(crossings[current]);
                loopNormals.Add(crossingNormals[current]);
                var next=links[current]![0]==previous?links[current]![1]:links[current]![0];
                previous=current;current=next;
            } while(current!=e);
            if(current!=e||loop.Count<3) continue;
            var centre=loop.Aggregate(default(Vector3D),(a,b)=>a+b)/loop.Count;
            var centreNormal=loopNormals.Aggregate(default(Vector3D),(a,b)=>a+b).Normalize();
            for(int i=0;i<loop.Count;i++)
            {
                int next=(i+1)%loop.Count;
                AddTriangle(centre,loop[i],loop[next],centreNormal,loopNormals[i],loopNormals[next],
                    gradient,vertices,normals,indices);
            }
        }
    }

    private static void LinkFace(int f,double[] d,List<int>?[] links)
    {
        var edge=FaceEdges[f];var corner=FaceCorners[f];
        var active=edge.Where(x=>links[x] is not null).ToArray();
        if(active.Length==2) Link(active[0],active[1],links);
        else if(active.Length==4)
        {
            double scale=corner.Max(i=>Math.Abs(d[i]));
            double a=d[corner[0]]/scale,b=d[corner[1]]/scale,c=d[corner[2]]/scale,e=d[corner[3]]/scale;
            double saddle=(a*c-b*e)/(a-b+c-e);
            bool centreSolid=saddle<0;
            for(int i=0;i<4;i++)
                if((d[corner[i]]<0)!=centreSolid)
                    Link(edge[(i+3)%4],edge[i],links);
        }
    }

    private static void Link(int a,int b,List<int>?[] links)
    {
        links[a]!.Add(b);links[b]!.Add(a);
    }

    private static void AddTriangle(Vector3D a,Vector3D b,Vector3D c,Vector3D na,Vector3D nb,Vector3D nc,
        Vector3D gradient,List<Vector3D> vertices,List<Vector3D> normals,List<int> indices)
    {
        var cross=Vector3D.Cross(b-a,c-a);
        if(cross.LengthSquared()<1e-20) return;
        var outward=na+nb+nc;
        if(outward.LengthSquared()<1e-16)outward=gradient;
        if(Vector3D.Dot(cross,outward)<0) { (b,c)=(c,b);(nb,nc)=(nc,nb);cross=cross*-1; }
        var normal=cross.Normalize();
        int first=vertices.Count;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);
        normals.Add(na.LengthSquared()>1e-16?na:normal);
        normals.Add(nb.LengthSquared()>1e-16?nb:normal);
        normals.Add(nc.LengthSquared()>1e-16?nc:normal);
        // Canonical CCW outward winding; Godot upload reverses it.
        indices.Add(first);indices.Add(first+1);indices.Add(first+2);
    }
}
