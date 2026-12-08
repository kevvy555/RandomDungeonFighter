using Godot;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.Godot.GraphicsEngine.World.Coordinates;
using WorldEngine.Generation;
using WorldEngine.Motion;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private LabFlight? _flight;
    private Node3D? _ship;
    private LabSpaceView? _space;
    private JobResult? _preparedLanding;
    private bool _requestShip,_requestDisembark,_landingInstalled,_landingUploadPending,_flightPrefetch;
    private Node3D? _landingRoot;
    private WorldLabMaterials? _landingMaterials;
    private int _landingChunk;
    private bool _landingUploadReady;
    private IEnumerator<Node3D>? _landingParts;
    private double _cruiseRate=1,_cruiseDial=1,_actualCruiseRate;
    private bool _hyperdrive;
    public void SetCruiseDial(double value)=>_cruiseDial=Math.Clamp(value,.25,4);
    public void SetHyperdrive(bool enabled)=>_hyperdrive=enabled;
    private float _shipYaw=.65f,_shipPitch=.35f,_shipDistance=11;
    private bool _shipOrbit;
    private const double SpaceHeight=100_000;
    private const float ShipClearance=.85f;

    public bool HasShip=>_flight is not null;
    public bool FlightActive=>_flight is not null&&_flight.Phase!=LabFlightPhase.Landed;
    public bool CanRemoveShip=>!Busy&&_flight?.Phase==LabFlightPhase.Landed;
    public void RemoveLandedShip(){if(CanRemoveShip){ClearShip();Publish("Landed ship removed from lab.");}}
    public string FlightPhase=>_flight?.Phase.ToString()??"None";
    public double FlightEpoch=>_flight?.Epoch??_session?.Ledger.Epoch??0;
    public bool CanOverview=>!Busy&&HasWorld&&!HasCharacter&&!HasShip;
    public bool CanGenerate=>!Busy&&!FlightActive;
    public bool CanSpawnShip=>!Busy&&_character is not null&&_character.IsOnFloor()&&!HasShip;
    public bool CanBoard=>!Busy&&_flight?.Phase==LabFlightPhase.Landed&&_character is not null;
    public bool CanLaunch=>!Busy&&_flight?.Phase==LabFlightPhase.Boarded;
    public bool CanDisembark=>CanLaunch;
    public bool CanCruise=>!Busy&&_flight?.Phase==LabFlightPhase.Space;
    public bool CanAbortCruise=>_flight is not null&&(_flightPrefetch||_landingUploadPending||_flight.Phase is LabFlightPhase.Cruise or LabFlightPhase.Approach);
    public string ActivePlanetId=>_session?.World.Planet.PlanetId??"";
    public IReadOnlyList<(string Id,string Name)> FlightDestinations=>_session?.Destinations
        .Select(p=>(p.PlanetId,p.DisplayName)).ToArray()??[];
    public string FlightDiagnostics=>_flight is null?"No ship":
        $"{_flight.Phase} | {_flight.Motion.Velocity.Length():N1} m/s\nFrame {_flight.Motion.Position.FrameId}\n"+
        $"Epoch {_flight.Epoch:N0} s | leg {_flight.Progress:P0}\n"+
        (_flight.Phase==LabFlightPhase.Cruise?$"Cruise dial {_cruiseDial:F2}x | hyperdrive {(_hyperdrive?(_flight.Progress<.70?"engaged":_flight.Progress<.90?"tapering":"approach") :"off")} | time {_actualCruiseRate:N1}x\n":"")+
        $"Visited {_session?.Ledger.Visited??0} | retained edits {_session?.Ledger.RetainedEdits??0}\n"+
        $"Altitude {(FlightAltitude is double altitude?$"{altitude:N0} m":"system frame")}" +
        (DestinationRangeKm is double range?$"\nDestination range {range:N0} km":""); 
    public double? FlightAltitude=>_flight is not null&&_flight.Motion.Position.FrameId==ActivePlanetId&&_session is not null
        ?_flight.Motion.Position.ToMetres().Length()-_session.World.Planet.RadiusMeters:null;

    private double? DestinationRangeKm
    {
        get
        {
            if(_flight?.DestinationId is null||_visualDestination is not { } destination)return null;
            var p=destination.Frames.Convert(_flight.Motion,destination.World.Planet.PlanetId,_flight.Epoch).Position;
            return Math.Max(0,p.ToMetres().Length()-destination.World.Planet.RadiusMeters)/1000;
        }
    }

    private bool ShipCameraInput(InputEvent e)
    {
        if(!FlightActive)return false;
        if(e is InputEventMouseButton b)
        {
            if(b.Pressed)GrabFocus();
            if(b.ButtonIndex==MouseButton.Right){_shipOrbit=b.Pressed;return true;}
            if(b.Pressed&&b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                _shipDistance=Math.Clamp(_shipDistance*(b.ButtonIndex==MouseButton.WheelUp?.82f:1.22f),3,100);
                PresentShip();return true;
            }
        }
        if(e is InputEventMouseMotion m&&_shipOrbit)
        {
            _shipYaw-=m.Relative.X*.008f;_shipPitch=Math.Clamp(_shipPitch+m.Relative.Y*.008f,-1.4f,1.4f);
            PresentShip();return true;
        }
        return false;
    }

    public void SpawnShip(){if(CanSpawnShip)_requestShip=true;}
    public void BoardShip()
    {
        if(!CanBoard)return;
        try
        {
            _flight!.Board(ActorFrame().ToWorld(Physical(_character!.Position)));
            RemoveCharacter();GrabFocus();PresentShip();Publish("Boarded ship. Take off or disembark.");
        }
        catch(InvalidOperationException e){Publish("Boarding refused: "+e.Message);}
    }
    public void DisembarkShip(){if(CanDisembark)_requestDisembark=true;}
    public void LaunchShip()
    {
        if(!CanLaunch&&!ManualFlight||Busy)return;
        RememberPlanetSite();
        if(ManualFlight)_flight!.LeaveAtmosphere();else _flight!.Launch();MarkJourney("Takeoff");GrabFocus();Publish("Ascending under radial gravity. WASD steers; altitude and time are physical.");
    }
    public void AbortCruise()
    {
        if(!CanAbortCruise)return;
        if(_landingUploadPending){CancelLandingUpload();return;}
        if(_flightPrefetch){_jobCancellation?.Cancel();CancelFlightPreparation();}
        else if(_flight!.Phase is LabFlightPhase.Cruise or LabFlightPhase.Approach)_flight.AbortCruise();
        _preparedLanding=null;Publish("Cruise aborted; manual space flight.");
    }
    private void RememberPlanetSite()
    {
        if(_session is null)return;
        _session.Ledger.Remember(ActivePlanetId,new(_anchor,_volumeCells,_spacing,_extent,_sparseVolume is not null?SparseLocalIds():_volume?.LocalEditIds));
    }

    private bool ShipBlocksEdit(WorldEngine.Terrain.Excavation edit)
    {
        if(_flight?.Phase!=LabFlightPhase.Landed||_flight.Motion.Position.FrameId!=edit.Centre.FrameId)return false;
        return edit.Distance(_flight.Motion.Position)<2.5;
    }
    private bool DryGround(Vector3 point)
    {
        var address=PlanetCoordinates.ToSurface(ActorFrame().ToWorld(Physical(point)),_session!.World.Planet.RadiusMeters);
        var sample=_session.Surface.Sample(new MineIT.WorldGeneration.Terrain.Sampling.SurfaceSampleRequest(ActivePlanetId,address));
        return sample.WaterDepthMeters<=.01;
    }
    private bool TryPad(float x,float z,out Vector3 centre)
    {
        centre=default;
        if(!TryGround(x,z,out var ground)||!DryGround(ground))return false;
        float high=ground.Y;
        foreach(var offset in new Vector2[]{new(-1.3f,-1.8f),new(-1.3f,1.8f),new(1.3f,-1.8f),new(1.3f,1.8f)})
        {
            if(!TryGround(x+offset.X,z+offset.Y,out var corner)||Math.Abs(corner.Y-ground.Y)>.6f||!DryGround(corner))return false;
            high=Math.Max(high,corner.Y);
        }
        centre=new(x,high+ShipClearance,z);
        var query=new PhysicsShapeQueryParameters3D {Shape=new BoxShape3D {Size=new(2.6f,1.4f,3.6f)},
            Transform=new Transform3D(Basis.Identity,centre),CollisionMask=1};
        return _scene.GetWorld3D().DirectSpaceState.IntersectShape(query,1).Count==0;
    }

    private void FinishShipSpawn()
    {
        _requestShip=false;if(!CanSpawnShip)return;
        var p=_character!.Position;
        foreach(var off in new Vector2[]{new(3.5f,0),new(-3.5f,0),new(0,3.5f),new(0,-3.5f)})
        {
            if(!TryPad(p.X+off.X,p.Z+off.Y,out var centre))continue;
            var frame=ActorFrame();
            _flight=new(_session!.Frames,_session.World.HomeSystem.StarSystemId,frame.ToWorld(Physical(centre)),
                _session.World.Planet.ArchetypeAttributes.Physics.GravityG*9.80665,_session.Ledger.Epoch);
            _ship=LabSpaceView.CreateShip();_scene.AddChild(_ship);_ship.Position=centre;
            Publish("Ship deployed nearby. Approach and board within 5 metres.");return;
        }
        Publish("Lab error: No clear nearby ship pad. Move to level terrain.");
    }

    private void FinishDisembark()
    {
        _requestDisembark=false;if(!CanDisembark)return;
        var local=WorldLabMesh.Render(ActorFrame().ToLocal(_flight!.Motion.Position));
        foreach(var off in new Vector2[]{new(3.5f,0),new(-3.5f,0),new(0,3.5f),new(0,-3.5f)})
        {
            if(!TryGround(local.X+off.X,local.Z+off.Y,out var ground)||!DryGround(ground))continue;
            var centre=ground+Vector3.Up*(LabCharacter.Height/2+.12f);
            if(!CapsuleClear(centre))continue;
            _flight.Disembark();_character=new LabCharacter {Position=centre};_scene.AddChild(_character);
            _lookYaw=0;_lookPitch=0;GrabFocus();UpdateActorCamera();Publish("Disembarked on "+_session!.World.Planet.DisplayName);return;
        }
        Publish("Lab error: No clear disembarkation point.");
    }

    public void TravelTo(string planetId)
    {
        if(!CanCruise||_session is null)return;
        var source=_session;_flightPrefetch=true;
        Start("Selecting destination approach...",token=>
        {
            var next=source.Visit(planetId);token.ThrowIfCancellationRequested();
            var anchor=LabLandingSite.Find(next,token);
            return new(next,null,null,FlightPreparation:true,FlightSite:anchor);
        });
    }

    private void AcceptFlightPreparation(JobResult result)
    {
        if(!_flightPrefetch||_flight is null)throw new InvalidOperationException("Flight preparation is stale.");
        if(result.FlightSite is { } site)
        {
            if(_flight.Phase!=LabFlightPhase.Space)throw new InvalidOperationException("Cannot begin cruise in current phase.");
            BeginGuidance(result.Session,site);
            QueueDestinationTerrain(result.Session,site);
            return;
        }
        if(result.Surface is null||_flight.DestinationId!=result.Session.World.Planet.PlanetId||
            _flight.Phase is not (LabFlightPhase.Cruise or LabFlightPhase.Approach))
            throw new InvalidOperationException("Destination result is stale.");
        _preparedLanding=result;_flightPrefetch=false;QueueLandingUpload();
        Publish("Destination terrain CPU build ready; continuing guidance.");
    }

    private void BeginGuidance(WorldLaboratorySession next,MineIT.WorldGeneration.Coordinates.CubeSphere.CubeSphereSurfaceAddress site)
    {
        _visualDestination=next;
        var planet=next.World.Planet;
        var address=site with {ElevationMeters=site.ElevationMeters+SpaceHeight};
        var approach=PlanetCoordinates.FromSurface(planet.PlanetId,planet.RadiusMeters,address);
        var target=next.Frames.Convert(new(approach,default),next.World.HomeSystem.StarSystemId,_flight!.Epoch);
        var approachDirection=target.Position.RelativeTo(_flight.Motion.Position);
        var distance=approachDirection.Length();
        if(distance>1)
        {
            // Start the chase view behind the ship, looking toward its destination.
            // The player remains free to orbit immediately afterwards.
            var behind=WorldLabMesh.Render(approachDirection*(-1/distance));
            _shipYaw=MathF.Atan2(behind.X,behind.Z);
            _shipPitch=Math.Clamp(MathF.Asin(Math.Clamp(behind.Y,-1f,1f)),-1.4f,1.4f);
        }
        var duration=Math.Max(300,distance/1_000_000);
        _flight.BeginCruise(approach,duration);_cruiseRate=duration/45;
        _landingInstalled=false;MarkJourney("Cruise started");
        Publish($"Cruise to {planet.DisplayName}; initial range {distance/1000:N0} km. Destination streaming during flight.");
    }

    private void QueueDestinationTerrain(WorldLaboratorySession next,MineIT.WorldGeneration.Coordinates.CubeSphere.CubeSphereSurfaceAddress anchor)
    {
        var site=next.Ledger.Site(next.World.Planet.PlanetId);
        var sparseRadius=_sparseRadius;var sparseBudget=_sparseBudget;var spacing=_sparseSpacing;
        var resolution=_surfaceResolution;var decorations=_decorations;var radius=_windowRadius;
        Start("Streaming destination terrain...",token=>
        {
            var surface=WorldLabBuilds.Surface(next,anchor,resolution,decorations,token,radius,progress:_progress);
            LabVolumeBuild? volume=null;
            var sparse=next.Ledger.UsesSparse(next.World.Planet.PlanetId)?BodyVolumeSceneBuilder.Build(next,surface,
                PlanetCoordinates.FromSurface(next.World.Planet.PlanetId,next.World.Planet.RadiusMeters,surface.Anchor),next.Edits.Snapshot(),sparseRadius,sparseBudget,token,_progress,spacing:spacing):null;
            if(sparse is null&&site?.HasEdits==true)
            {
                volume=WorldLabBuilds.Volume(next,surface.Anchor,site.Cells,site.Spacing,null,site.Select(next.Edits.Snapshot()),
                    token,surface,_progress,site.Extent);
                if(volume.Native is null)throw new InvalidOperationException("Cannot restore native excavation: "+volume.SeamFailure);
            }
            return new(next,surface,volume,FlightPreparation:true,Sparse:sparse);
        });
    }

    private void CancelFlightPreparation()
    {
        if(!_flightPrefetch)return;
        _flightPrefetch=false;_preparedLanding=null;_visualDestination=null;
        if(_flight?.Phase is LabFlightPhase.Cruise or LabFlightPhase.Approach)_flight.AbortCruise();
    }

    private void QueueLandingUpload()
    {
        if(_preparedLanding?.Surface is null)throw new InvalidOperationException("Destination build missing.");
        _landingUploadPending=true;_landingUploadReady=false;_landingChunk=0;
        _progress.Report("Preparing destination graphics");
    }

    private void AdvanceLandingUpload()
    {
        try
        {
            if(_preparedLanding is not {Surface:{ } surface} result)throw new InvalidOperationException("Destination build missing.");
            var next=result.Session;var volume=result.Volume;var sparse=result.Sparse;
            if(_landingMaterials is null)
            {
                _landingMaterials=new WorldLabMaterials(next.World.Planet.PlanetType);
                _progress.Report(volume is null&&sparse is null?"Uploading destination chunks":"Uploading restored excavation",0,volume is null&&sparse is null?surface.Chunks.Count:0);
                return;
            }
            if(!_landingUploadReady)
            {
            if(sparse is not null)
            {
                _landingRoot??=new Node3D();
                _landingParts??=WorldLabMesh.SparseParts(sparse,next.World.Planet.PlanetId,next.World.Planet.RadiusMeters,_landingMaterials,_showWater).GetEnumerator();
                if(_landingParts.MoveNext())
                {
                    _landingRoot.AddChild(_landingParts.Current);
                    _progress.Report("Staging destination sparse meshes",++_landingChunk,sparse.Chunks.Count+surface.Chunks.Count);
                    return;
                }
                _landingParts.Dispose();_landingParts=null;
            }
            else if(volume is not null)
                _landingRoot=WorldLabMesh.NativeHybrid(surface,volume,next.World.Planet.RadiusMeters,_landingMaterials,_landingMaterials.Rock,_showWater);
            else
            {
                _landingRoot??=new Node3D();
                if(_landingChunk<surface.Chunks.Count)
                {
                    var frame=SurfaceTangentFrame.Create(surface.Anchor,next.World.Planet.RadiusMeters);
                    _landingRoot.AddChild(WorldLabMesh.SurfaceChunk(surface.Chunks[_landingChunk++],frame,next.World.Planet.RadiusMeters,_landingMaterials,_showWater));
                    _progress.Report("Uploading destination chunks",_landingChunk,surface.Chunks.Count);
                    return;
                }
            }
            _landingUploadReady=true;
            }
            if(_flight?.Phase!=LabFlightPhase.Approach)return;
            var root=_landingRoot!;_landingRoot=null;Replace(root);
            _session=next;_surface=surface;_volume=volume;_sparseVolume=sparse;_materials=_landingMaterials;_anchor=surface.Anchor;
            _extent=volume?.Extent;_globeCache=null;_lastBenchmark=null;
            if(next.Ledger.Site(ActivePlanetId) is { } site){_volumeCells=site.Cells;_spacing=site.Spacing;}
            _mode=sparse is not null?"Sparse excavation":volume is null?"Surface":"Excavation";if(volume is null&&sparse is null)AdoptSurfaceStream();_landingInstalled=true;
            _landingUploadPending=false;_landingUploadReady=false;_landingMaterials=null;_preparedLanding=null;_visualDestination=null;
            Publish("Destination terrain installed. Checking landing clearance.");
        }
        catch(Exception error)
        {
            CancelLandingUpload();GD.PushError(error.ToString());Publish("Lab error: Destination upload failed: "+error.Message);
        }
    }

    private void CancelLandingUpload()
    {
        _landingParts?.Dispose();_landingParts=null;
        _landingRoot?.Free();_landingRoot=null;_landingMaterials=null;_landingUploadPending=false;
        _preparedLanding=null;_landingInstalled=false;
        _landingUploadReady=false;_visualDestination=null;
        if(_flight?.Phase is LabFlightPhase.Cruise or LabFlightPhase.Approach)_flight.AbortCruise();
        Publish("Destination loading cancelled; manual space flight retained.");
    }

    private void BeginSafeDescent()
    {
        var positions=new Vector2[]{new(8,0),new(-8,0),new(0,8),new(0,-8),new(18,18),new(-18,-18),new(0,0)};
        foreach(var p in positions)
        {
            if(!TryPad(p.X,p.Y,out var centre))continue;
            _flight!.BeginDescent(ActorFrame().ToWorld(Physical(centre)),120);
            Publish("Landing pad checked; descending.");return;
        }
        _flight!.AbortCruise();_landingInstalled=false;ReleaseSurfaceForFlight();
        Publish("Lab error: No safe native landing pad. Returned to manual space flight.");
    }

    private void StepShip(float delta)
    {
        if(Busy&&!_flightPrefetch&&!_landingUploadPending)return;
        if(_requestShip)FinishShipSpawn();
        if(_requestDisembark)FinishDisembark();
        if(_flight is null)return;
        try
        {
            switch(_flight.Phase)
            {
                case LabFlightPhase.Atmospheric:
                    StepAtmospheric(delta);break;
                case LabFlightPhase.Ascent:
                    var frame=ActorFrame();
                    var altitude=_flight.Motion.Position.ToMetres().Length()-_session!.World.Planet.RadiusMeters;
                    var steer=altitude>100?frame.East*Axis(Key.D,Key.A)+frame.North*Axis(Key.S,Key.W):default;
                    _flight.Ascend(delta*8,_session.World.Planet.RadiusMeters+_anchor.ElevationMeters+SpaceHeight,steer);
                    if(_flight.Phase==LabFlightPhase.Space){ReleaseSurfaceForFlight();MarkJourney("System frame entered");Publish("In space. Choose destination and engage cruise.");}
                    break;
                case LabFlightPhase.Space:
                    var direction=Physical(new Vector3(Axis(Key.D,Key.A),Axis(Key.E,Key.Q),Axis(Key.S,Key.W)));
                    _flight.Steer(direction*1000,delta*100);break;
                case LabFlightPhase.Cruise:
                    // Slow the final approach if the worker has not finished,
                    // but never stop physical simulation during terrain preparation.
                    var rate=LabFlight.CruiseTimeRate(_cruiseRate,_cruiseDial,_hyperdrive,_flight.Progress,
                        _flightPrefetch||_landingUploadPending&&!_landingUploadReady);
                    _actualCruiseRate=LimitApproachRate(rate);
                    _flight.AdvanceCruise(delta*_actualCruiseRate);
                    if(_flight.Phase==LabFlightPhase.Approach)
                    {
                        _progress.Report("Uploading destination terrain");
                        Publish("Arrived at destination approach.");
                    }
                    break;
                case LabFlightPhase.Approach:
                    if(_landingInstalled)BeginSafeDescent();
                    else if(_preparedLanding is not null&&!_landingUploadPending)QueueLandingUpload();
                    else _flight.HoldApproach(delta*10);
                    break;
                case LabFlightPhase.Descent:
                    _flight.AdvanceGuided(delta*4);
                    if(_flight.Phase==LabFlightPhase.Boarded)
                    {
                        _flight.SetSurfaceGravity(_session!.World.Planet.ArchetypeAttributes.Physics.GravityG*9.80665);
                        _landingInstalled=false;RememberPlanetSite();MarkJourney("Landed");Publish("Landed. Disembark to explore or excavate.");
                    }
                    break;
            }
            _session?.Ledger.RememberEpoch(_flight.Epoch);
            PresentShip();
        }
        catch(Exception e)
        {
            if(_flight.Phase is LabFlightPhase.Cruise or LabFlightPhase.Approach or LabFlightPhase.Descent)
            {_flight.AbortCruise();ReleaseSurfaceForFlight();}
            _jobCancellation?.Cancel();_flightPrefetch=false;_preparedLanding=null;_landingInstalled=false;
            GD.PushError(e.ToString());Publish("Lab error: Flight failed: "+e.Message);
        }
    }
    private double LimitApproachRate(double requested)
    {
        if(_visualDestination is not { } destination||_flight is null)return requested;
        var motion=destination.Frames.Convert(_flight.Motion,destination.World.Planet.PlanetId,_flight.Epoch);
        var p=motion.Position.ToMetres();var distance=p.Length();
        var radius=destination.World.Planet.RadiusMeters;
        if(distance<1||distance>radius*20)return requested;
        var closing=-Vector3D.Dot(p*(1/distance),motion.Velocity);
        if(closing<=1)return requested;
        // Cap apparent radial closure per real second in the visible approach.
        // This changes time acceleration only; canonical trajectory and frame
        // conversion remain authoritative.
        double allowed=Math.Max(radius*.02,Math.Max(0,distance-radius)*.2);
        return Math.Min(requested,Math.Max(.01,allowed/closing));
    }
    private float Axis(Key positive,Key negative)=>HasFocus()?((Input.IsPhysicalKeyPressed(positive)?1:0)-(Input.IsPhysicalKeyPressed(negative)?1:0)):0;

    private void ReleaseSurfaceForFlight()
    {
        _surfaceStream.Detach();_terrainWireframe.Clear();
        if(_display is not null){_scene.RemoveChild(_display);_display.QueueFree();_display=null;}
        _surface=null;_volume=null;_sparseVolume=null;_extent=null;_globeCache=null;_mode="Space";
        _session!.DensityTiles.Clear();_session.MeshTiles.Clear();_session.BodyMeshes.Clear();
    }

    private void PresentShip()
    {
        if(_flight is null||_ship is null)return;
        if(_flight.Phase==LabFlightPhase.Landed&&HasCharacter)return;
        bool planetary=_flight.Motion.Position.FrameId==ActivePlanetId&&_surface is not null;
        var local=planetary?WorldLabMesh.Render(ActorFrame().ToLocal(_flight.Motion.Position)):Vector3.Zero;
        bool near=planetary&&local.Length()<12000;_localFlightView=near;
        if(_display is not null)_display.Visible=near;

        if(near)
        {
            if(_space is not null)_space.Visible=false;
            _ship.Position=local;PositionShipCamera(local);return;
        }
        if(_space is null){_space=new LabSpaceView();_scene.AddChild(_space);}
        _space.Visible=true;_space.Refresh(_session!,_flight,(_visualDestination??_session!).World.Planet.PlanetId);
        _ship.Position=Vector3.Zero;
        PositionShipCamera(Vector3.Zero);
    }
    private void PositionShipCamera(Vector3 target)
    {
        var offset=new Vector3(MathF.Sin(_shipYaw)*MathF.Cos(_shipPitch),MathF.Sin(_shipPitch),
            MathF.Cos(_shipYaw)*MathF.Cos(_shipPitch))*_shipDistance;
        _camera.Position=target+offset;_camera.LookAt(target,Vector3.Up);
    }
    private void ClearShip()
    {
        if(_labEnvironment is not null)_labEnvironment.BackgroundColor=new Color("#a7c4da");
        if(_ship is not null){_scene.RemoveChild(_ship);_ship.QueueFree();_ship=null;}
        if(_space is not null){_scene.RemoveChild(_space);_space.QueueFree();_space=null;}
        _landingParts?.Dispose();_landingParts=null;
        _landingRoot?.Free();_landingRoot=null;_landingMaterials=null;_landingUploadPending=false;_flightPrefetch=false;
        if(_flight is not null)_session?.Ledger.RememberEpoch(_flight.Epoch);
        _flight=null;_preparedLanding=null;_landingInstalled=false;_visualDestination=null;_landingUploadReady=false;
        _requestShip=_requestDisembark=false;_shipOrbit=false;_manualLanding=false;_manualRetry=0;_manualIndex=null;_manualIndexSession=null;
    }
}
