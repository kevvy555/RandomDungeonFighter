using Godot;
using MineIT.Godot.GraphicsEngine.World.Coordinates;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Generation;
using WorldEngine.Diagnostics;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Isolated lab viewport. Single cancellable CPU job, engine-thread resource creation.</summary>
public partial class WorldLabView : SubViewportContainer
{
    private sealed record JobResult(WorldLaboratorySession Session,LabSurfaceBuild? Surface,LabVolumeBuild? Volume,LabGlobeBuild? Globe=null,TerrainEditSnapshot? Candidate=null,long ExpectedRevision=0,bool FlightPreparation=false,CubeSphereSurfaceAddress? FlightSite=null,BodyVolumeSceneBuild? Sparse=null,bool Relocate=false,BaseDensityWarmup? Warmup=null,string? MiningReport=null,WorldEngine.Geology.GeologySection? GeologySection=null);
    private readonly CancellationTokenSource _lifetime=new();
    private CancellationTokenSource? _jobCancellation;
    private readonly LabLoadProgress _progress=new();
    public LabProgressSnapshot LoadingProgress=>_progress.Current;
    public bool CanEdit=>!Busy&&!FlightActive&&_session is not null&&(_mode=="Excavation"&&CurrentVolume||_mode=="Sparse excavation"&&_sparseVolume is not null);
    public bool CanCarve=>CanEdit||!Busy&&!FlightActive&&_mode=="Surface"&&_session is not null&&_surface is not null&&_session.Edits.Count==0;
    public bool CanDropProbe=>CanEdit&&_volume is not null;
    public bool CanLoadPatch=>!Busy&&!FlightActive&&_surface is not null;
    public bool CanLoadSurface=>!Busy&&_session is not null&&!HasCharacter&&!HasShip;
    public bool CanTravelBenchmark=>CanLoadSurface&&_session!.Edits.Count==0&&_mode=="Surface";
    public bool CanBenchmark=>!Busy&&!HasCharacter&&!HasShip&&(_mode=="Surface"&&CanLoadSurface||CanEdit);
    public bool CanExportBenchmark=>!Busy&&_lastBenchmark is not null;
    private SubViewport _viewport=null!;
    private Node3D _scene=null!;
    private Camera3D _camera=null!;
    private global::Godot.Environment _labEnvironment=null!;
    private Node3D? _display;
    private Task<JobResult>? _job;
    private WorldLaboratorySession? _session;
    private LabSurfaceBuild? _surface;
    private LabVolumeBuild? _volume;
    private WorldLabMaterials? _materials;
    private CubeSphereSurfaceAddress _anchor;
    private string _mode="Surface";
    private Vector3 _focus;
    private float _yaw=.8f,_pitch=.6f,_distance=800;
    private int _surfaceResolution=24,_volumeCells=24,_windowRadius=1;
    private double _spacing=1;
    private ExcavationExtent? _extent;
    private bool _decorations=true;
    private bool _orbit;
    private double _statusElapsed;
    private string _last="Generate a planet to begin.";
    private Node3D? _pendingSurfaceRoot;
    private Queue<LabSurfaceChunk>? _pendingSurfaceChunks;
    private LabSurfaceBuild? _pendingSurfaceBuild;
    private WorldLaboratorySession? _pendingSession;
    private WorldLabMaterials? _pendingMaterials;
    private bool _showWater=true,_showTrees=true,_showRocks=true,_wireframe;
    private LabTerrainWireframe _terrainWireframe=new();
    private LabGlobeBuild? _globeCache;
    private float _pendingDistance=800;
    private MetricPosition? _rebaseFocus;
    private MetricPosition? _rebaseCamera;
    private LabBenchmarkCapture? _benchmark;
    private bool _benchmarkTravel;
    private LocalPlanetFrame? _benchmarkOrigin;
    private LabBenchmarkReport? _lastBenchmark;
    private bool _highlightHybrid;
    private int _benchmarkRemaining;
    private RigidBody3D? _probe;
    private string _probeStatus="";
    private string _benchmarkLabel="";

