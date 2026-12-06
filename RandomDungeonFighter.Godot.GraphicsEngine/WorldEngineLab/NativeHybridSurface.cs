using Godot;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public sealed record NativeHybridBuild(IReadOnlyList<SurfaceChunkMeshFactory.TerrainGeometry> Outside,
    DensityMesh Seam);

/// <summary>CPU-only native height mesh clipping in the patch tangent frame.
/// Preserves the imported shader vertex attributes. The patch and original height
/// triangles own disjoint horizontal footprints; a zipper strip joins their edges.</summary>
public static class NativeHybridSurface
{
    private readonly record struct Plane(bool X,float Coordinate,float Sign)
    {
        public float Distance(Vector3 p)=>((X?p.X:p.Z)-Coordinate)*Sign;
        public Vector3 Snap(Vector3 p)=>X?new(Coordinate,p.Y,p.Z):new(p.X,p.Y,Coordinate);
    }

    public static NativeHybridBuild Build(LabSurfaceBuild surface,DensityGrid grid,HybridDensityPatch patch,
        string planetId,double radius,CancellationToken token)
    {
        var size=grid.Cells*grid.Spacing;
        float x0=(float)grid.Min.X,x1=(float)(grid.Min.X+size),z0=(float)grid.Min.Z,z1=(float)(grid.Min.Z+size);
        Plane[] planes=[new(true,x0,1),new(true,x1,-1),new(false,z0,1),new(false,z1,-1)];
        var originalEdges=new List<BoundaryEdge>();var volumeEdges=new List<BoundaryEdge>();
        var outside=new List<SurfaceChunkMeshFactory.TerrainGeometry>();
        foreach(var chunk in surface.Chunks)
        {
            token.ThrowIfCancellationRequested();
            var sourceFrame=new LocalPlanetFrame(planetId,radius,chunk.Centre);
            var transformed=chunk.Mesh.Vertices.Select(v=>Transform(v,sourceFrame,grid.Frame)).ToArray();
            if(transformed.Length==0||transformed.All(v=>v.Position.X<x0)||transformed.All(v=>v.Position.X>x1)||
               transformed.All(v=>v.Position.Z<z0)||transformed.All(v=>v.Position.Z>z1))
            {
                outside.Add(new(transformed,chunk.Mesh.Indices));continue;
            }
            var vertices=new List<TerrainSurfaceVertex>();var indices=new List<int>();
            for(int i=0;i<chunk.Mesh.Indices.Length;i+=3)
            {
                if(i%300==0)token.ThrowIfCancellationRequested();
                List<TerrainSurfaceVertex> inner=[transformed[chunk.Mesh.Indices[i]],
                    transformed[chunk.Mesh.Indices[i+1]],transformed[chunk.Mesh.Indices[i+2]]];
                foreach(var plane in planes)
                {
                    Triangulate(Clip(inner,plane,false),vertices,indices);
                    inner=Clip(inner,plane,true);
                    if(inner.Count<3)break;
                }
                if(inner.Count>=3)
                    for(int k=0;k<inner.Count;k++)AddEdge(inner[k].Position,inner[(k+1)%inner.Count].Position,originalEdges);
            }
            outside.Add(new(vertices.ToArray(),indices.ToArray()));
        }
        foreach(var mesh in new[]{patch.Volume,patch.HeightShell})
            for(int i=0;i<mesh.Indices.Length;i+=3)
                for(int k=0;k<3;k++)
                    AddEdge(WorldLabMesh.Render(mesh.Vertices[mesh.Indices[i+k]]),
                        WorldLabMesh.Render(mesh.Vertices[mesh.Indices[i+(k+1)%3]]),volumeEdges);
        return new(outside,SurfaceSeam.Build(x0,x1,z0,z1,originalEdges,volumeEdges,patch.Volume.Revision));

        void AddEdge(Vector3 a,Vector3 b,List<BoundaryEdge> target)
        {
            if((a-b).LengthSquared()<1e-12f)return;
            if(!planes.Any(p=>Math.Abs(p.Distance(a))<=SurfaceSeam.Tolerance&&
                Math.Abs(p.Distance(b))<=SurfaceSeam.Tolerance))return;
            target.Add(new(new(a.X,a.Y,a.Z),new(b.X,b.Y,b.Z)));
        }
    }

