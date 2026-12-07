using Godot;
using WorldEngine.Geology;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Independent, collision-free preview of sampled original geology.
/// Slicing only rebuilds derived preview triangles, never planet terrain.</summary>
public partial class LabGeologyViewport : SubViewportContainer
{
    private Node3D _scene=null!;
    private Camera3D _camera=null!;
    private MeshInstance3D? _mesh;
    private GeologySection? _section;
    private float _yaw=.8f,_pitch=.45f,_distance=2.8f;
    private bool _orbit,_wire;
    private int _mode;
    private double _slice=.5;
    public string Legend {get;private set;}="";
    public override void _Ready()
    {
        Stretch=true;FocusMode=FocusModeEnum.All;
        var viewport=new SubViewport {OwnWorld3D=true,Size=new Vector2I(900,500),
            RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        AddChild(viewport);_scene=new Node3D();viewport.AddChild(_scene);
        _scene.AddChild(new WorldEnvironment {Environment=new global::Godot.Environment
        {BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color("#202932")}});
        _camera=new Camera3D {Current=true,Near=.01f,Far=100};_scene.AddChild(_camera);
        UpdateCamera();Rebuild();
    }

    public void Display(GeologySection section){_section=section;_distance=2.8f;UpdateCamera();Rebuild();}
    public void SetMode(int mode){_mode=Math.Clamp(mode,0,4);Rebuild();}
    public void SetSlice(double percent){_slice=Math.Clamp(percent/100,0,1);Rebuild();}
    public void SetWire(bool enabled){_wire=enabled;Rebuild();}
    public override void _GuiInput(InputEvent e)
    {
        if(e is InputEventMouseButton b)
        {
            if(b.ButtonIndex==MouseButton.Right||b.ButtonIndex==MouseButton.Left){_orbit=b.Pressed;GrabFocus();AcceptEvent();}
            if(b.Pressed&&b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {_distance=Math.Clamp(_distance*(b.ButtonIndex==MouseButton.WheelUp?.85f:1.18f),.6f,12);UpdateCamera();AcceptEvent();}
        }
        if(e is InputEventMouseMotion m&&_orbit)
        {_yaw-=m.Relative.X*.008f;_pitch=Math.Clamp(_pitch+m.Relative.Y*.008f,-1.4f,1.4f);UpdateCamera();AcceptEvent();}
    }
    private void UpdateCamera()
    {
        if(_camera is null)return;
        _camera.Position=new Vector3(MathF.Sin(_yaw)*MathF.Cos(_pitch),MathF.Sin(_pitch),MathF.Cos(_yaw)*MathF.Cos(_pitch))*_distance;
        _camera.LookAt(Vector3.Zero,Vector3.Up);
    }
    private void Rebuild()
    {
        if(_scene is null||_section is not { } section)return;
        if(_mesh is not null){_scene.RemoveChild(_mesh);_mesh.QueueFree();}
        var geometry=new SectionGeometry(section,_wire||_mode==4);
        geometry.Build(_mode,_slice);
        _mesh=geometry.Upload();_scene.AddChild(_mesh);
        Legend=string.Join("  ",geometry.Materials.OrderBy(x=>x).Select(n=>$"[color={LabGeologyAppearance.Palette.GetValueOrDefault(n,"#b3a595")}]{n}[/color]"));
    }

    private sealed class SectionGeometry(GeologySection section,bool wire)
    {
        private readonly List<Vector3> _vertices=[];
        private readonly List<Color> _colours=[];
        public HashSet<string> Materials {get;}=new(StringComparer.Ordinal);
        private const int N=GeologySection.Resolution;
        private float Scale=>(float)Math.Max(section.Width,section.Depth);
        private Vector3 Point(int x,double elevation,int z)=>new(
            (float)((x*section.Step-section.Width*.5)/Scale),
            (float)((elevation-section.DatumElevation+section.Depth*.5)/Scale),
            (float)((z*section.Step-section.Width*.5)/Scale));
        private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,string material)
        {
            Materials.Add(material);var color=LabGeologyAppearance.Colour(material);
            foreach(var p in wire?new[]{a,b,b,c,c,d,d,a}:new[]{a,b,c,a,c,d})
            {_vertices.Add(p);_colours.Add(color);}
        }
        private void Wall(int x,int z,bool alongZ,int fixedIndex)
        {
            var col=section.At(x,z);
            foreach(var layer in col.Layers)
            {
                double top=layer.TopElevation,bottom=Math.Max(section.BottomElevation,layer.BottomElevation);
                if(top<=bottom)continue;
                if(alongZ)Quad(Point(fixedIndex,top,z),Point(fixedIndex,top,z+1),
                    Point(fixedIndex,bottom,z+1),Point(fixedIndex,bottom,z),layer.Material);
                else Quad(Point(x,top,fixedIndex),Point(x+1,top,fixedIndex),
                    Point(x+1,bottom,fixedIndex),Point(x,bottom,fixedIndex),layer.Material);
            }
        }
        private void Horizontal(int x,int z,double height,string material)
            =>Quad(Point(x,height,z),Point(x+1,height,z),Point(x+1,height,z+1),Point(x,height,z+1),material);
        public void Build(int mode,double fraction)
        {
            int index=Math.Clamp((int)(fraction*N),0,N-1);
            if(mode==1){for(int z=0;z<N;z++)Wall(index,z,true,index);return;}
            if(mode==2){for(int x=0;x<N;x++)Wall(x,index,false,index);return;}
            double height=section.DatumElevation-section.Depth*fraction;
            for(int z=0;z<N;z++)for(int x=0;x<N;x++)
            {
                var col=section.At(x,z);
                if(mode==3)
                {
                    var depth=col.OriginalSurfaceElevation-height;
                    if(depth>=0&&depth<=col.MaximumDepthMetres)
                        Horizontal(x,z,height,col.SampleAtDepth(depth).Material??"weathered_rock");
                    continue;
                }
                if(mode==4)
                {
                    foreach(var layer in col.Layers)
                        if(layer.TopElevation>=section.BottomElevation)Horizontal(x,z,layer.TopElevation,layer.Material);
                    continue;
                }
                // A cutaway block retains the region west of the selected plane.
                if(x>index)continue;
                Horizontal(x,z,col.OriginalSurfaceElevation,col.Layers[0].Material);
                if(x==0)Wall(x,z,true,x);
                if(x==index)Wall(x,z,true,x+1);
                if(z==0)Wall(x,z,false,z);
                if(z==N-1)Wall(x,z,false,z+1);
            }
        }
        public MeshInstance3D Upload()
        {
            var mesh=new ArrayMesh();
            if(_vertices.Count>0)
            {
                var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
                arrays[(int)Mesh.ArrayType.Vertex]=_vertices.ToArray();arrays[(int)Mesh.ArrayType.Color]=_colours.ToArray();
                mesh.AddSurfaceFromArrays(wire?Mesh.PrimitiveType.Lines:Mesh.PrimitiveType.Triangles,arrays);
            }
            return new MeshInstance3D {Mesh=mesh,MaterialOverride=new StandardMaterial3D
            {VertexColorUseAsAlbedo=true,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled}};
        }
    }
}
