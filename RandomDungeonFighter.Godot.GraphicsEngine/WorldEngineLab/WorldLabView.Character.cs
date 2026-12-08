using Godot;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;
public partial class WorldLabView
{
    private LabCharacter? _character;
    private bool _firstPerson=true,_headlamp=true,_pendingSpawn,_pendingJump;
    private float _lookYaw,_lookPitch;
    private double _mineRadius=1.5,_mineDepth=1;
    public void SetMiningDepth(double depth)=>_mineDepth=Math.Clamp(depth,1,100);
    private WorldEngine.Generation.WorldLaboratorySession? _miningGeologySession;
    public string MiningGeology=>ReferenceEquals(_session,_miningGeologySession)?_miningGeology:"Aim at ground and inspect target or mine.";
    private bool _inspectTarget;
    public bool CanInspectMiningTarget=>!Busy&&HasCharacter&&!FlightActive;
    public void InspectMiningTarget(){if(CanInspectMiningTarget)_inspectTarget=true;}
    private string _miningGeology="Aim at ground and mine to inspect material.";
    private MetricPosition? _actorRebase;
    private Vector3D _actorVelocityWorld;
    private Vector2? _characterMoveTarget;
    private Vector2? _requestedSpawn;
    public Vector3? CharacterPosition=>_character?.Position;
    public bool CharacterGrounded=>_character?.IsOnFloor()==true;
    public long ActiveEditRevision=>_session?.Edits.Revision??0;
    public IReadOnlyList<Guid> ActiveEditIds=>_session?.Edits.Snapshot().Operations.Select(e=>e.Id).ToArray()??[];
    public bool NativeTerrainJoined=>_volume?.Native is not null||_sparseVolume is not null;
    public Vector3? ShipLocalPosition=>_flight is not null&&_flight.Motion.Position.FrameId==ActivePlanetId&&_surface is not null
        ?WorldLabMesh.Render(ActorFrame().ToLocal(_flight.Motion.Position)):null;
    public void MoveCharacterToward(Vector2? target)=>_characterMoveTarget=target;
    public void AimCharacterAt(Vector3 target)
    {
        if(_character is null)return;
        var d=target-(_character.Position+Vector3.Up*.65f);
        if(d.LengthSquared()<.00001f)return;
        _lookYaw=MathF.Atan2(d.X,-d.Z);_lookPitch=Math.Clamp(MathF.Asin(d.Normalized().Y),-1.45f,1.45f);
        UpdateActorCamera();
    }
    public void RequestJump()=>_pendingJump=true;
    public void SpawnCharacterNear(Vector2 point){if(!CanSpawnCharacter)return;_requestedSpawn=point;SpawnCharacter();}
    public bool HasCharacter=>_character is not null;
    public bool CanSpawnCharacter=>!Busy&&!FlightActive&&_session is not null&&(_mode is "Surface" or "Excavation" or "Sparse excavation")&&
        (_mode!="Excavation"||CurrentVolume&&_volume!.Native is not null);
    public string CharacterDiagnostics=>_character is null?"Character not spawned":
        $"Character {(_character.IsOnFloor()?"grounded":"airborne")} | {_character.Velocity.Length():F1} m/s\nLocal {_character.Position.X:F1}, {_character.Position.Y:F1}, {_character.Position.Z:F1} m";
    private LocalPlanetFrame ActorFrame()=>new(_session!.World.Planet.PlanetId,_session.World.Planet.RadiusMeters,_anchor);
    private static Vector3D Physical(Vector3 p)=>new(p.X,p.Y,p.Z);
    public void SpawnCharacter()
    {
        if(!CanSpawnCharacter)return;
        _pendingSpawn=true;GrabFocus();Publish("Checking character spawn clearance...");
    }
    public void RemoveCharacter()
    {
        _pendingSpawn=false;_pendingJump=false;_actorRebase=null;_characterMoveTarget=null;_pendingMine=false;_inspectTarget=false;
        if(_character is not null){_scene.RemoveChild(_character);_character.QueueFree();_character=null;}
        if(_camera is not null)UpdateCamera();
    }
    public void SetFirstPerson(bool first){_firstPerson=first;if(_character is not null)UpdateActorCamera();}
    public void SetHeadlamp(bool enabled)=>_headlamp=enabled;
    public void SetMiningRadius(double radius)=>_mineRadius=Math.Clamp(radius,.5,4);
    private bool TryGround(float x,float z,out Vector3 ground)=>GroundStatus(x,z,out ground)==0;
    // 0 = walkable, 1 = missing collider, 2 = steep.
    private int GroundStatus(float x,float z,out Vector3 ground)
    {
        var hit=_scene.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(new(x,1500,z),new(x,-1500,z),1));
        ground=default;if(hit.Count==0)return 1;
        ground=hit["position"].AsVector3();return hit["normal"].AsVector3().Dot(Vector3.Up)>.65f?0:2;
    }
    public bool CanFindSafeSpawn=>CanLoadSurface&&_session is not null&&
        (_session.Edits.Count==0||_session.Ledger.UsesSparse(ActivePlanetId));
    public void FindSafeSpawn()
    {
        if(!CanFindSafeSpawn)return;
        var session=_session!;var resolution=_surfaceResolution;var decorations=_decorations;var window=_windowRadius;
        var radius=_sparseRadius;var budget=_sparseBudget;var spacing=_sparseSpacing;var snapshot=session.Edits.Snapshot();
        var avoid=_surface?.Anchor;
        Start("Searching for dry low-relief terrain...",token=>
        {
            var address=WorldEngine.Generation.LabLandingSite.Find(session,token,reuseKnown:false,avoid:avoid);
            var surface=WorldLabBuilds.Surface(session,address,resolution,decorations,token,window,progress:_progress);
            var sparse=session.Ledger.UsesSparse(session.World.Planet.PlanetId)?BodyVolumeSceneBuilder.Build(session,surface,
                PlanetCoordinates.FromSurface(session.World.Planet.PlanetId,session.World.Planet.RadiusMeters,surface.Anchor),
                snapshot,radius,budget,token,_progress,spacing:spacing):null;
            return new(session,surface,null,ExpectedRevision:snapshot.Revision,Sparse:sparse,Relocate:true);
        });
    }
    private bool CapsuleClear(Vector3 centre)
    {
        var query=new PhysicsShapeQueryParameters3D {Shape=new CapsuleShape3D {Radius=LabCharacter.Radius,Height=LabCharacter.Height},
            Transform=new Transform3D(Basis.Identity,centre),CollisionMask=1};
        return _scene.GetWorld3D().DirectSpaceState.IntersectShape(query,1).Count==0;
    }
    private void FinishSpawn()
    {
        _pendingSpawn=false;if(!CanSpawnCharacter)return;
        var offsets=_requestedSpawn is { } requested?new[]{requested}:SpawnCandidates().ToArray();
        _requestedSpawn=null;
        int missing=0,steep=0,wet=0,blocked=0;
        foreach(var offset in offsets)
        {
            var status=GroundStatus(offset.X,offset.Y,out var ground);
            if(status==1){missing++;continue;}
            if(status==2){steep++;continue;}
            if(!DryGround(ground)){wet++;continue;}
            var centre=ground+Vector3.Up*(LabCharacter.Height/2+.12f);
            if(!CapsuleClear(centre)){blocked++;continue;}
            RemoveCharacter();_character=new LabCharacter {Position=centre};_scene.AddChild(_character);
            _lookYaw=0;_lookPitch=0;UpdateActorCamera();
            Publish("Character spawned. WASD move, Shift run, Space jump, right-drag aim, left click mine, C camera.");return;
        }
        Publish($"Lab error: No clear character spawn. Water {wet}, steep {steep}, missing collider {missing}, blocked {blocked}. Try Find safe spawn.");
    }
    private IEnumerable<Vector2> SpawnCandidates()
    {
        var focus=new Vector2(_focus.X,_focus.Z);
        foreach(var centre in new[]{focus,Vector2.Zero}.Distinct())
        {
            yield return centre;
            foreach(float radius in new[]{8f,18f,40f,80f,160f,320f})
                for(int i=0;i<8;i++)
                {
                    float angle=i*MathF.PI/4;
                    yield return centre+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*radius;
                }
        }
    }
    private Vector3 Aim=>new(MathF.Sin(_lookYaw)*MathF.Cos(_lookPitch),MathF.Sin(_lookPitch),-MathF.Cos(_lookYaw)*MathF.Cos(_lookPitch));
    private void UpdateActorCamera()
    {
        if(_character is null)return;
        var aim=Aim;var eye=_character.Position+Vector3.Up*.65f;
        _camera.Position=_firstPerson?eye:eye-aim*4+Vector3.Up*.7f;
        _camera.LookAt(eye+aim*10,Vector3.Up);_character.View(_firstPerson,aim,_headlamp);
    }
    private bool ActorInput(InputEvent e)
    {
        if(_character is null)return false;
        if(e is InputEventMouseButton b)
        {
            if(b.ButtonIndex==MouseButton.Right){_orbit=b.Pressed;GrabFocus();}
            if(b.ButtonIndex==MouseButton.Left&&b.Pressed){GrabFocus();_pendingMine=true;}
            return true;
        }
        if(e is InputEventMouseMotion m&&_orbit)
        {
            _lookYaw+=m.Relative.X*.005f;_lookPitch=Math.Clamp(_lookPitch-m.Relative.Y*.005f,-1.45f,1.45f);
            UpdateActorCamera();return true;
        }
        if(e is InputEventKey k&&k.Pressed&&!k.Echo)
        {
            if(k.PhysicalKeycode==Key.C){SetFirstPerson(!_firstPerson);return true;}
            if(k.PhysicalKeycode==Key.Space){_pendingJump=true;return true;}
        }
        return false;
    }
    private bool _pendingMine;
    public void MineAhead()=>_pendingMine=true;
    private bool TryMiningHit(out Vector3 point)
    {
        point=default;if(_character is null)return false;
        var eye=_character.Position+Vector3.Up*.65f;
        var hit=_scene.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(eye,eye+Aim*6,1));
        if(hit.Count==0)return false;
        point=hit["position"].AsVector3();return true;
    }
    private void ReadMiningTarget()
    {
        _inspectTarget=false;if(!CanInspectMiningTarget||_session is null)return;
        _miningGeologySession=_session;
        if(!TryMiningHit(out var point)){_miningGeology="No terrain within mining reach.";Publish(_miningGeology);return;}
        try
        {
            var material=_session.Geology.Sample(ActorFrame().ToWorld(Physical(point+Aim*.1f)));
            _miningGeology=$"Target original material: {material.Material??"unclassified"} | original depth {material.OriginalDepthMetres:F1} m";
            Publish(_miningGeology);
        }
        catch(Exception error){_miningGeology="Target query failed: "+error.Message;Publish(_miningGeology);}
    }
    private void ExecuteMining()
    {
        _pendingMine=false;if(Busy||_character is null)return;
        if(!CanEdit&&_mode!="Surface"){Publish("Mining requires a resident terrain collider.");return;}
        if(!TryMiningHit(out var point)){Publish("No terrain within mining reach.");return;}
        var frame=ActorFrame();
        var target=frame.ToWorld(Physical(point));
        var direction=frame.East*Aim.X+frame.Up*Aim.Y+frame.North*Aim.Z;
        try
        {
            var edit=MiningBrush.Create(Guid.NewGuid(),target,direction,_mineDepth,_mineRadius);
            if(ShipBlocksEdit(edit))throw new InvalidOperationException("Edit overlaps the landed ship pad.");
            // Preserve bounded legacy mining and its existing acceptance path.
            // The ordinary sparse workflow supports deep edits and geological reports.
            if(_volume is not null&&_sparseVolume is null){ProposeEdits([edit]);return;}
            var candidate=_session!.Edits.Propose([edit]);
            // A 100 m brush must fit the entire affected neighbourhood rather
            // than committing a truncated edit. Radius expands only for this job.
            var required=Math.Max(_sparseRadius,_mineDepth+24);
            QueueSparseBuild(candidate,SparseFocus(),false,required,edit,target.Translate(direction*.1));
        }
        catch(Exception error) when(error is ArgumentException or InvalidOperationException)
        {Publish("Edit rejected: "+error.Message);}
    }
    private bool ActorBlocksAddition(Excavation edit)=>_character is not null&&edit.Kind==EditKind.Add&&
        edit.Distance(ActorFrame().ToWorld(Physical(_character.Position)))<LabCharacter.Height/2+.1;
    private void StepCharacter(float delta)
    {
        if(_pendingSpawn&&!Busy)FinishSpawn();
        if(_inspectTarget&&!Busy)ReadMiningTarget();
        if(_pendingMine&&!Busy)ExecuteMining();
        if(_character is null||Busy&&!_sparseStreamingJob||_mode is not ("Surface" or "Excavation" or "Sparse excavation"))return;
        var move=Vector3.Zero;
        if(_characterMoveTarget is { } target)
        {
            var p=_character.Position;var d=new Vector3(target.X-p.X,0,target.Y-p.Z);
            if(d.Length()<.2f)_characterMoveTarget=null;
            else move=d.Normalized()*Math.Min(1,d.Length()*2);
        }
        else if(HasFocus())
        {
            float x=(Input.IsPhysicalKeyPressed(Key.D)?1:0)-(Input.IsPhysicalKeyPressed(Key.A)?1:0);
            float z=(Input.IsPhysicalKeyPressed(Key.W)?1:0)-(Input.IsPhysicalKeyPressed(Key.S)?1:0);
            move=new Vector3(MathF.Sin(_lookYaw),0,-MathF.Cos(_lookYaw))*z+
                new Vector3(MathF.Cos(_lookYaw),0,MathF.Sin(_lookYaw))*x;
        }
        var frame=ActorFrame();var world=frame.ToWorld(Physical(_character.Position));
        var g=PlanetCoordinates.RadialGravity(world,_session!.World.Planet.ArchetypeAttributes.Physics.GravityG*9.80665);
        var local=new Vector3D(Vector3D.Dot(g,frame.East),Vector3D.Dot(g,frame.Up),Vector3D.Dot(g,frame.North));
        float speed=Input.IsPhysicalKeyPressed(Key.Shift)?6:3.5f;
        _streamIntent=move*speed;
        if(!CanStepSurface(_character.Position+_streamIntent*delta))move=Vector3.Zero;
        if(_sparseVolume is not null&&!CanStepSparse(_character.Position+_character.Velocity*delta))
        {
            _character.Velocity=Vector3.Zero;UpdateActorCamera();return;
        }
        _character.Step(move,speed,_pendingJump,WorldLabMesh.Render(local),delta);
        _pendingJump=false;
        if(_sparseVolume is null&&_character.Position.Y<-500){RemoveCharacter();Publish("Character left resident terrain; respawn at surface.");return;}
        UpdateActorCamera();
        if(!_streamEnabled&&_mode=="Surface"&&!HasShip&&_session.Edits.Count==0&&new Vector2(_character.Position.X,_character.Position.Z).Length()>500)
        {
            _actorRebase=frame.ToWorld(Physical(_character.Position));var vel=_character.Velocity;
            _actorVelocityWorld=frame.East*vel.X+frame.Up*vel.Y+frame.North*vel.Z;
            Surface(PlanetCoordinates.ToSurface(world,_session.World.Planet.RadiusMeters),_surfaceResolution,_decorations);
        }
    }
    private void RestoreCharacterFrame()
    {
        if(_actorRebase is not { } position||_character is null)return;
        _actorRebase=null;var frame=ActorFrame();_character.Position=WorldLabMesh.Render(frame.ToLocal(position));
        _character.Velocity=WorldLabMesh.Render(new(Vector3D.Dot(_actorVelocityWorld,frame.East),
            Vector3D.Dot(_actorVelocityWorld,frame.Up),Vector3D.Dot(_actorVelocityWorld,frame.North)));
        UpdateActorCamera();
    }
}
