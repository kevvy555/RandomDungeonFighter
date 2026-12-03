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
    private AttachedHeadMesh? _headFit;
    private bool _useNative;
    private readonly HairPreviewLayer _hair;
    private readonly UpperBodyModel _bodyModel=new();
    private readonly UpperBodyNativeRig _body;
    private readonly BodyHairPreviewLayer _bodyHair;
    public ArachnidPreview Arachnid {get;}
    public HumanoidMonsterPreview Monster {get;}
    public SerpentinePreview Serpentine {get;}
    private HumanoidMonsterParameters _monsterSettings=HumanoidMonsterParameters.Human;
    private UpperBodyParameters _lastBody=UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral};
    private BodyHairSettings _lastBodyHair=BodyHairSettings.Preset(false);
    private HairDetail _bodyHairDetail=HairDetail.Inspection;
    private bool _bodyHairMoving,_monsterVisible,_showEyes=true;
    private float _tailPose,_toePose;
    public bool MonsterActive=>!_arachnid&&!_serpentine&&_monsterVisible;
    private bool _arachnid,_serpentine;
    private (Vector3 Target,float Yaw,float Pitch,float Distance)? _serpentineCamera;
    private (Vector3 Target,float Yaw,float Pitch,float Distance) _humanoidCamera;
    private (Vector3 Target,float Yaw,float Pitch,float Distance)? _arachnidCamera;
    private UpperBodyPose _pose=UpperBodyPose.Neutral;
    private bool _showBody,_showSkeleton,_showWire;
    private Vector3 _cameraTarget=Vector3.Zero;
    private HeadParameters _lastParameters=HeadParameters.Neutral;
    private float _yaw,_pitch,_distance=4.4f;
    private readonly StandardMaterial3D _skin=new(){AlbedoColor=new Color(.65f,.69f,.73f),Roughness=.85f};
    public HeadGenerationPreview()
    {
        var viewport=new SubViewport{Size=new Vector2I(640,480),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
        Root.AddChild(viewport);
        var world=new Node3D();viewport.AddChild(world);world.AddChild(_camera);world.AddChild(_head);
        _body=new UpperBodyNativeRig(_skin);world.AddChild(_body.Root);_body.Root.Hide();
        _bodyHair=new BodyHairPreviewLayer(_body.Root);
        var materials=new CreatureSurfaceMaterialAdapter();
        Arachnid=new ArachnidPreview(_skin,materials:materials);world.AddChild(Arachnid.Root);Arachnid.Root.Hide();
        Serpentine=new SerpentinePreview(_skin);world.AddChild(Serpentine.Root);Serpentine.Root.Hide();
        Monster=new HumanoidMonsterPreview(_skin,materials:materials);world.AddChild(Monster.Root);Monster.Root.Hide();
        _head.AddChild(_surface);_surface.MaterialOverride=_skin;
        _hair=new HairPreviewLayer(_head);
        var motionTimer=new global::Godot.Timer{WaitTime=1.0/30,Autostart=true};Root.AddChild(motionTimer);motionTimer.Timeout+=()=>{if(Root.IsVisibleInTree()&&!_serpentine){if(_arachnid)Arachnid.Hair.Tick();else if(_monsterVisible)Monster.Hair.Tick();else{_hair.Tick();_bodyHair.Tick();}}};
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
        if(_monsterVisible)throw new InvalidOperationException("Disable extended anatomy and surface options before importing a head.");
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
        if(_serpentine){_showWire=wire;Serpentine.Inspect(_showSkeleton,wire);return "Serpentine morphology and pose controls are active.";}
        if(_arachnid){_showWire=wire;Arachnid.Inspect(_showSkeleton,wire);return "Arachnid morphology and pose controls are active.";}
        p.Validate();landmarks.Validate();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        if(_model.Landmarks!=landmarks)
        {
            _model=new HeadMorphModel(_model.Source,landmarks,_model.Imported);_native=null;
        }
        _useNative=native;_lastParameters=p;_showWire=wire;_showEyes=showEyes;
        if(_monsterVisible){Monster.Inspect(_showSkeleton,wire);return RefreshMonster();}
        RefreshHeadSurface();
        PlaceHead();
        for(var i=0;i<2;i++)
        {
            var eye=_model.Eye(p,i==0?-1:1);
            var c=new Vector3(eye.Center.X,eye.Center.Y,eye.Center.Z);var r=eye.Radius;
            _eyes[i].Position=c;_eyes[i].Scale=Vector3.One*(2*r);
            _irises[i].Position=c+Vector3.Back*r*.91f;_irises[i].Scale=new Vector3(r*.92f,r*.92f,r*.27f);
            _pupils[i].Position=c+Vector3.Back*r*1.045f;_pupils[i].Scale=new Vector3(r*.38f,r*.38f,r*.07f);
            _eyes[i].Visible=_irises[i].Visible=_pupils[i].Visible=showEyes;
        }
        _body.Inspect(_showSkeleton,wire);
        var hairMetrics=RefreshHeadHair();
        var elapsed=timer.Elapsed.TotalMilliseconds;
        var parity=_model.Direct(p).Zip(_model.Blend(p)).Max(v=>N.Distance(v.First,v.Second));
        return $"{_model.Basis.Vertices.Count:N0} vertices | {_model.Basis.TriangleCount:N0} triangles\n"+
            $"Update {elapsed:F2} ms (CPU submission)\nCPU direct/target max delta {parity:E2}\n"+
            (_headFit is not null?"Attached procedural head: CPU morph and exact neck seam.":
                native?"Native independent blend shapes; normals interpolated.":"CPU deformation; normals recomputed.")+
            (_showBody&&_model.Imported?"\nImported head: approximate overlap fit; no automatic cut.":"")+"\n"+hairMetrics;
    }
    public string ConfigureHair(HairSettings settings,HairDetail detail,bool moving)
    {
        _hair.Configure(settings,detail,moving);
        return RefreshHeadHair();
    }

    public string Benchmark(int seed)
    {
        var (ms,bytes,checksum)=_model.Benchmark(200,seed);
        return $"200 CPU mesh preparations: {ms:F1} ms\n{ms/200:F3} ms/head | {bytes/1048576.0:F2} MiB allocated\nChecksum {checksum:F4}\nExcludes GLB I/O, GPU upload and rendering.";
    }

    public string ConfigureBody(UpperBodyParameters parameters)
    {
        _lastBody=parameters;
        if(_serpentine)return "Humanoid morphology retained.";
        if(_monsterVisible&&!_arachnid)return RefreshMonster();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var geometry=_bodyModel.Generate(parameters);
        if(_body.Geometry is null||_body.Geometry.Sections.Count!=geometry.Sections.Count)
            _bodyHair.SetReference(_bodyModel.Generate(UpperBodyParameters.Neutral with
                {Lower=parameters.Lower is null?null:LowerBodyParameters.Neutral}));
        _body.Rebuild(geometry);
        if(_showBody){FrameBody(false);UpdateCamera();}
        _bodyHair.Refresh(_body.CurrentGeometry,_pose);
        if(_showBody){RefreshHeadSurface();RefreshHeadHair();}
        PlaceHead();
        return $"{geometry.Sections.Sum(s=>s.Mesh.Vertices.Count):N0} body vertices | {geometry.TriangleCount:N0} body triangles\n"+
            $"{geometry.Skeleton.Bones.Count} bones | {geometry.Seams.Count} aligned body seams\n"+
            $"Geometry and native submission {timer.Elapsed.TotalMilliseconds:F2} ms (not GPU timing).";
    }

    public void ConfigurePose(UpperBodyPose pose)
    {
        _pose=pose;
        if(_serpentine)return;
        if(_monsterVisible&&!_arachnid){Monster.Pose(pose,_tailPose,_toePose);return;}
        _body.SetPose(pose);_bodyHair.Refresh(_body.CurrentGeometry,pose);PlaceHead();
    }

    public string ConfigureBodyHair(BodyHairSettings settings,HairDetail detail,bool moving)
    {
        _lastBodyHair=settings;_bodyHairDetail=detail;_bodyHairMoving=moving;
        if(_monsterVisible&&!_arachnid)return Monster.ConfigureHair(settings,detail,moving);
        _bodyHair.Configure(settings,detail,moving);
        return _bodyHair.Refresh(_body.CurrentGeometry,_pose);
    }

    public void ShowSkeleton(bool visible)
    {
        _showSkeleton=visible;
        if(_serpentine)Serpentine.Inspect(visible,_showWire);else if(_arachnid)Arachnid.Inspect(visible,_showWire);else if(_monsterVisible)Monster.Inspect(visible,_showWire);else _body.Inspect(visible,_showWire);
    }

    public void SelectArachnid(bool active)
    {
        if(active&&_serpentine)SelectSerpentine(false);
        if(_arachnid==active)return;
        if(active)
        {
            _humanoidCamera=(_cameraTarget,_yaw,_pitch,_distance);
            _head.Hide();_body.Root.Hide();Monster.Root.Hide();Arachnid.Root.Show();
            (_cameraTarget,_yaw,_pitch,_distance)=_arachnidCamera??(new Vector3(0,.45f,0),.48f,.32f,4.4f);
        }
        else
        {
            _arachnidCamera=(_cameraTarget,_yaw,_pitch,_distance);
            Arachnid.Root.Hide();Monster.Root.Visible=_monsterVisible;_head.Visible=!_monsterVisible;
            _body.Root.Visible=!_monsterVisible&&_showBody;
            (_cameraTarget,_yaw,_pitch,_distance)=_humanoidCamera;
        }
        _arachnid=active;UpdateCamera();
    }

    public void SelectSerpentine(bool active)
    {
        if(_serpentine==active)return;
        if(active)
        {
            if(_arachnid)SelectArachnid(false);
            _humanoidCamera=(_cameraTarget,_yaw,_pitch,_distance);
            _head.Hide();_body.Root.Hide();Monster.Root.Hide();Arachnid.Root.Hide();Serpentine.Root.Show();
            (_cameraTarget,_yaw,_pitch,_distance)=_serpentineCamera??(new Vector3(0,.2f,2),1.0f,.55f,8f);
        }
        else
        {
            _serpentineCamera=(_cameraTarget,_yaw,_pitch,_distance);
            Serpentine.Root.Hide();Monster.Root.Visible=_monsterVisible;_head.Visible=!_monsterVisible;
            _body.Root.Visible=!_monsterVisible&&_showBody;
            (_cameraTarget,_yaw,_pitch,_distance)=_humanoidCamera;
        }
        _serpentine=active;UpdateCamera();
    }

    public string ConfigureSerpentine(SerpentineParameters parameters)
    {
        var previous=Serpentine.Geometry?.Parameters.Length;
        var result=Serpentine.Configure(parameters);
        if(_serpentine&&(previous is null||Math.Abs(previous.Value-parameters.Length)>.01f))
        {
            var points=Serpentine.Geometry!.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices);
            var min=points.Aggregate(N.Min);var max=points.Aggregate(N.Max);var center=(min+max)*.5f;
            _cameraTarget=new Vector3(center.X,center.Y,center.Z);
            _distance=Math.Clamp(N.Distance(min,max)*.75f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f)),.6f,50f);
            UpdateCamera();
        }
        Serpentine.Inspect(_showSkeleton,_showWire);
        return result;
    }

    public string ConfigureArachnid(ArachnidParameters parameters)
    {
        var first=Arachnid.Geometry is null;
        var result=Arachnid.Configure(parameters);
        if(first&&_arachnidCamera is null)
        {
            var vertices=Arachnid.Geometry!.Geometry.Sections.SelectMany(s=>s.Mesh.Vertices).ToArray();
            var min=new N(vertices.Min(v=>v.X),vertices.Min(v=>v.Y),vertices.Min(v=>v.Z));
            var max=new N(vertices.Max(v=>v.X),vertices.Max(v=>v.Y),vertices.Max(v=>v.Z));
            var centre=(min+max)*.5f;
            _cameraTarget=new Vector3(centre.X,centre.Y,centre.Z);
            _distance=Math.Max(2.8f,N.Distance(min,max)*.70f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f)));
            UpdateCamera();
        }
        return result;
    }

    public void SetBodyView(bool visible)
    {
        if(_showBody==visible)return;
        if(_arachnid||_serpentine){_showBody=visible;return;}
        if(_monsterVisible){_showBody=visible;FrameMonster(true);UpdateCamera();return;}
        _showBody=visible;_body.Root.Visible=visible;
        if(visible)FrameBody(true);
        else{_cameraTarget=Vector3.Zero;_distance=4.4f;}
        RefreshHeadSurface();RefreshHeadHair();PlaceHead();UpdateCamera();
    }

    public string ConfigureMonster(HumanoidMonsterParameters options)
    {
        ArgumentNullException.ThrowIfNull(options);options.Validate();
        var previous=_monsterSettings;_monsterSettings=options;
        try{return ApplyMonsterOptions();}
        catch{_monsterSettings=previous;throw;}
    }

    public string ConfigureSurface(CreatureVisualSettings surface)
    {
        if(_serpentine)return "Use Snake Skin to edit the serpentine surface.";
        if(_arachnid)return Arachnid.ConfigureSurface(surface);
        return ConfigureMonster(_monsterSettings with {Surface=surface});
    }

    public void ConfigureMonsterPose(float tail,float toe)
    {
        _tailPose=tail;_toePose=toe;
        if(MonsterActive)Monster.Pose(_pose,tail,toe);
    }

    private string ApplyMonsterOptions()
    {
        if(_arachnid||_serpentine)return "Humanoid options retained.";
        var active=_monsterSettings.Anatomy.Profile==HumanoidMorphologyProfile.Fantasy||
            _monsterSettings.Attachments!=HumanoidAttachments.None||!_monsterSettings.Surface.IsDefault;
        if(active)
        {
            var first=!_monsterVisible;
            var result=RefreshMonster();
            _monsterVisible=true;Monster.Root.Show();_body.Root.Hide();_head.Hide();
            if(first){FrameMonster(true);UpdateCamera();}
            return result;
        }
        var wasActive=_monsterVisible;
        _monsterVisible=false;Monster.Root.Hide();_head.Show();_body.Root.Visible=_showBody;
        if(wasActive)
        {
            ConfigureBody(_lastBody);ConfigurePose(_pose);
            ConfigureBodyHair(_lastBodyHair,_bodyHairDetail,_bodyHairMoving);
            Refresh(_lastParameters,_model.Landmarks,_useNative,_showWire,_showEyes);
            if(_showBody)FrameBody(true);else{_cameraTarget=Vector3.Zero;_distance=4.4f;}
            UpdateCamera();
        }
        return "Standard humanoid preview.";
    }

    private string RefreshMonster()
    {
        var options=_monsterSettings with {Body=_lastBody,Head=_lastParameters};
        var result=Monster.Configure(options,_model,_showEyes);
        Monster.Pose(_pose,_tailPose,_toePose);
        Monster.ConfigureHair(_lastBodyHair,_bodyHairDetail,_bodyHairMoving);
        Monster.Inspect(_showSkeleton,_showWire);
        if(_monsterVisible){FrameMonster(false);UpdateCamera();}
        return result;
    }

    private void FrameMonster(bool resetDistance)
    {
        if(Monster.Geometry is null)return;
        var sections=Monster.Geometry.Geometry.Sections;
        var points=(_showBody?sections.SelectMany(s=>s.Mesh.Vertices):
            sections.Where(s=>s.Name is "Head" or "Horns").SelectMany(s=>s.Mesh.Vertices)).ToArray();
        if(points.Length==0)return;
        var min=points.Aggregate(N.Min);var max=points.Aggregate(N.Max);var centre=(min+max)*.5f;
        _cameraTarget=new Vector3(centre.X,centre.Y,centre.Z);
        if(resetDistance)_distance=Math.Clamp(N.Distance(min,max)*.70f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f)),.45f,10);
    }

    private void FrameBody(bool resetDistance)
    {
        if(_body.Geometry is null)return;
        var geometry=_body.Geometry;
        var min=geometry.Sections.Min(s=>s.Mesh.Vertices.Min(p=>p.Y));
        var max=geometry.Neck.Top.Y+.26f;
        _cameraTarget=new Vector3(0,(min+max)*.5f,0);
        if(resetDistance)_distance=Math.Max(1.75f,(max-min)*.65f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f)));
    }

    private void PlaceHead()
    {
        var p=_lastParameters;
        if(!_showBody||_body.Geometry is null)
        {
            _head.Position=Vector3.Zero;_head.Quaternion=Quaternion.Identity;
            _head.Scale=Vector3.One*p.Scale;return;
        }
        var geometry=_body.Geometry;
        var skin=geometry.Skeleton.SkinMatrices(_pose.Rotations(geometry.Skeleton))[(int)BodyBoneId.Head];
        var restCenter=_headFit?.RestCenter??geometry.Neck.Top+N.UnitY*(.102f*p.Scale);
        var centre=N.Transform(restCenter,skin);
        var q=System.Numerics.Quaternion.CreateFromRotationMatrix(skin);
        _head.Position=new Vector3(centre.X,centre.Y,centre.Z);
        _head.Quaternion=new Quaternion(q.X,q.Y,q.Z,q.W);
        _head.Scale=Vector3.One*(_headFit?.Scale??.12f*p.Scale);
    }

    private void RefreshHeadSurface()
    {
        var p=_lastParameters;
        _headFit=_showBody&&_body.Geometry is not null&&!_model.Imported
            ?ProceduralHeadAttachment.Create(_model,p,_body.Geometry):null;
        if(_headFit is not null)_surface.Mesh=HeadMeshAdapter.Attached(_headFit);
        else if(_useNative)
        {
            _native??=HeadMeshAdapter.Native(_model);
            if(_surface.Mesh!=_native)_surface.Mesh=_native;
            HeadMeshAdapter.ApplyNative(_surface,p);
        }
        else _surface.Mesh=HeadMeshAdapter.Direct(_model,p);
        _wire.Visible=_showWire;
        _wire.Mesh=!_showWire?null:_headFit is not null
            ?HeadMeshAdapter.Wire(_headFit.Mesh,_headFit.Mesh.Vertices)
            :HeadMeshAdapter.Wire(_model.Basis,_model.Blend(p));
    }

    private string RefreshHeadHair()
    {
        var fit=_headFit;
        return _hair.Refresh(_model,_lastParameters,fit is null?null:
            root=>fit.RetainsTriangle(_model.Source,root.Triangle));
    }

    private void UpdateCamera()
    {
        var offset=new Vector3(MathF.Sin(_yaw)*MathF.Cos(_pitch),MathF.Sin(_pitch),MathF.Cos(_yaw)*MathF.Cos(_pitch))*_distance;
        _camera.LookAtFromPosition(_cameraTarget+offset,_cameraTarget,Vector3.Up);
    }

    private void Orbit(InputEvent input)
    {
        if(input is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Left)!=0)
        {
            _yaw=MathF.IEEERemainder(_yaw-motion.Relative.X*.01f,MathF.Tau);
            _pitch=Math.Clamp(_pitch+motion.Relative.Y*.01f,-1.4f,1.4f);
        }
        else if(input is InputEventMouseButton {Pressed:true} mouse&&mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            _distance=Math.Clamp(_distance*(mouse.ButtonIndex==MouseButton.WheelUp?.84f:1.19f),(_showBody||_serpentine) ? .35f : 1.25f,_serpentine?50f:10);
        else return;
        UpdateCamera();
        Root.AcceptEvent();
    }
}
