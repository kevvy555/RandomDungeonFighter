using RandomDungeonFighter.CoreGameEngine.Doors;
using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Pathfinding;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Physical movement contexts share the existing world entity's position.
/// The legacy projected world remains available to legacy hosts, not to this motion path.</summary>
public sealed class PhysicalPlayerMotion
{
    private readonly WorldEntity _player;
    private readonly SpatialManager _spatial;
    private readonly WorldVolumeQueries _queries;
    private readonly TerrainMotionSolver _terrain;
    private readonly TerrainMotionSolver _actorClearance;
    private readonly PhysicalActorCollision _actors;
    private readonly PhysicalStairMotion _stairs;
    private readonly PhysicalSurfaceEntranceMotion _surfaceEntrance;
    private readonly PhysicalConnectorMotion _connectorTurns;
    private readonly Func<Guid,CelestialBodyState?>? _getBodyState;
    private readonly Func<double> _strength;
    private readonly IReadOnlyList<(Region Region,SphereRegionShape Sphere)> _bodies;
    private (double X,double Y,double Z) _velocity;
    private double _grace;
    private readonly GroundGravity _gravity = new();
    private bool _activeStairTraversal;
    private DoorInstance? _pushedDoor;
    private DoorManager? _pushedDoors;
    private const double LaunchAltitude=10;
    private const double ReentryDistanceSegments=.3;
    private const double LaunchGrace=2;
    private const double EscapeVelocitySegments=.5;
    // Explicit candidate dimensions only. Default production calibration stays legacy.
    private readonly AnatomicalCollisionEnvelope? _anatomy;
    private readonly Func<MonsterInstance,PhysicalClearanceShape>? _monsterShape;
    public PhysicalClearanceShape Clearance=>ClearanceAt(Position,Context);
    private PhysicalClearanceShape ClearanceAt(SpatialCoordinate position,PhysicalMovementContext context)
        =>_anatomy is { } envelope?new PhysicalClearanceShape(envelope,
            context==PhysicalMovementContext.Surface&&CurrentSphere is { } sphere?Radial(position,sphere):Vector3.UnitZ)
            :new PhysicalClearanceShape(PhysicalActorCollision.Radius(_player.CollisionRadius));
    public float Radius=>Clearance.Radius;
    private int Size=>_queries.SegmentSize;