    public string StatusText=>_last;
    public string ViewMode=>_mode;
    public string TerrainDiagnostics=>_surface is { } surface
        ?$"Chunks {surface.Chunks.Count} | reused {surface.ReusedChunks}\nTriangles {surface.Chunks.Sum(c=>c.Mesh.Indices.Length/3):N0}\nRelief {surface.Diagnostics.MaxHeight-surface.Diagnostics.MinHeight:F1} m\nElevation {surface.Diagnostics.MinHeight:F1}..{surface.Diagnostics.MaxHeight:F1} m\nWet {surface.Diagnostics.WetPercent:F0}% | depth {surface.Diagnostics.MaxWaterDepth:F1} m\nTrees {surface.Diagnostics.Trees:N0} | rocks {surface.Diagnostics.Rocks:N0}\nCPU build {surface.Milliseconds:F0} ms"
        :"No surface loaded.";
    public string VolumeDiagnostics=>_sparseVolume is { } sparse?SparseDiagnostics(sparse):_volume is { } volume
        ?$"Revision {volume.Patch.Volume.Revision} | edits {_session?.Edits.Count}\nCells {volume.Grid.Cells} | spacing {volume.Grid.Spacing:F2} m\nMesh chunks {(volume.Patch.VolumeChunks?.Count??0)+(volume.Patch.ShellChunks?.Count??0)}\nTriangles {(volume.Patch.Volume.Indices.Length+volume.Patch.HeightShell.Indices.Length)/3:N0}\nTiles {volume.ResidentTiles} | cache {volume.TileBytes/1048576d:F2} MiB\nMesh reuse {volume.MeshHits}/{volume.MeshHits+volume.MeshMisses} | {volume.MeshCacheBytes/1048576d:F1} MiB\nNative seam {(volume.Native is null?"fallback":"joined")} | CPU {volume.Milliseconds:F0} ms"
        :"No density patch loaded.";
    public string CoordinateDiagnostics=>_session is null?"No active frame.":
        $"Planet frame {_session.World.Planet.PlanetId}\n{_anchor.FaceId} U {_anchor.U:F4} V {_anchor.V:F4}\nAnchor elevation {_anchor.ElevationMeters:F1} m\nFocus {_focus.X:F1}, {_focus.Y:F1}, {_focus.Z:F1} m";
    public string PhysicsDiagnostics=>_session is null?"No active world.":
        $"Gravity {_session.World.Planet.ArchetypeAttributes.Physics.GravityG*9.80665:F2} m/s2\n{(_probe is null?"No gravity probe":_probeStatus)}";
    public int MissingTextures=>_materials?.MissingTextures??0;
    public string MissingTextureNames=>_materials is null?"":string.Join(", ",_materials.MissingTextureNames);
    public void SetWireframe(bool enabled)
    {
        _wireframe=enabled;_terrainWireframe.Apply(_display,enabled);
    }
    public bool WireframeEnabled=>_wireframe;
    public int WireframeMeshCount=>_terrainWireframe.MeshCount;
    public void ShowTrees(bool enabled){_showTrees=enabled;if(_display is not null)SetGroupVisibility(_display,"world-lab-trees",enabled);}
    public void ShowRocks(bool enabled){_showRocks=enabled;if(_display is not null)SetGroupVisibility(_display,"world-lab-rocks",enabled);}
    private static void SetGroupVisibility(Node root,string group,bool enabled)
    {
        if(root is Node3D node&&node.IsInGroup(group))node.Visible=enabled;
        foreach(var child in root.GetChildren())SetGroupVisibility(child,group,enabled);
    }
    public event Action<string>? StatusChanged;
    public bool Busy=>_job is not null||_pendingSurfaceChunks is not null||_landingUploadPending||_pendingSparse is not null;
    public bool ModalLoading=>Busy&&!_flightPrefetch&&!_landingUploadPending&&!_sparseStreamingJob;
    public bool HasWorld=>_session is not null;
    public string WorldSummary => _session is null ? "No world generated." :
        $"{_session.World.Universe.Name} | {_session.World.HomeGalaxy.Name} | {_session.World.HomeSystem.Name}\n"+
        $"{_session.World.Planet.DisplayName} | {_session.World.Planet.RadiusMeters/1000:N0} km radius | seed {_session.Seed}\n"+
        $"{_session.World.HomeSystem.Planets.Count} bodies | generation {_session.World.Planet.GenerationVersion} | "+
        $"{_session.Substances.Catalog.Categories.Count} substance categories (v{_session.Substances.Catalog.ContentVersion})";

