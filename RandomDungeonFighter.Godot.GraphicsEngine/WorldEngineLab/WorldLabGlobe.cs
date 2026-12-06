using Godot;
using MineIT.Godot.GraphicsEngine.Rendering.PlanetGlobe;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Sampling;
using MineIT.WorldGeneration.Terrain.Hydrology;
using WorldEngine.Generation;
using WorldEngine.Diagnostics;
using System.Diagnostics;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public sealed record LabGlobeBuild(Vector3[] Vertices,Vector3[] Normals,Color[] Colours,int[] Indices,
    int Resolution,double Milliseconds);

/// <summary>Low-resolution sampled globe; no fictional planet textures or render-thread sampling.</summary>
public static class WorldLabGlobe
{
    public const float Radius=10;

    public static LabGlobeBuild Build(WorldLaboratorySession session,int resolution,CancellationToken token,LabLoadProgress? progress=null)
        =>Build(session.World.Planet.PlanetId,session.Surface,resolution,token,progress);

    public static LabGlobeBuild Build(string planetId,IPlanetSurfaceSampler sampler,int resolution,
        CancellationToken token,LabLoadProgress? progress=null)
    {
        ArgumentNullException.ThrowIfNull(sampler);
        if(resolution<4||resolution>64)throw new ArgumentOutOfRangeException(nameof(resolution));
        var watch=Stopwatch.StartNew();
        var count=6*resolution*resolution;
        var vertices=new List<Vector3>(count*4);
        var normals=new List<Vector3>(count*4);
        var colours=new List<Color>(count*4);
        var indices=new List<int>(count*6);
        var step=2d/resolution;
        int completed=0;
        progress?.Report("Sampling globe rows",0,6*resolution);
        foreach(var face in Enum.GetValues<CubeSphereFaceId>())
        {
            var samples=new SurfaceSample[resolution];
            for(int z=0;z<resolution;z++)
            {
                token.ThrowIfCancellationRequested();
                // Do not pre-warm a bounding rectangle spanning millions of metres.
                sampler.SampleGrid(new SurfaceGridSampleRequest(planetId,
                    face,-1+step*.5,-1+(z+.5)*step,step,step,resolution,1,false,false),samples,
                    new SurfaceGridSampleOptions(MaxParallelism:Math.Clamp(System.Environment.ProcessorCount/4,1,4),
                        CancellationToken:token,SkipFeatureRegionWarm:true,BakeSlope:false));
                for(int x=0;x<resolution;x++)
                {
                    var sample=samples[x];
                    var colour=sample.WaterDepthMeters>0?WaterColour(sample.LiquidKind):
                        PlanetGlobeBiomeColorPalette.ForBiome(sample.Biome);
                    var u=-1+x*step;var w=-1+z*step;
                    int first=vertices.Count;
                    Add(face,u,w,colour);Add(face,u+step,w,colour);
                    Add(face,u+step,w+step,colour);Add(face,u,w+step,colour);
                    var a=vertices[first];var b=vertices[first+1];var c=vertices[first+2];
                    if((b-a).Cross(c-a).Dot(a)>0)
                    {
                        indices.AddRange([first,first+2,first+1,first,first+3,first+2]);
                    }
                    else indices.AddRange([first,first+1,first+2,first,first+2,first+3]);
                }
                progress?.Report($"Globe {face}, row {z+1}/{resolution}",++completed,6*resolution);
            }
        }
        return new(vertices.ToArray(),normals.ToArray(),colours.ToArray(),indices.ToArray(),
            resolution,watch.Elapsed.TotalMilliseconds);

        void Add(CubeSphereFaceId face,double u,double v,Color colour)
        {
            var normal=WorldLabMesh.Render(CubeSphereProjection.ToUnitSphere(new(face,u,v,0)));
            vertices.Add(normal*Radius);normals.Add(normal);colours.Add(colour);
        }
    }

    public static Node3D Upload(LabGlobeBuild globe)
    {
        var arrays=new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=globe.Vertices;
        arrays[(int)Mesh.ArrayType.Normal]=globe.Normals;
        arrays[(int)Mesh.ArrayType.Color]=globe.Colours;
        arrays[(int)Mesh.ArrayType.Index]=globe.Indices;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return new MeshInstance3D {Mesh=mesh,MaterialOverride=new StandardMaterial3D
        {
            VertexColorUseAsAlbedo=true,Roughness=1
        }};
    }

    internal static Color WaterColour(SurfaceLiquidKind kind)=>kind switch
    {
        SurfaceLiquidKind.Methane=>new Color("#69a4b9"),
        SurfaceLiquidKind.Lava=>new Color("#dc552d"),
        SurfaceLiquidKind.Acid or SurfaceLiquidKind.ToxicChemical=>new Color("#a5ac4a"),
        _=>new Color("#3675a0")
    };
}