    public PhysicalPlayerMotion(WorldEntity player,SpatialManager spatial,WorldVolumeQueries queries,
        PhysicalPlayerView initial,PhysicalMovementSnapshot? restored=null,
        Func<Guid,CelestialBodyState?>? getBodyState=null, Func<double>? getStrength=null,
        AnatomicalCollisionEnvelope? anatomy=null,Func<MonsterInstance,PhysicalClearanceShape>? monsterShape=null,
        PhysicalAnatomyCalibration? calibration=null)
    {
        _player=player??throw new ArgumentNullException(nameof(player));
        _spatial=spatial??throw new ArgumentNullException(nameof(spatial));
        _queries=queries??throw new ArgumentNullException(nameof(queries));
        anatomy?.Validate();_anatomy=anatomy;_monsterShape=monsterShape;
        bool DoorBlocked(SpatialCoordinate position,float radius) =>
            BodyId is { } id && getBodyState?.Invoke(id) is { } body &&
            PhysicalDoorCollision.IsBlocked(body.Doors,position,radius,Size);
        bool DoorEnvelopeBlocked(SpatialCoordinate position,Vector3 halfExtents) =>
            BodyId is { } id && getBodyState?.Invoke(id) is { } body &&
            PhysicalDoorCollision.IsBlocked(body.Doors,position,halfExtents,Size);
        _terrain=new TerrainMotionSolver(queries,DoorBlocked,DoorEnvelopeBlocked);
        _strength=getStrength??(()=>10);
        _getBodyState=getBodyState;
        _actors=new PhysicalActorCollision(_terrain,()=>BodyId is { } id?getBodyState?.Invoke(id):null,
            spatial.NotifyEntitySegmentChanged,monsterShape,calibration);
        _actorClearance=new TerrainMotionSolver(queries,(p,r)=>
            DoorBlocked(p,r)||_actors.IsBlocked(p,r),(p,half)=>
            DoorEnvelopeBlocked(p,half)||_actors.IsEnvelopeBlocked(p,half));
        Navigation = new PhysicalPathfinder(queries,_actorClearance);
        _stairs=new PhysicalStairMotion(queries,_actorClearance);
        _surfaceEntrance=new PhysicalSurfaceEntranceMotion(queries,_actorClearance);
        _connectorTurns=new PhysicalConnectorMotion(queries,_actorClearance);
        _bodies=spatial.FindAllSphereRegions();
        Context=restored?.Context??initial.Context;
        if(Context==PhysicalMovementContext.LegacyPlanar)
            throw new NotSupportedException("Legacy planar sessions require explicit physical conversion.");
        var position=SpatialCoordinateMath.Normalize(restored?.Position??initial.Position,Size);
        _velocity=restored is null?initial.SpaceVelocityTilesPerSecond:(restored.VelocityX,restored.VelocityY,restored.VelocityZ);
        _grace=restored?.ReentryGraceSeconds??0;
        var fall=restored?.FallSpeed??0;
        var upward=restored?.Jump?.UpwardSpeed??0;
        if(restored?.Jump is {UpwardSpeed:null} legacyJump&&fall==0)
        {
            // Convert the old sine-arc phase into the new signed velocity,
            // retaining the already saved canonical position.
            var velocity=GroundGravity.JumpLaunchSpeed*(1-2*legacyJump.Elapsed/legacyJump.Duration);
            upward=Math.Max(0,velocity);
            fall=Math.Max(0,-velocity);
        }
        _gravity.Restore(fall,upward);
        BodyId=restored?.BodyId??(Context==PhysicalMovementContext.Space?null:FindClosest(position)?.Region.Id);
        if(Context!=PhysicalMovementContext.Space && CurrentSphere is null)
            throw new InvalidOperationException("Physical ground movement requires a celestial body.");
        if(restored is null && Context==PhysicalMovementContext.Surface)
            position=FindClearSurfacePosition(position,CurrentSphere!);
        else if(restored is null && Context==PhysicalMovementContext.Underground)
        {
            var cell=VoxelAddress.FromPosition(position,Size);
            position=new SpatialCoordinate(cell.Segment,new LocalPosition(position.Local.X,position.Local.Y,cell.Z+.5f));
        }
        if(Context!=PhysicalMovementContext.Space&&!ClearanceAt(position,Context).CanOccupy(_terrain,position))
            throw new InvalidOperationException("Physical player position overlaps solid terrain.");
        _player.Position=position;
    }

    public PhysicalPathfinder Navigation { get; }
    public SpatialCoordinate Position=>_player.Position;
    public bool IsAtDungeonEntrance=>Context==PhysicalMovementContext.Underground&&
        _queries.GetTileType(VoxelAddress.FromPosition(Position,Size))==VoxelTileType.JunctionEntrance;
    public PhysicalMovementContext Context {get;private set;}
    public Guid? BodyId {get;private set;}
    public SphereRegionShape? CurrentSphere => _bodies.FirstOrDefault(b=>b.Region.Id==BodyId).Sphere;
    public (double X,double Y,double Z) Velocity=>_velocity;
    public PhysicalPlayerView View(float facing)=>new(Position,Context,facing,_velocity,BodyId);
    public PhysicalMovementSnapshot Capture(float facing)=>new(Position,Context,BodyId,
        _velocity.X,_velocity.Y,_velocity.Z,facing,_grace){FallSpeed=_gravity.Speed};