    public override void _Ready()
    {
        Stretch=true;FocusMode=FocusModeEnum.All;
        _viewport=new SubViewport {OwnWorld3D=true,Size=new Vector2I(1000,650),
            RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        AddChild(_viewport);
        _scene=new Node3D();_viewport.AddChild(_scene);
        _labEnvironment=new global::Godot.Environment {BackgroundMode=global::Godot.Environment.BGMode.Color,
            BackgroundColor=new Color("#a7c4da"),AmbientLightSource=global::Godot.Environment.AmbientSource.Color,
            AmbientLightColor=new Color("#b9c7cf"),AmbientLightEnergy=.65f};
        _scene.AddChild(new WorldEnvironment {Environment=_labEnvironment});
        _scene.AddChild(new DirectionalLight3D {RotationDegrees=new Vector3(-55,-35,0),
            LightEnergy=1.1f,ShadowEnabled=true});
        _camera=new Camera3D {Near=.05f,Far=18000,Current=true};
        _scene.AddChild(_camera);UpdateCamera();
    }

    public void Generate(int seed,bool showcase=true,double? radiusOverride=null)
    {
        if(!CanGenerate)return;
        var root=Path.Combine(AppContext.BaseDirectory,"WorldEngine","GenerationContent");
        Start("Generating original MineIT world...",token=>
        {
            var session=WorldLaboratorySession.Create(seed,root,radiusOverride,showcase);
            token.ThrowIfCancellationRequested();
            _progress.Report("Finding initial dry surface site");
            var address=LabLandingSite.Find(session,token);
            return new(session,WorldLabBuilds.Surface(session,address,_surfaceResolution,_decorations,token,_windowRadius,progress:_progress),null);
        });
    }

    public void Surface(CubeSphereSurfaceAddress address,int resolution,bool decorations,int? windowRadius=null)
    {
        if(Busy||_session is null||HasShip)return;
        if(HasCharacter&&_actorRebase is null){Publish("Remove character before selecting another surface site.");return;}
        _surfaceResolution=Math.Clamp(resolution,8,64);_decorations=decorations;
        if(windowRadius is int radius)_windowRadius=Math.Clamp(radius,1,3);
        var session=_session;
        var previous=_benchmarkRemaining>0&&!_benchmarkTravel?null:_surface;
        var sparseMode=session.Ledger.UsesSparse(ActivePlanetId);
        var nearest=session.Ledger.NearestEditedSite(ActivePlanetId,address);
        LabPlanetSite? restore=null;
        if(nearest is not null&&!sparseMode)
        {
            var distance=session.Ledger.DistanceToSite(ActivePlanetId,address,nearest);
            if(distance<Math.Max(128,nearest.Extent?.Size??0)){restore=nearest;address=nearest.Anchor;}
            else if(distance<CompatibilitySiteSeparation)
            {Publish("Select the saved excavation site or a distant new location; simultaneous nearby sites require the sparse seam implementation.");return;}
        }
        var requested=address;var site=restore;var snapshot=session.Edits.Snapshot();
        var subdivisions=_surfaceResolution;var decorate=_decorations;var radiusChunks=_windowRadius;var sparseSpacing=_sparseSpacing;
        Start("Sampling surface chunks...",token=>
        {
            var surface=WorldLabBuilds.Surface(session,requested,subdivisions,decorate,token,radiusChunks,previous,_progress);
            var sparse=sparseMode?BodyVolumeSceneBuilder.Build(session,surface,PlanetCoordinates.FromSurface(session.World.Planet.PlanetId,session.World.Planet.RadiusMeters,surface.Anchor),snapshot,_sparseRadius,_sparseBudget,token,_progress,spacing:sparseSpacing):null;
            var volume=site is null?null:WorldLabBuilds.Volume(session,surface.Anchor,site.Cells,site.Spacing,
                null,site.Select(snapshot),token,surface,_progress,site.Extent);
            return new(session,surface,volume,ExpectedRevision:snapshot.Revision,Sparse:sparse);
        });
    }

    public void Excavation(int cells,double spacing)
    {
        if(!CanLoadPatch||_session is null||_surface is null)return;
        if(_session.Ledger.UsesSparse(ActivePlanetId)){QueueSparseBuild(null,SparseFocus(),false);return;}
        if((_volume?.LocalEditIds?.Count??0)>0&&(cells!=_volumeCells||Math.Abs(spacing-_spacing)>1e-9))
        {
            Publish("Reset edits before changing the active patch resolution or extent.");return;
        }
        if(cells!=_volumeCells||Math.Abs(spacing-_spacing)>1e-9){_volume=null;_extent=null;}
        _volumeCells=Math.Clamp(cells,8,64);_spacing=Math.Clamp(spacing,.1,4);
        RebuildVolume();
    }

    public void ResumeExcavation()
    {
        if(!CanLoadPatch||_session is null||_surface is null)return;
        if(_session.Ledger.UsesSparse(ActivePlanetId)){QueueSparseBuild(null,SparseFocus(),false);return;}
        RebuildVolume();
    }

    private bool CurrentVolume=>_session is not null&&_volume is not null&&
        _volume.Patch.Volume.Revision==_session.Edits.Revision;

    public void Edit(EditKind kind,BrushKind shape,Vector3D local,double radius)
    {
        if(!CanEdit)return;
        var frame=_volume?.Grid.Frame??ActorFrame();
        var edit=new Excavation(Guid.NewGuid(),kind,shape,frame.ToWorld(local),
            new Vector3D(radius,radius,radius),BrushBasis.FromFrame(frame));
        ProposeEdits([edit]);
    }

    public void HighlightHybrid(bool enabled)
    {
        _highlightHybrid=enabled;
        if(!Busy&&_mode=="Excavation"&&CurrentVolume)
            Replace(BuildVolumeDisplay(_volume!));
    }

    private Node3D BuildVolumeDisplay(LabVolumeBuild volume)
    {
        var rock=_materials!.Rock;
        var shell=_highlightHybrid?new StandardMaterial3D
        {
            AlbedoColor=new Color("#669c68"),Roughness=.95f,CullMode=BaseMaterial3D.CullModeEnum.Disabled
        }:rock;
        return volume.Native is not null&&_surface is not null
            ?WorldLabMesh.NativeHybrid(_surface,volume,_session!.World.Planet.RadiusMeters,_materials!,shell,_showWater)
            :WorldLabMesh.Hybrid(volume.Patch,rock,shell);
    }

    public void ShowWater(bool enabled)
    {
        _showWater=enabled;
        if(_display is not null)SetWaterVisibility(_display,enabled);
        if(_pendingSurfaceRoot is not null)SetWaterVisibility(_pendingSurfaceRoot,enabled);
    }

    private static void SetWaterVisibility(Node node,bool enabled)
    {
        if(node is Node3D spatial&&node.IsInGroup("world-lab-water"))spatial.Visible=enabled;
        foreach(var child in node.GetChildren())SetWaterVisibility(child,enabled);
    }

    public void DropProbe()
    {
        if(!CanDropProbe||_display is null)return;
        ClearProbe();
        var grid=_volume.Grid;
        var top=grid.Min.Y+grid.Cells*grid.Spacing;
        var radius=(float)Math.Clamp(grid.Spacing*.3,.05,.35);
        _probe=new RigidBody3D {Position=new Vector3(0,(float)top+radius+1,0),GravityScale=0,ContinuousCd=true};
        _probe.AddChild(new CollisionShape3D {Shape=new SphereShape3D {Radius=radius}});
        _probe.AddChild(new MeshInstance3D
        {
            Mesh=new SphereMesh {Radius=radius,Height=radius*2},
            MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color("#ffae31")}
        });
        _display.AddChild(_probe);
        Publish("Gravity probe dropped against the current revision's terrain colliders.");
    }

