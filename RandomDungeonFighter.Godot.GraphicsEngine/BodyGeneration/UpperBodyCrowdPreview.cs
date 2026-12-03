using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;
using N=System.Numerics.Vector3;
using System.Diagnostics;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Actual full-body crowd rendering harness. Identical seeded actors,
/// fixed camera, static/posed and hair off/on; no campaign objects or saves.</summary>
public enum CreatureCrowdKind { Humanoid,Arachnid,Mixed,ExtremeHumanoid,DaemonAttachments,DaemonMaterial,DaemonWithoutNoise,DaemonFull,MixedMonsters,Serpentine }

public sealed class UpperBodyCrowdPreview
{
    public SubViewportContainer Root {get;}=new(){Stretch=true,CustomMinimumSize=new Vector2(360,300),
        SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly SubViewport _viewport=new(){OwnWorld3D=true,Size=new Vector2I(960,540),
        RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
    private readonly Node3D _crowd=new();
    private readonly Camera3D _camera=new(){Current=true,Fov=45};
    private readonly StandardMaterial3D _skin=new(){AlbedoColor=new Color(.65f,.69f,.73f),Roughness=.85f};
    private readonly HairMeshAdapter _adapter=new();
    private readonly List<Actor> _actors=new();
    private readonly List<ArachnidPreview> _spiders=new();
    private readonly List<HumanoidMonsterPreview> _monsters=new();
    private readonly List<SerpentinePreview> _snakes=new();
    private readonly CreatureSurfaceMaterialAdapter _materials=new();
    private bool _running;

    private sealed record Actor(UpperBodyNativeRig Rig,Node3D Head,AttachedHeadMesh Fit,
        BodyHairPreviewLayer BodyHair,MeshInstance3D HeadHair);

    public UpperBodyCrowdPreview()
    {
        Root.AddChild(_viewport);_viewport.AddChild(_crowd);_viewport.AddChild(_camera);
        _viewport.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-35,-30,0),LightEnergy=1.5f});
        _viewport.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment{
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.1f,.13f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.55f}});
    }

    public void Clear()
    {
        if(_running)throw new InvalidOperationException("Finish the current benchmark first.");
        foreach(var child in _crowd.GetChildren()){_crowd.RemoveChild(child);child.QueueFree();}
        _actors.Clear();_spiders.Clear();_monsters.Clear();_snakes.Clear();
    }

    public string Prepare(int count,int seed,HairDetail detail,bool fullBody=true,CreatureCrowdKind kind=CreatureCrowdKind.Humanoid)
    {
        if(count is not(1 or 10 or 25 or 50 or 100 or 200))throw new ArgumentOutOfRangeException(nameof(count));
        if(!Enum.IsDefined(kind))throw new ArgumentOutOfRangeException(nameof(kind));
        Clear();
        if(kind==CreatureCrowdKind.Serpentine)return PrepareSerpentine(count,seed,detail);
        var timer=Stopwatch.StartNew();
        var allocated=GC.GetTotalAllocatedBytes(false);
        var model=new UpperBodyModel();
        var monsterModel=new HumanoidMonsterModel();
        var reference=new BodyHairSurface(model.Generate(UpperBodyParameters.Neutral with {Lower=fullBody?LowerBodyParameters.Neutral:null}));
        var headModel=new HeadMorphModel(OvalHeadGenerator.Create(),HeadLandmarks.Default);
        var sampler=new HairFollicles(headModel.Source);
        var columns=(int)Math.Ceiling(Math.Sqrt(count*1.5));
        var rows=(int)Math.Ceiling(count/(double)columns);
        int bodyTriangles=0,hairTriangles=0,bodyVertices=0,bones=0;
        var monsterMode=(int)kind>=(int)CreatureCrowdKind.ExtremeHumanoid;
        var rowSpacing=monsterMode?4.5f:kind==CreatureCrowdKind.Humanoid?(fullBody?2.85f:1.65f):3.2f;
        var columnSpacing=monsterMode?4.5f:kind==CreatureCrowdKind.Humanoid?2.15f:3.2f;
        var spiderReference=kind==CreatureCrowdKind.Humanoid?null:new BodyHairSurface(ArachnidModel.Generate(ArachnidParameters.Neutral));
        try
        {
            for(var i=0;i<count;i++)
            {
                var id=unchecked(seed+i);
                var position=new Vector3((i%columns-(columns-1)*.5f)*columnSpacing,
                    ((rows-1)*.5f-i/columns)*rowSpacing+(fullBody ? .15f : -.35f),0);
                if(kind==CreatureCrowdKind.Arachnid||kind==CreatureCrowdKind.Mixed&&i%2==1||kind==CreatureCrowdKind.MixedMonsters&&i%3==1)
                {
                    var spider=new ArachnidPreview(_skin,_adapter,_materials);
                    spider.Root.Position=position+new Vector3(0,-.40f,0);
                    spider.Root.RotationDegrees=new Vector3(24,0,0);_crowd.AddChild(spider.Root);
                    spider.Configure(ArachnidPresets.FromSeed(id,CreatureTopology.Arachnid),spiderReference);
                    spider.ConfigureHair(BodyHairSettings.Preset(true,id),detail,false);
                    foreach(var mesh in spider.Binding!.Instances.Values)mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                    _spiders.Add(spider);
                    var g=spider.Geometry!.Geometry;
                    bodyTriangles+=g.TriangleCount;bodyVertices+=g.Sections.Sum(s=>s.Mesh.Vertices.Count);
                    bones+=g.Skeleton.Bones.Count;hairTriangles+=spider.Hair.TriangleCount;
                    continue;
                }
                if(monsterMode&&(kind!=CreatureCrowdKind.MixedMonsters||i%3==2))
                {
                    var monster=new HumanoidMonsterPreview(_skin,_adapter,_materials,monsterModel);
                    monster.Root.Position=position;_crowd.AddChild(monster.Root);
                    monster.Configure(MonsterParameters(kind,id));
                    monster.ConfigureHair(BodyHairSettings.Preset(true,id),detail,false);
                    foreach(var mesh in monster.Binding!.Instances.Values)mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                    _monsters.Add(monster);
                    var g=monster.Geometry!.Geometry;
                    bodyTriangles+=g.TriangleCount;bodyVertices+=g.Sections.Sum(s=>s.Mesh.Vertices.Count);
                    bones+=g.Skeleton.Bones.Count;hairTriangles+=monster.Hair.TriangleCount;
                    continue;
                }
                var geometry=model.Generate(UpperBodyMorphPresets.FromSeed(id) with {Lower=fullBody?LowerBodyMorphPresets.FromSeed(id):null});
                var hp=HeadParameters.FromSeed(id);
                var fit=ProceduralHeadAttachment.Create(headModel,hp,geometry);
                var actor=new Node3D{Position=position};
                _crowd.AddChild(actor);
                var rig=new UpperBodyNativeRig(_skin);actor.AddChild(rig.Root);rig.Rebuild(geometry);
                foreach(var mesh in rig.Instances.Values)mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                var head=new Node3D();actor.AddChild(head);
                head.AddChild(new MeshInstance3D{Mesh=HeadMeshAdapter.Attached(fit),MaterialOverride=_skin,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
                var hs=HairSettings.Preset(HairPreset.FullFur,id);
                var roots=sampler.Generate(headModel.Landmarks,hs,detail)
                    .Where(r=>fit.RetainsTriangle(headModel.Source,r.Triangle)).ToArray();
                var headCards=new HairCards(headModel.Basis,headModel.Blend(hp),roots,hs,detail);
                var headHair=new MeshInstance3D{Mesh=_adapter.Upload(headCards.Build()),MaterialOverride=_adapter.Material,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                head.AddChild(headHair);
                var bodyHair=new BodyHairPreviewLayer(actor,_adapter);
                bodyHair.SetReference(reference);bodyHair.Configure(BodyHairSettings.Preset(true,id),detail,false);
                bodyHair.Refresh(geometry,UpperBodyPose.Neutral);
                var item=new Actor(rig,head,fit,bodyHair,headHair);PlaceHead(item,UpperBodyPose.Neutral);
                _actors.Add(item);
                bodyTriangles+=geometry.TriangleCount+fit.Mesh.TriangleCount;
                bodyVertices+=geometry.Sections.Sum(section=>section.Mesh.Vertices.Count)+fit.Mesh.Vertices.Count;
                bones+=geometry.Skeleton.Bones.Count;
                hairTriangles+=bodyHair.TriangleCount+roots.Length*HairSettings.Budget(detail).Segments*2;
            }
        }
        catch{Clear();throw;}
        var aspect=Math.Clamp(_viewport.Size.X/(float)Math.Max(1,_viewport.Size.Y),.5f,1.25f);
        var extent=Math.Max(rows*rowSpacing,columns*columnSpacing/aspect);
        _camera.Position=new Vector3(0,0,Math.Max(3,extent*.5f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f))+1.5f));
        return $"{count} seeded {kind} creatures ({_actors.Count} humanoids, {_spiders.Count} arachnids, {_monsters.Count} extended humanoids) | {bodyVertices:N0} skin vertices | {bodyTriangles:N0} skin triangles | {bones:N0} bones | {hairTriangles:N0} hair triangles\n"+
            $"Preparation + upload: {timer.Elapsed.TotalMilliseconds:F1} ms | {(GC.GetTotalAllocatedBytes(false)-allocated)/1048576.0:F2} MiB managed allocations | {GC.GetTotalMemory(false)/1048576.0:F2} MiB total managed heap | monster cache {monsterModel.CacheMetrics.Hits}/{monsterModel.CacheMetrics.Misses} hits/misses. Full-fur test settings.";
    }

    private string PrepareSerpentine(int count,int seed,HairDetail detail)
    {
        var timer=Stopwatch.StartNew();var allocated=GC.GetTotalAllocatedBytes(false);
        var resources=new SerpentinePreviewResources();
        var resolution=detail switch
        {
            HairDetail.Inspection=>SerpentineDetail.Ultra,HairDetail.Combat=>SerpentineDetail.High,
            HairDetail.Medium=>SerpentineDetail.Medium,_=>SerpentineDetail.Low
        };
        var p=SerpentinePresets.FromSeed(SerpentinePreset.Constrictor,seed) with {Detail=resolution,SpineBones=32};
        var columns=(int)Math.Ceiling(Math.Sqrt(count*1.5));var rows=(int)Math.Ceiling(count/(double)columns);
        var spacing=p.Length*1.3f;long triangles=0,vertices=0,bones=0;
        try
        {
            for(var i=0;i<count;i++)
            {
                var snake=new SerpentinePreview(_skin,resources);_crowd.AddChild(snake.Root);
                snake.Configure(p);
                snake.Root.RotationDegrees=new Vector3(0,90,0);
                snake.Root.Position=new Vector3((i%columns-(columns-1)*.5f)*spacing-p.Length*.5f,
                    ((rows-1)*.5f-i/columns)*spacing*.55f,0);
                snake.Root.RotationDegrees=new Vector3(25,90,0);
                foreach(var mesh in snake.Binding!.Instances.Values)mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                _snakes.Add(snake);
                var g=snake.Geometry!.Geometry;triangles+=g.TriangleCount;
                vertices+=g.Sections.Sum(s=>s.Mesh.Vertices.Count);bones+=g.Skeleton.Bones.Count;
            }
        }
        catch{Clear();throw;}
        var aspect=Math.Clamp(_viewport.Size.X/(float)Math.Max(1,_viewport.Size.Y),.5f,1.25f);
        var extent=Math.Max(rows*spacing*.55f,columns*spacing/aspect);
        _camera.Position=new Vector3(0,0,Math.Max(3,extent*.55f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f))+2));
        return $"{count} serpentine creatures | {vertices:N0} submitted vertices | {triangles:N0} triangles | {bones:N0} bones\n"+
            $"Preparation/upload {timer.Elapsed.TotalMilliseconds:F1} ms | {(GC.GetTotalAllocatedBytes(false)-allocated)/1048576.0:F2} MiB allocated | shared rest cache {resources.Metrics.Hits}/{resources.Metrics.Misses} hits/misses";
    }

    private static HumanoidMonsterParameters MonsterParameters(CreatureCrowdKind kind,int seed)
    {
        var p=HumanoidMonsterPresets.FromSeed("lava-daemon",new CreatureGenerationIdentity(seed));
        return kind switch
        {
            CreatureCrowdKind.ExtremeHumanoid=>p with {Attachments=HumanoidAttachments.None,
                Anatomy=HumanoidAnatomy.Fantasy,Surface=CreatureVisualSettings.Default},
            CreatureCrowdKind.DaemonAttachments=>p with {Surface=CreatureVisualSettings.Default},
            CreatureCrowdKind.DaemonMaterial=>p with {Attachments=HumanoidAttachments.None,
                Anatomy=HumanoidAnatomy.Fantasy,Surface=p.Surface with {Noise=SurfaceNoiseSettings.Disabled}},
            CreatureCrowdKind.DaemonWithoutNoise=>p with {Surface=p.Surface with {Noise=SurfaceNoiseSettings.Disabled}},
            _=>p
        };
    }

    private static void PlaceHead(Actor actor,UpperBodyPose pose)
    {
        var skeleton=actor.Rig.Geometry.Skeleton;
        var matrix=skeleton.SkinMatrices(pose.Rotations(skeleton))[(int)BodyBoneId.Head];
        var center=N.Transform(actor.Fit.RestCenter,matrix);
        var q=System.Numerics.Quaternion.CreateFromRotationMatrix(matrix);
        actor.Head.Position=new Vector3(center.X,center.Y,center.Z);
        actor.Head.Quaternion=new Quaternion(q.X,q.Y,q.Z,q.W);
        actor.Head.Scale=Vector3.One*actor.Fit.Scale;
    }

    private void ApplyPose(UpperBodyPose pose,bool hair,float? motionTime=null)
    {
        foreach(var actor in _actors)
        {
            actor.Rig.SetPose(pose);PlaceHead(actor,pose);
            if(hair)actor.BodyHair.Refresh(actor.Rig.CurrentGeometry,pose);
        }
        foreach(var spider in _spiders)spider.Pose(motionTime.HasValue?ArachnidMotion.Walking:ArachnidMotion.Standing,
            motionTime??0,updateHair:hair);
        foreach(var snake in _snakes)snake.Pose(motionTime.HasValue?SerpentineMotion.Slither:SerpentineMotion.Idle,motionTime??0);
        foreach(var monster in _monsters)monster.Pose(pose,motionTime.HasValue?MathF.Sin(motionTime.Value*4)*20:0,
            motionTime.HasValue?MathF.Sin(motionTime.Value*5)*12:0,hair);
    }

    private void SetHairVisible(bool visible)
    {
        foreach(var a in _actors){a.BodyHair.Visible=visible;a.HeadHair.Visible=visible;}
        foreach(var spider in _spiders)spider.Hair.Visible=visible;
        foreach(var monster in _monsters)monster.Hair.Visible=visible;
    }

    private sealed record Metric(double Frame,double Calls,double Primitives,double Submit,double RenderCpu,double RenderGpu)
    {
        public string Report(string name)=>$"{name}: {Frame:F2} ms/frame ({1000/Math.Max(.001,Frame):F1} fps) | "+
            $"{Calls:F0} draws | {Primitives:F0} primitives | {Submit:F2} ms CPU submit | "+
            $"viewport render CPU {Time(RenderCpu)} | GPU {Time(RenderGpu)}";
        private static string Time(double value)=>value>0?$"{value:F2} ms":"unavailable";
    }

    public async Task<string> Compare()
    {
        if(_running)throw new InvalidOperationException("Benchmark already running.");
        if(_actors.Count+_spiders.Count+_monsters.Count+_snakes.Count==0)throw new InvalidOperationException("Prepare body crowd first.");
        CheckVisible();_running=true;
        RenderingServer.ViewportSetMeasureRenderTime(_viewport.GetViewportRid(),true);
        try
        {
            if(_snakes.Count>0)
            {
                var still=await Measure(false,false);var moving=await Measure(false,true);
                if(still.Calls<=0||still.Primitives<=0||moving.Calls<=0||moving.Primitives<=0)
                    throw new InvalidOperationException("Expected visible serpentine geometry was not rendered.");
                return still.Report("Static serpentine")+"\n"+moving.Report("Animated serpentine")+"\nShared immutable rest meshes; independent skeletal pose submission.";
            }
            var staticBare=await Measure(false,false);
            var staticFur=await Measure(true,false);
            var posedBare=await Measure(false,true);
            var posedFur=await Measure(true,true);
            var flowingFur=await Measure(true,false,true);
            if(staticBare.Calls<=0||staticBare.Primitives<=0||staticFur.Primitives<=staticBare.Primitives||
                posedBare.Calls<=0||posedBare.Primitives<=0||posedFur.Primitives<=posedBare.Primitives)
                throw new InvalidOperationException("Expected visible creature/hair geometry was not rendered.");
            return string.Join("\n",staticBare.Report("Static hairless"),staticFur.Report("Static fur"),
                posedBare.Report("Posed hairless"),posedFur.Report("Posed fur"),flowingFur.Report("Static pose, flowing body fur"),
                "Frame wall time includes pacing/rendering; CPU submit includes corrective mesh updates and posed hair upload. Flowing phase includes capped body guide motion; head hair stays static. Viewport rendering times exclude scripts; unavailable counters are labelled.");
        }
        finally
        {
            _running=false;
            if(GodotObject.IsInstanceValid(Root)&&Root.IsInsideTree())
            {
                RenderingServer.ViewportSetMeasureRenderTime(_viewport.GetViewportRid(),false);
                foreach(var actor in _actors)actor.BodyHair.SetMoving(false);
                foreach(var spider in _spiders)spider.Hair.SetMoving(false);
                foreach(var monster in _monsters)monster.Hair.SetMoving(false);
                SetHairVisible(true);ApplyPose(UpperBodyPose.Neutral,true);
            }
        }
    }

    private async Task<Metric> Measure(bool hair,bool moving,bool flowing=false)
    {
        SetHairVisible(hair);ApplyPose(UpperBodyPose.Neutral,hair);
        foreach(var actor in _actors)actor.BodyHair.SetMoving(flowing);
        foreach(var spider in _spiders)spider.Hair.SetMoving(flowing);
        foreach(var monster in _monsters)monster.Hair.SetMoving(flowing);
        double frames=0,calls=0,primitives=0,submit=0,cpu=0,gpu=0;
        const int warmup=4,samples=12;
        for(var i=0;i<warmup+samples;i++)
        {
            CheckVisible();var timer=Stopwatch.StartNew();
            if(moving)
            {
                var wave=.5f+.5f*MathF.Sin(i*.55f);
                var arm=new ArmPoseParameters(ShoulderLift:30+wave*35,ElbowBend:25+wave*90,
                    ForearmTwist:wave*30);
                var pose=LowerBodyPoses.Sample(LowerBodyMotion.Walking,i*.08f) with {Left=arm,Right=arm,SpineTwist=(wave-.5f)*20};
                var work=Stopwatch.StartNew();ApplyPose(pose,hair,i*.08f);
                if(i>=warmup)submit+=work.Elapsed.TotalMilliseconds;
            }
            if(flowing)
            {
                var work=Stopwatch.StartNew();
                foreach(var actor in _actors)actor.BodyHair.Tick();
                foreach(var spider in _spiders)spider.Hair.Tick();
                foreach(var monster in _monsters)monster.Hair.Tick();
                if(i>=warmup)submit+=work.Elapsed.TotalMilliseconds;
            }
            await Root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            CheckVisible();
            if(i<warmup)continue;
            frames+=timer.Elapsed.TotalMilliseconds;
            calls+=_viewport.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.DrawCallsInFrame);
            primitives+=_viewport.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.PrimitivesInFrame);
            cpu+=RenderingServer.ViewportGetMeasuredRenderTimeCpu(_viewport.GetViewportRid());
            gpu+=RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport.GetViewportRid());
        }
        return new(frames/samples,calls/samples,primitives/samples,submit/samples,cpu/samples,gpu/samples);
    }

    private void CheckVisible()
    {
        if(!GodotObject.IsInstanceValid(Root)||!Root.IsInsideTree()||!Root.IsVisibleInTree())
            throw new InvalidOperationException("Show the creature crowd preview first.");
    }
}