    /// <summary>Preserve the legacy, explicit same-body surface fast-travel
    /// action. The destination is exterior clearance on the same canonical
    /// body, never a projected level or an underground teleport.</summary>
    public bool TryTravelToSurfaceEntry(PhysicalDungeonId target)
    {
        if(Context!=PhysicalMovementContext.Surface||BodyId!=target.BodyId||
           CurrentSphere is not { } sphere||_getBodyState?.Invoke(target.BodyId) is not { } body||
           PhysicalDungeonBrowser.ResolveEntrance(body,target.DungeonIndex,Size) is not { } marker)
            return false;
        // A new physical entrance records the real exterior cell. Preserve
        // old projected-marker behavior only for markers which are not space.
        if(KindAt(marker)==SegmentTileKind.Space)
        {
            if(_surfaceEntrance.FindMouth(VoxelAddress.FromPosition(marker,Size),Radial(marker,sphere)) is null||
               !ClearanceAt(marker,PhysicalMovementContext.Surface).CanOccupy(_actorClearance,marker))return false;
            _gravity.Reset();
            _velocity=(0,0,0);
            Commit(marker);
            return true;
        }
        var entry=body.SurfaceEntryPositions.First(e=>e.DungeonIndex==target.DungeonIndex);
        if(!double.IsFinite(entry.Theta)||!double.IsFinite(entry.Phi))return false;
        var normal=new Vector3((float)(Math.Sin(entry.Theta)*Math.Cos(entry.Phi)),
            (float)(Math.Sin(entry.Theta)*Math.Sin(entry.Phi)),(float)Math.Cos(entry.Theta));
        var radius=sphere.Radius*Size+Clearance.HalfHeight;
        for(var i=0;i<=12;i++)
        {
            var candidate=AtRadius(sphere,normal,radius+i*.125);
            if(KindAt(candidate)!=SegmentTileKind.Space||!ClearanceAt(candidate,PhysicalMovementContext.Surface).CanOccupy(_actorClearance,candidate))continue;
            _gravity.Reset();
            _velocity=(0,0,0);
            Commit(candidate);
            return true;
        }
        return false;
    }

    public void StepFlight(InputState input,double seconds,double speed)
    {
        if(Context!=PhysicalMovementContext.Space)throw new InvalidOperationException("Player is not in space.");
        var next=SpaceFlightPhysics.Step(new SpaceFlightState(Position,_velocity),input,seconds,speed,Size,_bodies);
        _velocity=next.Velocity;
        var reentryFraction=seconds>0?Math.Min(1,_grace/seconds):(_grace>0?1:0);
        _grace=Math.Max(0,_grace-seconds);
        var arrival=_grace==0?SpaceFlightPhysics.FindFirstApproach(Position,next.Position,Size,_bodies,ReentryDistanceSegments,reentryFraction):null;
        // Launch grace suppresses automatic descent, not impact with a body.
        var impact=SpaceFlightPhysics.FindFirstApproach(Position,next.Position,Size,_bodies,Clearance.HalfHeight/Size,0);
        if(impact is { } hit&&(arrival is null||hit.Fraction<arrival.Value.Fraction))arrival=hit;
        if(arrival is { } body)
        {
            // Preserve the actual approach position; only resolve overlap if the step crossed the physical shell.
            var landing=body.Position;
            BodyId=body.Region.Id;
            if(!ClearanceAt(landing,ContextAtGround(landing)).CanOccupy(_actorClearance,landing)||SurfaceDistance(landing,body.Sphere)<0)
            {
                if(!TryFindClearSurfacePosition(landing,body.Sphere,out landing))
                {
                    BodyId=null;_velocity=(0,0,0);return;
                }
            }
            Commit(landing);
            Context=KindAt(landing)==SegmentTileKind.Open?PhysicalMovementContext.Underground:PhysicalMovementContext.Surface;
            _velocity=(0,0,0);
            return;
        }
        Commit(next.Position);
    }