    private void ClearProbe()
    {
        if(_probe is not null&&GodotObject.IsInstanceValid(_probe))_probe.QueueFree();
        _probe=null;_probeStatus="";
    }

    public override void _PhysicsProcess(double delta)
    {
        StepShip((float)Math.Min(delta,.1));
        if(!FlightActive)StepCharacter((float)Math.Min(delta,.1));
        if(_probe is null||_session is null||_volume is null)return;
        var grid=_volume.Grid;
        if(_probe.Position.Y<grid.Min.Y-100){ClearProbe();Publish("Probe left the bounded patch.");return;}
        var p=_probe.Position;
        var world=grid.Frame.ToWorld(new(p.X,p.Y,p.Z));
        var g=PlanetCoordinates.RadialGravity(world,_session.World.Planet.ArchetypeAttributes.Physics.GravityG*9.80665);
        var local=new Vector3D(Vector3D.Dot(g,grid.Frame.East),Vector3D.Dot(g,grid.Frame.Up),Vector3D.Dot(g,grid.Frame.North));
        _probe.ApplyCentralForce(WorldLabMesh.Render(local)*(float)_probe.Mass);
        _probeStatus=$" | probe Y {p.Y:F2} m, speed {_probe.LinearVelocity.Length():F2} m/s, gravity {g.Length():F2} m/s2";
    }

    public void TestDungeon()
    {
        if(!CanCarve)return;
        ProposeEdits(LabCavePlan.Create(_volume?.Grid.Frame??ActorFrame()));
    }

    public void ResetEdits()
    {
        if(Busy||_session is null||HasCharacter||HasShip)return;
        if(_mode=="Sparse excavation")
            QueueSparseBuild(new TerrainEditSnapshot(checked(_session.Edits.Revision+1),Array.Empty<Excavation>()),SparseFocus(),false);
        else if(_mode=="Excavation")
            RebuildVolume(new TerrainEditSnapshot(checked(_session.Edits.Revision+1),Array.Empty<Excavation>()));
        else { _session.Edits.Reset();_session.Ledger.ForgetEditedSites(ActivePlanetId);_volume=null;_extent=null;Publish("Terrain edits reset."); }
    }

    public void PlanetGlobe()
    {
        if(Busy||_session is null||HasCharacter||HasShip)return;
        var session=_session;
        if(_globeCache is { } cached){Apply(new(session,null,null,cached));return;}
        Start("Sampling all six planet faces...",token=>new(session,null,null,WorldLabGlobe.Build(session,12,token,_progress)));
    }

    private void PickGlobe(Vector2 position)
    {
        var viewSize=_viewport.Size;
        var pixel=new Vector2(position.X*viewSize.X/Math.Max(1,Size.X),position.Y*viewSize.Y/Math.Max(1,Size.Y));
        var origin=_camera.ProjectRayOrigin(pixel);
        var direction=_camera.ProjectRayNormal(pixel).Normalized();
        var b=origin.Dot(direction);
        var c=origin.LengthSquared()-WorldLabGlobe.Radius*WorldLabGlobe.Radius;
        var discriminant=b*b-c;
        if(discriminant<0)return;
        var distance=-b-MathF.Sqrt(discriminant);
        if(distance<0)distance=-b+MathF.Sqrt(discriminant);
        if(distance<0)return;
        var point=origin+direction*distance;
        var address=CubeSphereProjection.FromUnitSphere(new Vector3D(point.X,point.Y,point.Z));
        Surface(address,_surfaceResolution,_decorations);
    }

    public void GalaxyOverview()
    {
        if(Busy||_session is null||HasCharacter||HasShip)return;
        var regions=GalaxyLabCatalogue.Scan(_session);
        _mode="Galaxy catalogue";_focus=Vector3.Zero;_distance=35;
        Replace(WorldLabGalaxy.Create(_session,regions));UpdateCamera();
        Publish($"{_session.World.HomeGalaxy.Name} | {_session.World.HomeGalaxy.GalaxyType} | "+
            $"diameter {_session.World.HomeGalaxy.DiameterLightYears:N0} light years | "+
            $"{regions.Count} catalogue regions, {regions.Sum(r=>r.Systems)} systems. "+
            "Gold marks home. Region coordinates are discrete, not physical star positions.");
    }

    public void SolarSystem()
    {
        if(Busy||_session is null||HasCharacter||HasShip)return;
        _mode="Solar system";_focus=Vector3.Zero;_distance=60;
        Replace(WorldLabSolarSystem.Create(_session.World.HomeSystem));UpdateCamera();
        Publish("Generated star system. Orbit distances scaled; body sizes exaggerated for display.");
    }

