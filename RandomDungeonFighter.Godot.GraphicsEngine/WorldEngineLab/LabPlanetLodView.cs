using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Terrain.Sampling;
using MineIT.Godot.GraphicsEngine.Rendering.PlanetGlobe;
using WorldEngine.Generation;
using WorldEngine.Streaming;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Far-shell visual only. Parent tiles remain until all four children exist.
/// Native surface meshes retain exclusive physics ownership. Skirts hide far visual T-junctions.</summary>
public partial class LabPlanetLodView : Node3D
{
    private sealed record TileBuild(Vector3[] Vertices,Color[] Colours,int[] Indices);
    private readonly ResidencyQueue<PlanetLodTile,TileBuild> _queue=new();
    private readonly Dictionary<PlanetLodTile,MeshInstance3D> _tiles=new();
    private WorldLaboratorySession? _session;
    private PlanetLodPlan? _plan;
    private MeshInstance3D? _fallback;
    private ShaderMaterial? _material;
    private double _refresh;
    private const int MaxLocalOwners=128;
    private LabSurfaceBuild? _maskedSurface;
    private int _maskedCount;
    public string Diagnostics=>$"Far globe tiles {_tiles.Count} | pending {_queue.PendingCount} | failed {_queue.Failed} | local owners {_maskedCount}";
    public void Tick(WorldLaboratorySession session,Vector3D observer,Basis axes,Vector3 camera,double delta,bool allowBuild,bool localView=false,LabSurfaceBuild? localSurface=null)
    {
        if(!ReferenceEquals(_session,session))
        {
            _queue.CancelAll();foreach(var tile in _tiles.Values)tile.QueueFree();_tiles.Clear();_plan=null;_session=session;_maskedSurface=null;_maskedCount=0;
            _material?.SetShaderParameter("local_count",0);
        }
        var radius=session.World.Planet.RadiusMeters;
        var distance=Math.Max(radius*.99,observer.Length());
        var scale=2500d/distance;
        Transform=new(axes.Scaled(Vector3.One*(float)(radius*scale)),camera+axes*WorldLabMesh.Render(observer*(-scale)));
        _material??=new ShaderMaterial {Shader=new Shader {Code="""
            shader_type spatial;
            render_mode unshaded,cull_back,fog_disabled;
            uniform bool local_view=false;
            uniform int local_count=0;
            // (minU, minV, side, cube face) for actual resident native tiles.
            uniform vec4 local_rects[128];
            varying vec3 body_dir;
            bool locally_owned(vec3 p) {
                vec3 a=abs(p);
                vec2 uv;
                float face;
                if(a.x>=a.y && a.x>=a.z) {
                    face=p.x>=0.0?0.0:1.0;
                    uv=vec2(p.x>=0.0?-p.z:p.z,p.y)/a.x;
                } else if(a.y>=a.x && a.y>=a.z) {
                    face=p.y>=0.0?2.0:3.0;
                    uv=vec2(p.x,p.y>=0.0?-p.z:p.z)/a.y;
                } else {
                    face=p.z>=0.0?4.0:5.0;
                    uv=vec2(p.z>=0.0?p.x:-p.x,p.y)/a.z;
                }
                for(int i=0;i<128;i++) {
                    if(i>=local_count) break;
                    vec4 r=local_rects[i];
                    if(face==r.w && all(greaterThanEqual(uv,r.xy)) &&
                        all(lessThanEqual(uv,r.xy+vec2(r.z)))) return true;
                }
                return false;
            }
            void vertex() {
                body_dir=normalize(VERTEX);
                POSITION=PROJECTION_MATRIX*MODELVIEW_MATRIX*vec4(VERTEX,1.0);
                POSITION.z=mix(CLIP_SPACE_FAR,1.0,0.00001)*POSITION.w;
            }
            void fragment() {
                if(local_view && locally_owned(body_dir)) discard;
                ALBEDO=COLOR.rgb;
            }
            """}};
        _material.SetShaderParameter("local_view",localView);
        UpdateLocalMask(localView?localSurface:null,radius);
        if(_fallback is null)
        {
            _fallback=new MeshInstance3D {Mesh=new SphereMesh {Radius=.999f,Height=1.998f},
                MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            AddChild(_fallback);
        }
        _refresh-=delta;
        if(_plan is null||_refresh<=0){_plan=PlanetLodPlan.Create(observer,radius);_refresh=.5;}
        var plan=_plan;
        if(allowBuild)_queue.Tick(plan.Priority,plan.Retained,_tiles.ContainsKey,(key,token)=>Build(session,key,token),
            (key,data)=>_tiles.Add(key,Upload(data)),(_,error)=>GD.PushWarning("Far tile: "+error.Message),1,1);
        else {_queue.CancelAll();_queue.Reap();}
        foreach(var pair in _tiles.ToArray())
            if(!plan.Retained.Contains(pair.Key)){pair.Value.QueueFree();_tiles.Remove(pair.Key);}
        foreach(var tile in _tiles.Values)tile.Visible=false;
        bool ready=PlanetLodTile.Roots.All(_tiles.ContainsKey);
        _fallback.Visible=!ready;
        if(ready)foreach(var root in PlanetLodTile.Roots)Show(root,plan);
    }
    private void UpdateLocalMask(LabSurfaceBuild? surface,double radius)
    {
        if(ReferenceEquals(surface,_maskedSurface))return;
        _maskedSurface=surface;
        var rectangles=new Vector4[MaxLocalOwners];
        var keys=surface?.Chunks.Select(c=>c.Data.Coordinate).Distinct().ToArray()??[];
        var addressing=new CubeSphereChunkAddressing(radius,1000);
        _maskedCount=Math.Min(keys.Length,MaxLocalOwners);
        for(int i=0;i<_maskedCount;i++)
        {
            var (minU,maxU,minV,_)=addressing.GetChunkUvBounds(keys[i]);
            rectangles[i]=new((float)minU,(float)minV,(float)(maxU-minU),(float)keys[i].FaceId);
        }
        if(keys.Length>MaxLocalOwners)GD.PushWarning("Far shell local footprint exceeds mask capacity.");
        _material!.SetShaderParameter("local_count",_maskedCount);
        _material.SetShaderParameter("local_rects",rectangles);
    }

    private void Show(PlanetLodTile tile,PlanetLodPlan plan)
    {
        var children=tile.Children().ToArray();
        if(!plan.Leaves.Contains(tile)&&children.All(_tiles.ContainsKey))
            foreach(var child in children)Show(child,plan);
        else _tiles[tile].Visible=true;
    }
    private MeshInstance3D Upload(TileBuild data)
    {
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=data.Vertices;arrays[(int)Mesh.ArrayType.Color]=data.Colours;
        arrays[(int)Mesh.ArrayType.Index]=data.Indices;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var node=new MeshInstance3D {Mesh=mesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Visible=false};
        AddChild(node);return node;
    }
    private static TileBuild Build(WorldLaboratorySession session,PlanetLodTile key,CancellationToken token)
    {
        const int n=8;var (u,v,size)=key.Bounds;
        var vertices=new List<Vector3>();var colours=new List<Color>();var indices=new List<int>();
        var radius=session.World.Planet.RadiusMeters;
        for(int y=0;y<=n;y++)for(int x=0;x<=n;x++)
        {
            token.ThrowIfCancellationRequested();
            var address=new CubeSphereSurfaceAddress(key.Face,u+size*x/n,v+size*y/n,0);
            var sample=session.Surface.Sample(new SurfaceSampleRequest(session.World.Planet.PlanetId,address));
            var p=CubeSphereProjection.ToUnitSphere(address);
            vertices.Add(WorldLabMesh.Render(p*(1+(sample.HeightMeters+Math.Max(0,sample.WaterDepthMeters))/radius)));
            colours.Add(sample.WaterDepthMeters>0?WorldLabGlobe.WaterColour(sample.LiquidKind):PlanetGlobeBiomeColorPalette.ForBiome(sample.Biome));
        }
        void Triangle(int a,int b,int c)
        {
            if((vertices[b]-vertices[a]).Cross(vertices[c]-vertices[a]).Dot(vertices[a])>0)(b,c)=(c,b);
            indices.AddRange([a,b,c]);
        }
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            int a=y*(n+1)+x,b=a+1,c=a+n+1,d=c+1;Triangle(a,b,d);Triangle(a,d,c);
        }
        void Skirt(int[] edge)
        {
            int start=vertices.Count;
            foreach(var i in edge){vertices.Add(vertices[i]*(float)(1-Math.Min(.03,size*.015)));colours.Add(colours[i]);}
            for(int i=0;i<n;i++){Triangle(edge[i],edge[i+1],start+i);Triangle(edge[i+1],start+i+1,start+i);}
        }
        Skirt(Enumerable.Range(0,n+1).ToArray());Skirt(Enumerable.Range(0,n+1).Select(i=>n*(n+1)+i).ToArray());
        Skirt(Enumerable.Range(0,n+1).Select(i=>i*(n+1)).ToArray());Skirt(Enumerable.Range(0,n+1).Select(i=>i*(n+1)+n).ToArray());
        return new(vertices.ToArray(),colours.ToArray(),indices.ToArray());
    }
    public override void _ExitTree()=>_queue.Dispose();
}