    /// <summary>Legacy knockback distance, swept against physical terrain, doors and actors.
    /// Forced movement never pushes other actors or opens doors.</summary>
    public bool ApplyKnockback(SpatialCoordinate source,float distance)
    {
        if(Context!=PhysicalMovementContext.Underground||!source.IsValid||!float.IsFinite(distance)||distance<=0)return false;
        var away=PhysicalSight.Difference(Position,source,Size);away.Z=0;
        if(away.LengthSquared()<=.0001f)return false;
        var start=Position;
        var candidate=Clearance.Sweep(_actorClearance,start,Vector3.Normalize(away)*distance,false);
        if(candidate==start||!CanAcceptGroundStep(start,candidate))return false;
        ReleaseDoorPush();
        Commit(candidate);
        UpdateGroundContext();
        return true;
    }

    public void MoveGround(InputState input,float facing,float distance)
        =>MoveGround(input,facing,distance,true);

    // Airborne jump movement cannot borrow a stair/connector's deliberate
    // vertical alignment or reset the independently integrated velocity.
    public void MoveGround(InputState input,float facing,float distance,bool allowConnectorAssist)
    {
        _activeStairTraversal=false;
        if(Context==PhysicalMovementContext.Space)throw new InvalidOperationException("Player is in space.");
        if(!float.IsFinite(distance)||distance<0)throw new ArgumentOutOfRangeException(nameof(distance));
        if(distance==0){ReleaseDoorPush();return;}
        var direction=CharacterMovement.ResolveFacingDirection(input,facing);
        if(direction==Vector2.Zero){ReleaseDoorPush();return;}
        if(Context==PhysicalMovementContext.Surface)
        {
            ReleaseDoorPush();
            MoveSurface(direction,distance);
            return;
        }
        var start=Position;
        Commit(_actors.MovePlayer(Position,new Vector3(direction.X,direction.Y,0)*distance,Clearance,_strength(),
            p=>KindAt(p)==SegmentTileKind.Space,_anatomy.HasValue?CanAcceptActorStep:null));
        UpdateGroundContext();
        if(Context!=PhysicalMovementContext.Underground||BodyId is not { } id||
           _getBodyState?.Invoke(id) is not { } body){ReleaseDoorPush();return;}
        _activeStairTraversal=allowConnectorAssist&&Position!=start&&_stairs.IsBridgeTraversal(Position,direction,body);
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(Position,start,Size);
        var remaining=distance-(float)Math.Sqrt(x*x+y*y+z*z);
        if(remaining<=.0001f){ReleaseDoorPush();return;}
        var doors=new PhysicalDoorMotion(_queries,body,_monsterShape);
        var contact=doors.FindPushContact(Position,direction,remaining,Clearance);
        if(contact!=_pushedDoor)ReleaseDoorPush();
        if(contact is not null&&doors.TryPush(contact,Position,Clearance,remaining))
        {
            _pushedDoor=contact;_pushedDoors=body.Doors;
            Commit(_actors.MovePlayer(Position,new Vector3(direction.X,direction.Y,0)*remaining,Clearance,_strength(),
                p=>KindAt(p)==SegmentTileKind.Space,_anatomy.HasValue?CanAcceptActorStep:null));
            UpdateGroundContext();
            return;
        }
        if(!allowConnectorAssist)return;
        var aligned=_connectorTurns.AlignForTurn(Position,new Vector3(direction.X,direction.Y,0),remaining,Clearance);
        if(aligned!=Position&&CanAcceptGroundStep(Position,aligned))
        {
            if(_gravity.UpwardSpeed==0)_gravity.Reset();
            Commit(aligned);
            UpdateGroundContext();
            return;
        }
        var stairPosition=_stairs.Advance(Position,direction,remaining,Clearance,body);
        if(stairPosition==Position||!CanAcceptGroundStep(Position,stairPosition))return;
        if(_gravity.UpwardSpeed==0)_gravity.Reset();
        Commit(stairPosition);
        UpdateGroundContext();
        _activeStairTraversal=Context==PhysicalMovementContext.Underground;
    }

    private void ReleaseDoorPush()
    {
        if(_pushedDoor is { IsAlive:true,IsClickOpening:false,State:DoorState.Opening } door)
            _pushedDoors?.CloseDoor(door.DoorId);
        _pushedDoor=null;_pushedDoors=null;
    }

