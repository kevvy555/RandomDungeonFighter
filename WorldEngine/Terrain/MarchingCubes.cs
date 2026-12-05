using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

public sealed record DensityMesh(Vector3D[] Vertices,Vector3D[] Normals,int[] Indices,long Revision);

/// <summary>
/// Cube-edge isosurface polygoniser. Face ambiguity is resolved from face-centre sign,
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
        var vertices=new List<Vector3D>();
        var normals=new List<Vector3D>();
        var indices=new List<int>();
        var d=new double[8];
        var positions=new Vector3D[8];
        for(int z=0;z<grid.Cells;z++)
        for(int y=0;y<grid.Cells;y++)
        {
            cancellation.ThrowIfCancellationRequested();
            for(int x=0;x<grid.Cells;x++)
            {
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
                }
                Polygonise(d,positions,vertices,normals,indices);
            }
        }
        return new(vertices.ToArray(),normals.ToArray(),indices.ToArray(),edits.Revision);
    }

    private static void Polygonise(double[] d,Vector3D[] p,List<Vector3D> vertices,List<Vector3D> normals,List<int> indices)
    {
        var crossings=new Vector3D[12];
        var links=new List<int>?[12];
        for(int e=0;e<12;e++)
        {
            var (a,b)=Edges[e];
            if((d[a]<0)==(d[b]<0)) continue;
            var t=d[a]/(d[a]-d[b]);
            crossings[e]=p[a]+(p[b]-p[a])*Math.Clamp(t,0,1);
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
            int current=e,previous=-1;
            do
            {
                if(visited[current]||links[current]?.Count!=2) break;
                visited[current]=true;
                loop.Add(crossings[current]);
                var next=links[current]![0]==previous?links[current]![1]:links[current]![0];
                previous=current;current=next;
            } while(current!=e);
            if(current!=e||loop.Count<3) continue;
            var centre=loop.Aggregate(default(Vector3D),(a,b)=>a+b)/loop.Count;
            for(int i=0;i<loop.Count;i++)
                AddTriangle(centre,loop[i],loop[(i+1)%loop.Count],gradient,vertices,normals,indices);
        }
    }

    private static void LinkFace(int f,double[] d,List<int>?[] links)
    {
        var edge=FaceEdges[f];var corner=FaceCorners[f];
        var active=edge.Where(x=>links[x] is not null).ToArray();
        if(active.Length==2) Link(active[0],active[1],links);
        else if(active.Length==4)
        {
            bool centreSolid=corner.Sum(i=>d[i])<0;
            for(int i=0;i<4;i++)
                if((d[corner[i]]<0)!=centreSolid)
                    Link(edge[(i+3)%4],edge[i],links);
        }
    }

    private static void Link(int a,int b,List<int>?[] links)
    {
        links[a]!.Add(b);links[b]!.Add(a);
    }

    private static void AddTriangle(Vector3D a,Vector3D b,Vector3D c,Vector3D gradient,
        List<Vector3D> vertices,List<Vector3D> normals,List<int> indices)
    {
        var cross=Vector3D.Cross(b-a,c-a);
        if(cross.LengthSquared()<1e-20) return;
        if(Vector3D.Dot(cross,gradient)<0) { (b,c)=(c,b);cross=cross*-1; }
        var normal=cross.Normalize();
        int first=vertices.Count;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);
        normals.Add(normal);normals.Add(normal);normals.Add(normal);
        // Canonical CCW outward winding; Godot upload reverses it.
        indices.Add(first);indices.Add(first+1);indices.Add(first+2);
    }
}