    public void Benchmark()=>BeginBenchmark(false);

    public void BenchmarkTravel()=>BeginBenchmark(true);

    private void BeginBenchmark(bool travel)
    {
        if(Busy||_session is null||HasCharacter||HasShip)return;
        if(travel?_mode!="Surface":_mode is not ("Excavation" or "Surface"))return;
        _benchmark=new LabBenchmarkCapture();_benchmarkTravel=travel;
        _benchmarkOrigin=new LocalPlanetFrame(_session.World.Planet.PlanetId,_session.World.Planet.RadiusMeters,_anchor);
        _benchmarkRemaining=5;
        _benchmarkLabel=$"seed {_session.Seed}, generation {_session.World.Planet.GenerationVersion}, {_mode}, {_anchor}, surface {_surfaceResolution}, window radius {_windowRadius}, cells {_volumeCells}, spacing {_spacing}, decorations {_decorations}, revision {_session.Edits.Revision}";
        RunBenchmarkSample();
    }

    private void RunBenchmarkSample()
    {
        if(_mode=="Sparse excavation")QueueSparseBuild(null,SparseFocus(),false);
        else if(_mode=="Excavation")RebuildVolume();
        else
        {
            var address=_anchor;
            if(_benchmarkTravel&&_benchmarkOrigin is { } origin)
            {
                var p=origin.ToWorld(new Vector3D((5-_benchmarkRemaining)*500,0,0));
                address=PlanetCoordinates.ToSurface(p,_session!.World.Planet.RadiusMeters);
            }
            Surface(address,_surfaceResolution,_decorations);
        }
    }

    private void RecordBenchmark(double milliseconds,int chunks=0,int reused=0,long densityBytes=0)
    {
        if(_benchmarkRemaining<=0||_benchmark is null)return;
        _benchmark.Add(new LabBenchmarkStep(_anchor.ToString(),milliseconds,chunks,reused,densityBytes));
        _benchmarkRemaining--;
        if(_benchmarkRemaining>0)
        {
            RunBenchmarkSample();
            return;
        }
        _lastBenchmark=_benchmark.Finish(_benchmarkTravel?"2 km surface route, 5 stations":"Current view rebuild, 5 samples",_benchmarkLabel);
        _benchmark=null;_benchmarkOrigin=null;
        var s=_lastBenchmark.CpuBuild;
        Publish($"Benchmark: {_lastBenchmark.Scenario}\n"+
            $"CPU min {s.Minimum:F1} ms | median {s.Median:F1} ms | p95 {s.P95:F1} ms | max {s.Maximum:F1} ms\n"+
            $"Frame interval p99 {_lastBenchmark.FrameP99:F1} ms | peak managed {_lastBenchmark.PeakManagedBytes/1048576d:F1} MiB | Export available.");
    }

    public void ExportBenchmark()
    {
        if(Busy||_lastBenchmark is null)return;
        try
        {
            var name="world-lab-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json";
            var path=ProjectSettings.GlobalizePath("user://"+name);
            LabBenchmarkCapture.Export(_lastBenchmark,path);
            Publish("Benchmark saved: "+path);
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException)
        {
            Publish("Benchmark export failed: "+error.Message);
        }
    }

    private void ProposeEdits(IReadOnlyList<Excavation> edits)
    {
        try
        {
            if(edits.Any(ActorBlocksAddition))throw new InvalidOperationException("Added material overlaps character.");
            if(edits.Any(ShipBlocksEdit))throw new InvalidOperationException("Edit overlaps the landed ship pad.");
            var candidate=_session!.Edits.Propose(edits);
            if(_sparseVolume is not null||_session.Ledger.UsesSparse(ActivePlanetId)||_volume is null&&_session.Edits.Count==0)
            {QueueSparseBuild(candidate,SparseFocus(),false);return;}
            var frame=_volume?.Grid.Frame??ActorFrame();
            (_extent??ExcavationExtent.Initial(_volumeCells,_spacing)).Include(frame,LocalSnapshot(candidate).Operations);
            RebuildVolume(candidate);
        }
        catch(ArgumentException error){Publish("Edit rejected: "+error.Message);}
        catch(InvalidOperationException error){Publish("Edit rejected: "+error.Message);}
    }

    private void RebuildVolume(TerrainEditSnapshot? candidate=null)
    {
        ClearProbe();
        var session=_session!;
        var expected=session.Edits.Revision;
        var snapshot=LocalSnapshot(candidate??session.Edits.Snapshot());
        var grid=_volume?.Grid;var surface=_surface;var region=_extent;
        Start("Building editable terrain chunks...",token=>new(session,null,
            WorldLabBuilds.Volume(session,_anchor,_volumeCells,_spacing,grid,snapshot,token,surface,_progress,region),
            Candidate:candidate,ExpectedRevision:expected));
    }

    private void Start(string message,Func<CancellationToken,JobResult> work)
    {
        _sparseStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        _surfaceStream.Suspend();
        _jobCancellation=CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        var token=_jobCancellation.Token;
        _progress.Report(message);
        _job=Task.Run(()=>work(token),token);
        Publish(message);
    }