    public void AdvanceDoorMotion(float seconds)
    {
        if(BodyId is { } id&&_getBodyState?.Invoke(id) is { } body)
            new PhysicalDoorMotion(_queries,body,_monsterShape).Advance(seconds,Position,Clearance);
        else ReleaseDoorPush();
    }

    public void AdjustVertical(double tiles)=>TryAdjustVertical(tiles);

    /// <summary>Reports actual accepted vertical movement, not merely requested input.</summary>
    public bool TryAdjustVertical(double tiles)
    {
        if(!double.IsFinite(tiles))throw new ArgumentOutOfRangeException(nameof(tiles));
        if(tiles==0)return false;
        if(Context==PhysicalMovementContext.Space)
        {
            _velocity.Z+=tiles*SpaceFlightPhysics.ThrustMultiplier;
            return true;
        }

        ReleaseDoorPush();
        var before=Position;
        var sphere=CurrentSphere??throw new InvalidOperationException("Missing body for ground movement.");
        var up=Context==PhysicalMovementContext.Surface?Radial(Position,sphere):Vector3.UnitZ;
        if(Context==PhysicalMovementContext.Underground)
            Commit(SweepConnector(tiles));
        else if(tiles<0)
            DescendSurface(tiles,sphere);
        else
        {
            var candidate=Clearance.Sweep(_actorClearance,Position,up*(float)tiles,false);
            if(_anatomy.HasValue)TryCommitGroundStep(candidate);else Commit(candidate);
        }
        if(Context==PhysicalMovementContext.Surface&&SurfaceDistance(Position,sphere)>=LaunchAltitude)
        {
            up=Radial(Position,sphere);
            _velocity=(up.X*EscapeVelocitySegments*Size,up.Y*EscapeVelocitySegments*Size,up.Z*EscapeVelocitySegments*Size);
            Context=PhysicalMovementContext.Space;
            BodyId=null;
            _grace=LaunchGrace;
        }
        else
            UpdateGroundContext();
        var advanced=Position!=before||Context==PhysicalMovementContext.Space;
        if(advanced)_gravity.Reset();
        return advanced;
    }

    /// <summary>Active vertical intent can hold only while still in a traversable
    /// connector or the existing surface ascent mode. Ordinary air is not support.</summary>
    public bool CanContinueVerticalMotion => Context==PhysicalMovementContext.Surface||
        Context==PhysicalMovementContext.Underground&&
        _queries.IsVerticalConnector(VoxelAddress.FromPosition(Position,Size));

    // Recheck the canonical connector at each substep. A large frame or input
    // must not turn a single stair annotation into permission to fly through a room.
    // The player may leave the connector into adjacent clear space, as in the legacy
    // R/F flow; ordinary floor cells do not grant further deliberate vertical motion.
    private SpatialCoordinate SweepConnector(double tiles)
    {
        if(Math.Abs(tiles)>2000)throw new ArgumentOutOfRangeException(nameof(tiles));
        var steps=(int)Math.Ceiling(Math.Abs(tiles)/.2);
        var delta=Vector3.UnitZ*(float)(tiles/steps);
        var current=Position;
        for(var i=0;i<steps;i++)
        {
            var cell=VoxelAddress.FromPosition(current,Size);
            if(!_queries.IsVerticalConnector(cell))
            {
                // A supported landing may start climbing into an adjacent
                // marked connector. Ordinary rooms cannot grant free flight.
                var target=cell.Offset(0,0,Math.Sign(tiles),Size);
                if(!_queries.IsVerticalConnector(target)||
                   !Navigation.TryGetWaypoint(cell,Clearance,out _))break;
            }
            var next=Clearance.Sweep(_actorClearance,current,delta,false);
            if(next==current)
                next=_connectorTurns.AlignForTurn(current,delta,delta.Length(),Clearance);
            if(next==current||!CanAcceptGroundStep(current,next))break;
            current=next;
            if(KindAt(current)==SegmentTileKind.Space)break;
        }
        return current;
    }