    private static TerrainSurfaceVertex Transform(TerrainSurfaceVertex v,LocalPlanetFrame source,LocalPlanetFrame target)
    {
        v.Position=WorldLabMesh.Render(target.ToLocal(source.ToWorld(new(v.Position.X,v.Position.Y,v.Position.Z))));
        var n=source.East*v.Normal.X+source.Up*v.Normal.Y+source.North*v.Normal.Z;
        v.Normal=new Vector3((float)Vector3D.Dot(n,target.East),(float)Vector3D.Dot(n,target.Up),
            (float)Vector3D.Dot(n,target.North)).Normalized();
        return v;
    }

    private static List<TerrainSurfaceVertex> Clip(List<TerrainSurfaceVertex> polygon,Plane plane,bool inside)
    {
        var result=new List<TerrainSurfaceVertex>();
        if(polygon.Count<3)return result;
        var previous=polygon[^1];var pd=plane.Distance(previous.Position);
        bool Keep(float d)=>inside?d>=0:d<0;
        foreach(var next in polygon)
        {
            var nd=plane.Distance(next.Position);
            if(Keep(pd)!=Keep(nd))
            {
                var v=Lerp(previous,next,pd/(pd-nd));
                v.Position=plane.Snap(v.Position);
                result.Add(v);
            }
            if(Keep(nd))result.Add(next);
            previous=next;pd=nd;
        }
        return result;
    }

    private static void Triangulate(List<TerrainSurfaceVertex> polygon,List<TerrainSurfaceVertex> vertices,List<int> indices)
    {
        if(polygon.Count<3)return;
        int start=vertices.Count;vertices.AddRange(polygon);
        for(int i=1;i+1<polygon.Count;i++)
        {
            if((polygon[i].Position-polygon[0].Position).Cross(polygon[i+1].Position-polygon[0].Position)
                .LengthSquared()<1e-12f)continue;
            indices.AddRange([start,start+i,start+i+1]);
        }
    }

    internal static TerrainSurfaceVertex Lerp(TerrainSurfaceVertex a,TerrainSurfaceVertex b,float t)=>new()
    {
        Position=a.Position.Lerp(b.Position,t),Normal=a.Normal.Lerp(b.Normal,t).Normalized(),
        TextureCoordinate=a.TextureCoordinate.Lerp(b.TextureCoordinate,t),
        BiomeBarrenRockForest=a.BiomeBarrenRockForest.Lerp(b.BiomeBarrenRockForest,t),
        MaskSlopeSnow=a.MaskSlopeSnow.Lerp(b.MaskSlopeSnow,t),
        BiomeWetlandDesert=a.BiomeWetlandDesert.Lerp(b.BiomeWetlandDesert,t),
        BiomeIceFieldCryogenic=a.BiomeIceFieldCryogenic.Lerp(b.BiomeIceFieldCryogenic,t),
        BiomeVolcanicLava=a.BiomeVolcanicLava.Lerp(b.BiomeVolcanicLava,t),
        BiomeAshToxic=a.BiomeAshToxic.Lerp(b.BiomeAshToxic,t),
        BiomeSnowTundra=a.BiomeSnowTundra.Lerp(b.BiomeSnowTundra,t),
        BiomeGrasslandRockyOutcrop=a.BiomeGrasslandRockyOutcrop.Lerp(b.BiomeGrasslandRockyOutcrop,t),
        MaskBeach=a.MaskBeach.Lerp(b.MaskBeach,t)
    };
}