    public void CancelLoading()
    {
        if(_landingUploadPending){CancelLandingUpload();return;}
        if(_pendingSparse is not null){CancelSparseUpload();Publish("Sparse upload cancelled; previous terrain retained.");return;}
        _jobCancellation?.Cancel();
        if(_job is not null)_progress.Report("Cancelling after current sampling step");
        if(_pendingSurfaceChunks is not null)
        {
            _pendingSurfaceRoot?.Free();_pendingSurfaceRoot=null;_pendingSurfaceChunks=null;_pendingSurfaceBuild=null;_pendingSession=null;_pendingMaterials=null;
            _benchmarkRemaining=0;_benchmark=null;_benchmarkOrigin=null;_rebaseFocus=null;_rebaseCamera=null;
            Publish("Surface upload cancelled; previous display retained.");
        }
    }

    public override void _Process(double delta)
    {
        ObserveJourney(delta);
        if(_benchmarkRemaining>0)_benchmark?.ObserveFrame(delta,GC.GetTotalMemory(false));
        if(_job is {IsCompleted:true} completed)
        {
            _job=null;
            var cancelled=_jobCancellation?.IsCancellationRequested==true;
            _jobCancellation?.Dispose();_jobCancellation=null;
            try { var result=completed.GetAwaiter().GetResult();if(cancelled)throw new OperationCanceledException();Apply(result); }
            catch(OperationCanceledException) { _sparseStreamingJob=false;CancelFlightPreparation();_actorRebase=null;_benchmarkRemaining=0;_benchmark=null;_benchmarkOrigin=null;_rebaseFocus=null;_rebaseCamera=null;Publish("Cancelled."); }
            catch(Exception error) { _sparseStreamingJob=false;CancelFlightPreparation();_actorRebase=null;_benchmarkRemaining=0;_benchmark=null;_benchmarkOrigin=null;_rebaseFocus=null;_rebaseCamera=null;GD.PushError(error.ToString());Publish("Lab error: "+error.Message); }
        }
        if(_landingUploadPending) AdvanceLandingUpload();
        if(_pendingSparse is not null) AdvanceSparseUpload();
        if(_pendingSurfaceChunks is not null) UploadNextChunk();
        if(HasFocus()&&(!Busy||_sparseStreamingJob)&&!HasCharacter&&!HasShip) Move((float)Math.Min(delta,.1));
        TickSurfaceStream();TickSparseResidency();TickPlanetPresentation(delta);
        if(_materials is not null&&_materials.GeologicalColours!=_geologicalColours)_materials.SetGeologicalColours(_geologicalColours);
        _statusElapsed+=delta;
        if(_statusElapsed>=.5)
        {
            _statusElapsed=0;
            StatusChanged?.Invoke($"{_last}\nFPS {Engine.GetFramesPerSecond():F0} | managed memory {GC.GetTotalMemory(false)/1048576d:F1} MiB{_probeStatus}");
        }
    }

    private void Apply(JobResult result)
    {
        if(result.GeologySection is { } section)
        {
            if(!ReferenceEquals(result.Session,_session))throw new InvalidOperationException("Stale geology section.");
            GeologySectionReady?.Invoke(section);Publish("Original geological section ready; no terrain changes.");return;
        }
        if(result.Warmup is { } warm)
        {
            _sparseStreamingJob=false;
            if(!ReferenceEquals(_session,result.Session))throw new InvalidOperationException("Stale density warmup.");
            Publish($"Density warmup: {warm.Samples} lattice samples | {warm.Milliseconds:F0} ms | {warm.ComparedSamples} comparisons | max observed error {warm.MaxObservedErrorMetres:F3} m (not a bound).");
            return;
        }
        if(result.FlightPreparation){AcceptFlightPreparation(result);return;}
        if(result.Sparse is not null){ApplySparse(result);return;}
        // Keep the existing session and its display paired until a new surface upload succeeds.
        if(!ReferenceEquals(_session,result.Session)&&result.Surface is null)
            throw new InvalidOperationException("Unexpected session replacement.");
        if(result.Globe is { } globe)
        {
            _globeCache=globe;
            _mode="Planet globe";_focus=Vector3.Zero;_distance=30;
            Replace(WorldLabGlobe.Upload(globe));UpdateCamera();
            Publish($"Planet overview | {globe.Resolution} samples per face axis | {globe.Milliseconds:F1} ms CPU | Left click a location to load terrain.");
        }
        if(result.Surface is not null&&result.Volume is not null)
        {
            ApplyRestoredSite(result);return;
        }
        if(result.Surface is { } surface)
        {
            _pendingSession=result.Session;
            _pendingMaterials=ReferenceEquals(_session,result.Session)?_materials!:new WorldLabMaterials(result.Session.World.Planet.PlanetType);
            _pendingSurfaceRoot=new Node3D();
            _pendingSurfaceBuild=surface;
            _pendingSurfaceChunks=new Queue<LabSurfaceChunk>(surface.Chunks);
            _progress.Report("Uploading surface meshes",0,surface.Chunks.Count);
            _pendingDistance=_mode=="Surface"?_distance:800;
            Publish($"Surface CPU build {surface.Milliseconds:F0} ms; uploading chunks.");
        }
        if(result.Volume is { } volume)
        {
            if(result.ExpectedRevision!=_session!.Edits.Revision||
                volume.Patch.Volume.Revision!=(result.Candidate?.Revision??_session.Edits.Revision))
                throw new InvalidOperationException("Rejected stale terrain build.");
            if(volume.Native is null&&(HasCharacter||HasShip||result.Candidate is not null&&_volume?.Native is not null))
                throw new InvalidOperationException("Edit rejected: native transition no longer joins. "+volume.SeamFailure);
            var next=BuildVolumeDisplay(volume);
            Replace(next,result.Candidate is { } candidate ? () => _session.Edits.Publish(candidate,result.ExpectedRevision) : null);
            _extent=volume.Extent;_volume=volume;_mode="Excavation";
            if(_session.Edits.Count==0)_session.Ledger.ForgetEditedSites(ActivePlanetId);
            RememberPlanetSite();MarkJourney("Excavation revision published");_focus=Vector3.Zero;
            if(_distance>_volumeCells*_spacing*3)_distance=(float)(_volumeCells*_spacing*1.7);
            UpdateCamera();
            Publish($"Hybrid lab patch | {volume.Patch.Volume.Indices.Length/3:N0} volume triangles | {volume.Patch.HeightShell.Indices.Length/3:N0} shell triangles | revision {volume.Patch.Volume.Revision}\n"+
                $"{volume.Milliseconds:F1} ms CPU | {volume.Grid.BaseBytes/1048576d:F2} MiB base density | {volume.Patch.PromotedColumns} promoted outer columns | {volume.ResidentTiles} cached tiles ({volume.TileBytes/1048576d:F2} MiB)\n"+
                volume.Geology+"\n"+(volume.Native is not null?"Native terrain clipped and joined with a boundary strip.":
                    "Isolated patch: "+(volume.SeamFailure??"No native surface available.")));
            RecordBenchmark(volume.Milliseconds,densityBytes:volume.Grid.BaseBytes+volume.TileBytes);
        }
    }