    // At the actual carved boundary, relinquish radial movement immediately.
    // Further input uses underground motion rather than flying radially through rooms.
    private void DescendSurface(double tiles,SphereRegionShape sphere)
    {
        if(Math.Abs(tiles)>2000)throw new ArgumentOutOfRangeException(nameof(tiles));
        var steps=(int)Math.Ceiling(Math.Abs(tiles)/.2);
        for(var i=0;i<steps;i++)
        {
            var radial=Radial(Position,sphere);
            var distance=(float)(-tiles/steps);
            var next=_surfaceEntrance.TryDescend(Position,radial,distance,Clearance,out var throughMouth)
                ?throughMouth:Clearance.Sweep(_actorClearance,Position,-radial*distance,false);
            if(next==Position||!TryCommitGroundStep(next))break;
            if(Context!=PhysicalMovementContext.Surface)break;
        }
    }

    /// <summary>Displaces a jump along the actual up direction; terrain collision can shorten the arc.</summary>
    public float MoveJumpHeight(float delta)
    {
        if(delta==0||Context==PhysicalMovementContext.Space)return 0;
        var up=Context==PhysicalMovementContext.Surface?Radial(Position,CurrentSphere!):Vector3.UnitZ;
        var before=Position;
        var candidate=Clearance.Sweep(_actorClearance,Position,up*delta,false);
        if(_anatomy.HasValue)TryCommitGroundStep(candidate);else Commit(candidate);
        var actual=SpatialCoordinateMath.RelativeTo(Position,before,Size);
        return (float)(actual.X*up.X+actual.Y*up.Y+actual.Z*up.Z);
    }

    public bool IsSupported
    {
        get
        {
            if(Context==PhysicalMovementContext.Space)return false;
            var up=Context==PhysicalMovementContext.Surface?Radial(Position,CurrentSphere!):Vector3.UnitZ;
            return GroundGravity.HasSupport(_actorClearance,Position,Clearance,up);
        }
    }

    public float UpwardSpeed=>_gravity.UpwardSpeed;
    public float SignedVerticalSpeed=>_gravity.UpwardSpeed-_gravity.Speed;

    public bool TryBeginJump()
    {
        if(Context==PhysicalMovementContext.Space||_gravity.UpwardSpeed>0||!IsSupported)return false;
        _activeStairTraversal=false;
        _gravity.LaunchJump();
        return true;
    }

    /// <summary>Advance the same vertical solver used by ordinary falling;
    /// return actual displacement along the starting local up direction.</summary>
    public float AdvanceJumpGravity(float seconds)
    {
        if(Context==PhysicalMovementContext.Space)return 0;
        var up=Context==PhysicalMovementContext.Surface?Radial(Position,CurrentSphere!):Vector3.UnitZ;
        var before=Position;
        ApplyGroundGravity(seconds,false);
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(Position,before,Size);
        return (float)(x*up.X+y*up.Y+z*up.Z);
    }

    public void ApplyGroundGravity(float seconds,bool allowStairTraversal=true)
    {
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(Context==PhysicalMovementContext.Space||seconds==0)return;
        var sphere=CurrentSphere!;
        // A successful, direction-validated stair step can use its movement
        // budget for vertical traversal. Consume the permission once; an idle
        // actor on an open bridge has no support from the annotation itself.
        var activeStair=_activeStairTraversal;
        _activeStairTraversal=false;
        if(allowStairTraversal&&Context==PhysicalMovementContext.Underground&&activeStair&&_gravity.UpwardSpeed==0)
        {
            _gravity.Reset();
            return;
        }
        // Re-evaluate the local up vector and context at each bounded step.
        // Crossing the carved surface mouth retains vertical speed rather than
        // restarting gravity; only the active gravity frame changes.
        if(seconds>250)throw new ArgumentOutOfRangeException(nameof(seconds));
        var remaining=seconds;
        while(remaining>0&&Context!=PhysicalMovementContext.Space)
        {
            var step=Math.Min(.025f,remaining);
            var before=Position;
            var wasRising=_gravity.UpwardSpeed>0;
            var up=Context==PhysicalMovementContext.Surface?Radial(Position,sphere):Vector3.UnitZ;
            var candidate=_gravity.Step(_actorClearance,Position,Clearance,up,step);
            if(!TryCommitGroundStep(candidate))
            {
                // A blocked frame change is a collision, not permission to
                // accumulate velocity through an impassable rotation.
                _gravity.Reset();break;
            }
            remaining-=step;
            if(Position==before&&!wasRising&&IsSupported)break;
        }
    }

