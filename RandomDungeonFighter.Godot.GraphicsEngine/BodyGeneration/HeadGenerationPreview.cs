using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Isolated native preview; no character, campaign or arena state.</summary>
public sealed class HeadGenerationPreview
{
    public SubViewportContainer Root {get;}=new(){Stretch=true,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
        SizeFlagsVertical=Control.SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(360,300)};
    private readonly Node3D _head=new();
    private readonly Camera3D _camera=new(){Position=new Vector3(0,0,4.4f),Fov=42,Current=true,Near=.02f};
    private readonly MeshInstance3D _surface=new();
    private readonly MeshInstance3D _wire=new(){Visible=false};
    private readonly MeshInstance3D[] _eyes=new MeshInstance3D[2];
    private readonly MeshInstance3D[] _irises=new MeshInstance3D[2];
    private readonly MeshInstance3D[] _pupils=new MeshInstance3D[2];
    private HeadMorphModel _model=new(OvalHeadGenerator.Create(),HeadLandmarks.Default);
    private ArrayMesh? _native;
    private readonly HairPreviewLayer _hair;
    private HeadParameters _lastParameters=HeadParameters.Neutral;
    private float _yaw,_pitch,_distance=4.4f;
    private readonly StandardMaterial3D _skin=new(){AlbedoColor=new Color(.65f,.69f,.73f),Roughness=.85f};
    public HeadGenerationPreview()
    {
        var viewport=new SubViewport{Size=new Vector2I(640,480),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
        Root.AddChild(viewport);
        var world=new Node3D();viewport.AddChild(world);world.AddChild(_camera);world.AddChild(_head);
        _head.AddChild(_surface);_surface.MaterialOverride=_skin;
        _hair=new HairPreviewLayer(_head);
        var motionTimer=new global::Godot.Timer{WaitTime=1.0/30,Autostart=true};Root.AddChild(motionTimer);motionTimer.Timeout+=()=>{if(Root.IsVisibleInTree())_hair.Tick();};
        _head.AddChild(_wire);_wire.MaterialOverride=new StandardMaterial3D{
            AlbedoColor=new Color(.12f,.24f,.32f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            NoDepthTest=false};
        var sphere=new SphereMesh{Radius=.5f,Height=1,RadialSegments=32,Rings=16};
        var eyeMat=new StandardMaterial3D{AlbedoColor=new Color(.91f,.93f,.95f),Roughness=.35f};
        var irisMat=new StandardMaterial3D{AlbedoColor=new Color(.24f,.43f,.45f),Roughness=.45f};
        var pupilMat=new StandardMaterial3D{AlbedoColor=new Color(.025f,.03f,.035f),Roughness=.3f};
        for(var i=0;i<2;i++)
        {
            _eyes[i]=new MeshInstance3D{Mesh=sphere,MaterialOverride=eyeMat};
            _irises[i]=new MeshInstance3D{Mesh=sphere,MaterialOverride=irisMat};
            _pupils[i]=new MeshInstance3D{Mesh=sphere,MaterialOverride=pupilMat};
            _head.AddChild(_eyes[i]);_head.AddChild(_irises[i]);_head.AddChild(_pupils[i]);
        }
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-35,-30,0),LightEnergy=1.45f});
        world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(20,145,0),LightEnergy=.65f});
        world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment{
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.09f,.11f,.14f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.5f}});
        Root.GuiInput+=Orbit;
        Refresh(HeadParameters.Neutral,HeadLandmarks.Default,false,false,true);
    }

    public string Load(string path,int yaw)
    {
        var (mesh,description)=HeadGlbImporter.Load(path,yaw);
        _model=new HeadMorphModel(mesh,HeadLandmarks.Default,true);_native=null;
        return description;
    }
    public string ResetSource()
    {
        _model=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);_native=null;
        return "Procedural oval head";
    }

    public string Refresh(HeadParameters p,HeadLandmarks landmarks,bool native,bool wire,bool showEyes)
    {
        p.Validate();landmarks.Validate();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        if(_model.Landmarks!=landmarks)
        {
            _model=new HeadMorphModel(_model.Source,landmarks,_model.Imported);_native=null;
        }
        if(native)
        {
            _native??=HeadMeshAdapter.Native(_model);
            if(_surface.Mesh!=_native)_surface.Mesh=_native;
            HeadMeshAdapter.ApplyNative(_surface,p);
        }
        else _surface.Mesh=HeadMeshAdapter.Direct(_model,p);
        _head.Scale=Vector3.One*p.Scale;
        for(var i=0;i<2;i++)
        {
            var eye=_model.Eye(p,i==0?-1:1);
            var c=new Vector3(eye.Center.X,eye.Center.Y,eye.Center.Z);var r=eye.Radius;
            _eyes[i].Position=c;_eyes[i].Scale=Vector3.One*(2*r);
            _irises[i].Position=c+Vector3.Back*r*.91f;_irises[i].Scale=new Vector3(r*.92f,r*.92f,r*.27f);
            _pupils[i].Position=c+Vector3.Back*r*1.045f;_pupils[i].Scale=new Vector3(r*.38f,r*.38f,r*.07f);
            _eyes[i].Visible=_irises[i].Visible=_pupils[i].Visible=showEyes;
        }
        _wire.Visible=wire;
        if(wire)_wire.Mesh=HeadMeshAdapter.Wire(_model.Basis,_model.Blend(p));else _wire.Mesh=null;
        _lastParameters=p;
        var hairMetrics=_hair.Refresh(_model,p);
        var elapsed=timer.Elapsed.TotalMilliseconds;
        var parity=_model.Direct(p).Zip(_model.Blend(p)).Max(v=>N.Distance(v.First,v.Second));
        return $"{_model.Basis.Vertices.Count:N0} vertices | {_model.Basis.TriangleCount:N0} triangles\n"+
            $"Update {elapsed:F2} ms (CPU submission)\nCPU direct/target max delta {parity:E2}\n"+
            (native?"Native independent blend shapes; normals interpolated.":"CPU deformation; normals recomputed.")+"\n"+hairMetrics;
    }
    public string ConfigureHair(HairSettings settings,HairDetail detail,bool moving)
    {
        _hair.Configure(settings,detail,moving);
        return _hair.Refresh(_model,_lastParameters);
    }

    public string Benchmark(int seed)
    {
        var (ms,bytes,checksum)=_model.Benchmark(200,seed);
        return $"200 CPU mesh preparations: {ms:F1} ms\n{ms/200:F3} ms/head | {bytes/1048576.0:F2} MiB allocated\nChecksum {checksum:F4}\nExcludes GLB I/O, GPU upload and rendering.";
    }

    private void Orbit(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
        {
            _yaw=MathF.IEEERemainder(_yaw-motion.Relative.X*.01f,MathF.Tau);
            _pitch=Math.Clamp(_pitch+motion.Relative.Y*.01f,-1.4f,1.4f);
        }
        else if(input is InputEventMouseButton {Pressed:true} mouse&&mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            _distance=Math.Clamp(_distance*(mouse.ButtonIndex==MouseButton.WheelUp?.84f:1.19f),1.25f,10);
        else return;
        var offset=new Vector3(MathF.Sin(_yaw)*MathF.Cos(_pitch),MathF.Sin(_pitch),MathF.Cos(_yaw)*MathF.Cos(_pitch))*_distance;
        _camera.LookAtFromPosition(offset,Vector3.Zero,Vector3.Up);
        Root.AcceptEvent();
    }
}