    private void UploadNextChunk()
    {
        try
        {
            var surface=_pendingSurfaceBuild!;
            if(_pendingSurfaceChunks!.TryDequeue(out var chunk))
            {
                var radius=_pendingSession!.World.Planet.RadiusMeters;
                var frame=SurfaceTangentFrame.Create(surface.Anchor,radius);
                _pendingSurfaceRoot!.AddChild(WorldLabMesh.SurfaceChunk(chunk,frame,radius,_pendingMaterials!,_showWater));
                _progress.Report("Uploading surface meshes",surface.Chunks.Count-_pendingSurfaceChunks.Count,surface.Chunks.Count);
                return;
            }
            var root=_pendingSurfaceRoot!;_pendingSurfaceRoot=null;
            Replace(root);
            if(!ReferenceEquals(_session,_pendingSession)){ClearShip();RemoveCharacter();_globeCache=null;_lastBenchmark=null;}
            _session=_pendingSession;_materials=_pendingMaterials;_pendingSession=null;_pendingMaterials=null;
            _pendingSurfaceChunks=null;_pendingSurfaceRoot=null;_pendingSurfaceBuild=null;
            _surface=surface;_anchor=surface.Anchor;_volume=null;_sparseVolume=null;_extent=null;_mode="Surface";_focus=Vector3.Zero;
            _distance=_pendingDistance;
            AdoptSurfaceStream();RememberPlanetSite();
            RestoreRebasedCamera();
            RestoreCharacterFrame();UpdateCamera();MarkJourney("Surface published");
            var stats=surface.Diagnostics;
            Publish($"{surface.Chunks.Count} surface chunks ({surface.ReusedChunks} CPU reused) | {surface.Chunks.Sum(c=>c.Mesh.Indices.Length/3):N0} terrain triangles\n"+
                $"Elevation {stats.MinHeight:F1} to {stats.MaxHeight:F1} m (relief {stats.MaxHeight-stats.MinHeight:F1} m) | wet samples {stats.WetPercent:F0}% | max water depth {stats.MaxWaterDepth:F1} m\n"+
                $"Trees {stats.Trees:N0} | rocks {stats.Rocks:N0} | {_materials!.MissingTextures} missing source textures | {surface.Milliseconds:F0} ms CPU");
            RecordBenchmark(surface.Milliseconds,surface.Chunks.Count,surface.ReusedChunks);
        }
        catch(Exception error)
        {
            _pendingSurfaceRoot?.Free();_pendingSurfaceRoot=null;_pendingSurfaceBuild=null;_pendingSurfaceChunks=null;_pendingSession=null;_pendingMaterials=null;
            _benchmarkRemaining=0;_benchmark=null;_benchmarkOrigin=null;_rebaseFocus=null;_rebaseCamera=null;
            GD.PushError(error.ToString());Publish("Surface upload failed: "+error.Message);
        }
    }

    private void Replace(Node3D next,Action? commit=null)
    {
        // Install and configure the replacement before committing the edit or
        // releasing the previous scene. Failed staging leaves the old view intact.
        var staged=new LabTerrainWireframe();
        try
        {
            _scene.AddChild(next);
            SetGroupVisibility(next,"world-lab-water",_showWater);
            SetGroupVisibility(next,"world-lab-trees",_showTrees);
            SetGroupVisibility(next,"world-lab-rocks",_showRocks);
            if(_wireframe)staged.Apply(next,true);
            commit?.Invoke();
        }
        catch
        {
            staged.Clear();
            if(next.GetParent()==_scene)_scene.RemoveChild(next);
            next.QueueFree();
            throw;
        }
        _surfaceStream.Detach();ClearProbe();_terrainWireframe.Clear();
        if(_display is not null){_scene.RemoveChild(_display);_display.QueueFree();}
        _display=next;_terrainWireframe=staged;
    }