    private void MoveSurface(Vector2 direction,float distance)
    {
        var sphere=CurrentSphere!;
        var steps=checked((int)Math.Ceiling(distance/.2f));
        if(steps>10000)throw new ArgumentOutOfRangeException(nameof(distance));
        for(var i=0;i<steps;i++)
        {
            var radial=Radial(Position,sphere);
            var east=Vector3.Cross(Vector3.UnitZ,radial);
            if(east.LengthSquared()<1e-8f)east=Vector3.UnitY;
            east=Vector3.Normalize(east);
            var north=Vector3.Normalize(Vector3.Cross(radial,east));
            var tangent=east*direction.X-north*direction.Y;
            var radius=sphere.Radius*Size+Math.Max(Clearance.HalfHeight,SurfaceDistance(Position,sphere));
            var angle=distance/steps/radius*_actors.CorpseSpeed(Position,Clearance);
            var normal=Vector3.Normalize(radial*(float)Math.Cos(angle)+tangent*(float)Math.Sin(angle));
            var candidate=AtRadius(sphere,normal,radius);
            var step=PhysicalSight.Difference(candidate,Position,Size);
            var reached=Clearance.Sweep(_actorClearance,Position,step,false);
            if(PhysicalSight.Difference(candidate,reached,Size).LengthSquared()>.000001f||!CanAcceptGroundStep(Position,reached))
            {
                if(SurfaceDistance(Position,sphere)>2||!TryFollowSurfaceStep(candidate,sphere,out reached))break;
            }
            Commit(reached);
            UpdateGroundContext();
            if(Context!=PhysicalMovementContext.Surface)break;
        }
    }

    private SegmentTileKind KindAt(SpatialCoordinate position)
        =>_queries.GetKind(VoxelAddress.FromPosition(position,Size));

    private PhysicalMovementContext ContextAtGround(SpatialCoordinate position)
        =>KindAt(position)==SegmentTileKind.Open?PhysicalMovementContext.Underground:PhysicalMovementContext.Surface;

    // A candidate's up axis is resolved at its actual position, not at the
    // previous center. Underground motion in the same frame retains normal
    // swept movement and push behavior; rotation must reserve its whole bound.
    private bool CanAcceptGroundStep(SpatialCoordinate start,SpatialCoordinate destination)
    {
        if(_anatomy is not { } envelope||start==destination)return true;
        var from=ClearanceAt(start,Context).Up;
        var to=ClearanceAt(destination,ContextAtGround(destination)).Up;
        if(from==to)return true;
        return _actorClearance.TrySweepReoriented(start,destination,envelope,from,to,out _);
    }

    private bool CanAcceptActorStep(SpatialCoordinate start,SpatialCoordinate destination,bool stagedPush)
        =>(!stagedPush||ContextAtGround(destination)==Context)&&CanAcceptGroundStep(start,destination);

    private bool TryCommitGroundStep(SpatialCoordinate destination)
    {
        if(!CanAcceptGroundStep(Position,destination))return false;
        Commit(destination);UpdateGroundContext();
        return true;
    }

    private void UpdateGroundContext()
    {
        // Voxel classification, not the analytic sphere approximation, owns
        // the actual boundary used for terrain collision.
        var kind=KindAt(Position);
        if(Context==PhysicalMovementContext.Surface&&kind==SegmentTileKind.Open)
            Context=PhysicalMovementContext.Underground;
        else if(Context==PhysicalMovementContext.Underground&&kind==SegmentTileKind.Space)
            Context=PhysicalMovementContext.Surface;
    }