    public override void _GuiInput(InputEvent e)
    {
        if(ActorInput(e)){AcceptEvent();return;}
        if(FlightActive){if(ShipCameraInput(e))AcceptEvent();return;}
        if(_rebaseFocus.HasValue||_benchmarkRemaining>0){_orbit=false;return;}
        if(e is InputEventMouseButton b)
        {
            if(!Busy&&_mode=="Planet globe"&&b.Pressed&&b.ButtonIndex==MouseButton.Left)
            {
                PickGlobe(b.Position);AcceptEvent();return;
            }
            if(b.ButtonIndex==MouseButton.Right){_orbit=b.Pressed;if(b.Pressed)GrabFocus();AcceptEvent();}
            if(b.Pressed&&b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                _distance=Math.Clamp(_distance*(b.ButtonIndex==MouseButton.WheelUp?.82f:1.22f),.5f,6000);
                UpdateCamera();AcceptEvent();
            }
        }
        if(e is InputEventMouseMotion m&&_orbit)
        {
            _yaw-=m.Relative.X*.008f;_pitch=Math.Clamp(_pitch+m.Relative.Y*.008f,-1.45f,1.45f);
            UpdateCamera();AcceptEvent();
        }
    }

    private void Move(float delta)
    {
        float x=(Input.IsPhysicalKeyPressed(Key.D)?1:0)-(Input.IsPhysicalKeyPressed(Key.A)?1:0);
        float z=(Input.IsPhysicalKeyPressed(Key.S)?1:0)-(Input.IsPhysicalKeyPressed(Key.W)?1:0);
        float y=(Input.IsPhysicalKeyPressed(Key.E)?1:0)-(Input.IsPhysicalKeyPressed(Key.Q)?1:0);
        if(x==0&&y==0&&z==0){_streamIntent=Vector3.Zero;return;}
        var speed=Math.Clamp(_distance*.6f,2,500);
        var right=new Vector3(MathF.Cos(_yaw),0,-MathF.Sin(_yaw));
        var back=new Vector3(MathF.Sin(_yaw),0,MathF.Cos(_yaw));
        _streamIntent=(right*x+back*z+Vector3.Up*y)*speed;
        if(CanStepSurface(_focus+_streamIntent*delta))_focus+=_streamIntent*delta;
        UpdateCamera();
        if(!_streamEnabled&&_mode=="Surface"&&_session is not null&&new Vector2(_focus.X,_focus.Z).Length()>500)
        {
            var radius=_session.World.Planet.RadiusMeters;
            var frame=new LocalPlanetFrame(_session.World.Planet.PlanetId,radius,_anchor);
            var p=frame.ToWorld(new Vector3D(_focus.X,0,_focus.Z));
            _rebaseFocus=frame.ToWorld(new Vector3D(_focus.X,_focus.Y,_focus.Z));
            var camera=_camera.Position;
            _rebaseCamera=frame.ToWorld(new Vector3D(camera.X,camera.Y,camera.Z));
            Surface(PlanetCoordinates.ToSurface(p,radius),_surfaceResolution,_decorations);
        }
    }

    private void RestoreRebasedCamera()
    {
        if(_rebaseFocus is not { } focus||_rebaseCamera is not { } camera)return;
        _rebaseFocus=null;_rebaseCamera=null;
        var frame=new LocalPlanetFrame(_session!.World.Planet.PlanetId,_session.World.Planet.RadiusMeters,_anchor);
        _focus=WorldLabMesh.Render(frame.ToLocal(focus));
        var offset=WorldLabMesh.Render(frame.ToLocal(camera))-_focus;
        _distance=Math.Max(.5f,offset.Length());
        _yaw=MathF.Atan2(offset.X,offset.Z);
        _pitch=MathF.Asin(Math.Clamp(offset.Y/_distance,-1f,1f));
    }

    private void UpdateCamera()
    {
        if(HasCharacter){UpdateActorCamera();return;}
        if(FlightActive){PresentShip();return;}
        _camera.Position=_focus+new Vector3(MathF.Sin(_yaw)*MathF.Cos(_pitch),MathF.Sin(_pitch),
            MathF.Cos(_yaw)*MathF.Cos(_pitch))*_distance;
        _camera.LookAt(_focus,Vector3.Up);
    }

    private void Publish(string text){_last=text;StatusChanged?.Invoke(text);}
    public override void _ExitTree()
    {
        CancelSparseUpload();_landingParts?.Dispose();
        _surfaceStream.Dispose();
        _lifetime.Cancel();
        _jobCancellation?.Cancel();
        _pendingSurfaceRoot?.Free();_landingRoot?.Free();_pendingSession=null;_pendingMaterials=null;
        if(_job is { } task)_=task.ContinueWith(t=>{_ = t.Exception;_jobCancellation?.Dispose();_lifetime.Dispose();},TaskScheduler.Default);
        else _lifetime.Dispose();
    }
}