    private bool TryFollowSurfaceStep(SpatialCoordinate desired,SphereRegionShape sphere,out SpatialCoordinate reached)
    {
        reached=Position;
        // Only actual terrain warrants a step-up, never an actor or a door in the way.
        var rock=new TerrainMotionSolver(_queries);
        var direct=PhysicalSight.Difference(desired,Position,Size);
        if(PhysicalSight.Difference(Clearance.Sweep(rock,Position,direct,false),desired,Size).LengthSquared()<.000001f)return false;
        var up=Radial(Position,sphere);
        for(var i=1;i<=12;i++)
        {
            var rise=i*.125f;
            var lifted=Clearance.Sweep(_actorClearance,Position,up*rise,false);
            if(PhysicalSight.Difference(lifted,Position,Size).Length()<rise-.001f)break;
            var target=AtRadius(sphere,Radial(desired,sphere),sphere.Radius*Size+SurfaceDistance(Position,sphere)+rise);
            var across=Clearance.Sweep(_actorClearance,lifted,PhysicalSight.Difference(target,lifted,Size),false);
            if(PhysicalSight.Difference(across,target,Size).LengthSquared()>.000001f||
               !CanAcceptGroundStep(Position,lifted)||!CanAcceptGroundStep(lifted,across))continue;
            reached=across;return true;
        }
        return false;
    }

    private SpatialCoordinate FindClearSurfacePosition(SpatialCoordinate near,SphereRegionShape sphere)
        =>TryFindClearSurfacePosition(near,sphere,out var position)?position:
            throw new InvalidOperationException("No clear physical position near the sphere surface.");

    private bool TryFindClearSurfacePosition(SpatialCoordinate near,SphereRegionShape sphere,out SpatialCoordinate position)
    {
        var radial=Radial(near,sphere);
        var start=sphere.Radius*Size+Math.Max(Clearance.HalfHeight,SurfaceDistance(near,sphere));
        for(var i=0;i<=12;i++)
        {
            var candidate=AtRadius(sphere,radial,start+i*.125);
            if(ClearanceAt(candidate,PhysicalMovementContext.Surface).CanOccupy(_actorClearance,candidate)){position=candidate;return true;}
        }
        position=SpatialCoordinate.None;return false;
    }

    private SpatialCoordinate AtRadius(SphereRegionShape sphere,Vector3 radial,double radius)
        =>SpatialCoordinateMath.Translate(Center(sphere),Size,radial.X*radius,radial.Y*radius,radial.Z*radius);
    private SpatialCoordinate Center(SphereRegionShape sphere)
        =>SpatialCoordinateMath.FromSegmentUnits(sphere.CenterX,sphere.CenterY,sphere.CenterZ,Size);
    private Vector3 Radial(SpatialCoordinate position,SphereRegionShape sphere)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(position,Center(sphere),Size);
        var length=Math.Sqrt(x*x+y*y+z*z);
        return length<1e-9?Vector3.UnitX:new Vector3((float)(x/length),(float)(y/length),(float)(z/length));
    }
    private double SurfaceDistance(SpatialCoordinate position,SphereRegionShape sphere)
    {
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(position,Center(sphere),Size);
        return Math.Sqrt(x*x+y*y+z*z)-sphere.Radius*Size;
    }
    private (Region Region,SphereRegionShape Sphere)? FindClosest(SpatialCoordinate position)
        =>_bodies.Count==0?null:_bodies.OrderBy(b=>Math.Abs(SurfaceDistance(position,b.Sphere))).First();

    private void Commit(SpatialCoordinate position)
    {
        var previous=Position.Segment;
        _player.Position=position;
        if(previous!=position.Segment)_spatial.NotifyEntitySegmentChanged(previous,position.Segment);
    }

}
