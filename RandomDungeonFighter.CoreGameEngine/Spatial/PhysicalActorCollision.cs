using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Dynamic actors on the canonical grid. Queries never mutate actors;
/// accepted movement commits pushes only after terrain and all affected actors are clear.</summary>
public sealed class PhysicalActorCollision(TerrainMotionSolver terrain, Func<CelestialBodyState?> body,
    Action<SegmentAddress, SegmentAddress>? segmentChanged = null,
    Func<MonsterInstance,PhysicalClearanceShape>? resolveShape=null,PhysicalAnatomyCalibration? calibration=null)
{
    private int Size => terrain.SegmentSize;
    public static float Radius(float value)=>float.IsFinite(value)&&value>0?Math.Min(value,.49f):.35f;
    private PhysicalClearanceShape Shape(MonsterInstance actor)=>resolveShape?.Invoke(actor)??new PhysicalClearanceShape(Radius(actor.CollisionRadius));
    private static bool Living(MonsterInstance actor) =>
        actor.UsesPhysicalPosition && actor.IsActive && !actor.IsDead && actor.State == MonsterState.Alive;
    private static bool Corpse(MonsterInstance actor) => PhysicalCorpseStacks.IsPresent(actor);

    public bool IsBlocked(SpatialCoordinate position,float radius,MonsterInstance? ignore=null)
        =>IsBlocked(position,new PhysicalClearanceShape(radius),ignore);

    public bool IsBlocked(SpatialCoordinate position,PhysicalClearanceShape shape,MonsterInstance? ignore=null)
    {
        var state = body();
        if (state is null) return false;
        return state.Monsters.Any(m => m != ignore && Living(m) &&
            Overlaps(position,shape,m.Position,Shape(m))) ||
            PhysicalCorpseStacks.BlocksVolume(state,position,shape.HalfExtents,Size);
    }

    public bool IsEnvelopeBlocked(SpatialCoordinate position,Vector3 halfExtents)
        =>IsEnvelopeBlocked(position,halfExtents,actor=>Shape(actor).HalfExtents);

    /// <summary>Read-only envelope query for the coordinated collision migration.
    /// The caller supplies the other actor's stable, posture-aware half extents.
    /// Use the same extents as the shape resolver when staging pushes.</summary>
    public bool IsEnvelopeBlocked(SpatialCoordinate position,Vector3 halfExtents,
        Func<MonsterInstance,Vector3> otherHalfExtents,MonsterInstance? ignore=null)
    {
        ValidateHalfExtents(halfExtents);
        ArgumentNullException.ThrowIfNull(otherHalfExtents);
        var state=body();
        if(state is null)return false;
        foreach(var actor in state.Monsters)
        {
            if(actor==ignore||!Living(actor))continue;
            var other=otherHalfExtents(actor);
            ValidateHalfExtents(other);
            var delta=Vector3.Abs(Difference(position,actor.Position));
            var sum=halfExtents+other;
            if(delta.X<sum.X-1e-7f&&delta.Y<sum.Y-1e-7f&&delta.Z<sum.Z-1e-7f)return true;
        }
        return PhysicalCorpseStacks.BlocksVolume(state,position,halfExtents,Size);
    }

    private static void ValidateHalfExtents(Vector3 half)
    {
        if(!float.IsFinite(half.LengthSquared())||half.X<=0||half.Y<=0||half.Z<=0)
            throw new ArgumentOutOfRangeException(nameof(half));
    }

    public float CorpseSpeed(SpatialCoordinate position,float radius)=>CorpseSpeed(position,new PhysicalClearanceShape(radius));

    public float CorpseSpeed(SpatialCoordinate position,PhysicalClearanceShape shape)
    {
        var state = body();
        if (state is null) return 1;
        return state.DeadMonsters.Any(m => Corpse(m) &&
            (calibration is not null&&shape.Anatomy.HasValue
                ?PhysicalCorpseVolume.FromCorpse(state,m,Size,calibration.TilesPerMetre).Overlaps(position,shape.HalfExtents,Size)
                :Overlaps(position,shape,m.Position,new PhysicalClearanceShape(CollisionService.CorpseCollisionRadius))))
            ? CollisionService.CorpseSpeedBump : 1;
    }

    public SpatialCoordinate MovePlayer(SpatialCoordinate start,Vector3 displacement,float radius,double strength,
        Func<SpatialCoordinate,bool>? stopAfter=null)
        =>MovePlayer(start,displacement,new PhysicalClearanceShape(radius),strength,stopAfter);

    public SpatialCoordinate MovePlayer(SpatialCoordinate start,Vector3 displacement,PhysicalClearanceShape shape,double strength,
        Func<SpatialCoordinate,bool>? stopAfter=null,Func<SpatialCoordinate,SpatialCoordinate,bool,bool>? acceptStep=null)
        =>Move(start,displacement,shape,strength,stopAfter,null,null,default,acceptStep);

    public SpatialCoordinate MoveMonster(MonsterInstance actor,Vector3 displacement,SpatialCoordinate player,float playerRadius)
        =>MoveMonster(actor,displacement,player,new PhysicalClearanceShape(playerRadius));

    public SpatialCoordinate MoveMonster(MonsterInstance actor,Vector3 displacement,SpatialCoordinate player,PhysicalClearanceShape playerShape)
        =>Move(actor.Position,displacement,Shape(actor),actor.Strength,null,actor,player,playerShape);

    /// <summary>Recover overlaps created by spawn, restoration or another actor.
    /// The player is never displaced by the monster-side correction.</summary>
    public SpatialCoordinate RecoverMonster(MonsterInstance actor,SpatialCoordinate player,float playerRadius,double playerStrength)
        =>RecoverMonster(actor,player,new PhysicalClearanceShape(playerRadius),playerStrength);

    public SpatialCoordinate RecoverMonster(MonsterInstance actor,SpatialCoordinate player,PhysicalClearanceShape playerShape,double playerStrength)
    {
        var start=actor.Position;
        var shape=Shape(actor);
        if(!Living(actor))return start;
        var state=body();
        if(state is null)return start;
        if(Overlaps(start,shape,player,playerShape))
        {
            var difference=Difference(start,player);
            var horizontal=new Vector2(difference.X,difference.Y);
            var length=horizontal.Length();
            var share=Math.Clamp(CollisionService.PushRatio(Math.Max(0,playerStrength),Math.Max(0,actor.Strength)),0,1);
            if(!float.IsFinite(share))return start;
            // Preserve the legacy monster-side share. At exact coincidence,
            // try deterministic escape directions rather than normalizing zero.
            var directions=length>.0001f?new[]{horizontal/length}:
                new[]{Vector2.UnitX,-Vector2.UnitX,Vector2.UnitY,-Vector2.UnitY};
            foreach(var direction in directions)
            {
                var amount=shape.Separation(difference,playerShape,direction)*share+.0001f;
                var candidate=shape.Sweep(terrain,start,new Vector3(direction.X,direction.Y,0)*amount,false);
                if(candidate==start||Difference(candidate,player).LengthSquared()<=difference.LengthSquared()||
                    state.Monsters.Any(m=>m!=actor&&Living(m)&&Overlaps(candidate,shape,m.Position,Shape(m)))||
                    !PhysicalCorpseStacks.AllowsMotion(state,start,candidate,shape.HalfExtents,Size)||
                    HasGroundSupport(start,shape)&&!HasGroundSupport(candidate,shape))continue;
                return candidate;
            }
            return start;
        }
        if(PhysicalCorpseStacks.BlocksVolume(state,start,shape.HalfExtents,Size))
        {
            foreach(var direction in new[]{Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY})
            {
                var candidate=shape.Sweep(terrain,start,direction*.2f,false);
                if(candidate==start||Overlaps(candidate,shape,player,playerShape)||
                    state.Monsters.Any(m=>m!=actor&&Living(m)&&Overlaps(candidate,shape,m.Position,Shape(m)))||
                    HasGroundSupport(start,shape)&&!HasGroundSupport(candidate,shape)||
                    !PhysicalCorpseStacks.AllowsMotion(state,start,candidate,shape.HalfExtents,Size))continue;
                return candidate;
            }
            return start;
        }
        if(!state.Monsters.Any(m=>m!=actor&&Living(m)&&Overlaps(start,shape,m.Position,Shape(m))))return start;
        return TryPush(start,start,shape,actor.Strength,actor,player,playerShape,out var accepted,true)?accepted:start;
    }

    private SpatialCoordinate Move(SpatialCoordinate start,Vector3 displacement,PhysicalClearanceShape shape,double strength,
        Func<SpatialCoordinate,bool>? stopAfter,MonsterInstance? moving,SpatialCoordinate? fixedPlayer,PhysicalClearanceShape playerShape,
        Func<SpatialCoordinate,SpatialCoordinate,bool,bool>? acceptStep=null)
    {
        var length = displacement.Length();
        if (!float.IsFinite(length) || length > 2000 || !double.IsFinite(strength)) throw new ArgumentOutOfRangeException(nameof(displacement));
        if(!float.IsFinite(shape.Radius)||shape.Radius<=0)throw new ArgumentOutOfRangeException(nameof(shape));
        if (length == 0) return start;
        // Substeps smaller than the moving collision envelope prevent skipping small actors.
        var steps = checked((int)Math.Ceiling(length / Math.Min(.2f,shape.Radius)));
        if(steps>10000)throw new ArgumentOutOfRangeException(nameof(displacement));
        var delta = displacement / steps;
        var current = start;
        for (var i = 0; i < steps; i++)
        {
            var before = current;
            var step = delta * CorpseSpeed(current, shape);
            var candidate = shape.Sweep(terrain,current,step);
            if (candidate == current) break;
            if (!TryPush(current, candidate, shape, strength, moving,fixedPlayer,playerShape,out var accepted,acceptStep:acceptStep))
            {
                // Try each horizontal axis independently rather than passing through a blocked actor.
                candidate = shape.Sweep(terrain,current,new Vector3(step.X, 0, 0));
                if (!TryPush(current, candidate, shape, strength, moving,fixedPlayer,playerShape,out accepted,acceptStep:acceptStep)) accepted = current;
                current = accepted;
                if(acceptStep is not null&&stopAfter?.Invoke(current)==true)break;
                candidate = shape.Sweep(terrain,current,new Vector3(0, step.Y, 0));
                if (!TryPush(current, candidate, shape, strength, moving,fixedPlayer,playerShape,out accepted,acceptStep:acceptStep)) accepted = current;
            }
            current = accepted;
            if (current == before || stopAfter?.Invoke(current) == true) break;
        }
        return current;
    }

    private bool TryPush(SpatialCoordinate start,SpatialCoordinate candidate,PhysicalClearanceShape shape,double strength,
        MonsterInstance? moving,SpatialCoordinate? fixedPlayer,PhysicalClearanceShape playerShape,out SpatialCoordinate accepted,bool recover=false,
        Func<SpatialCoordinate,SpatialCoordinate,bool,bool>? acceptStep=null)
    {
        accepted = start;
        var state = body();
        if (state is null)
        {
            if(acceptStep is not null&&!acceptStep(start,candidate,false))return false;
            accepted = candidate; return true;
        }
        if ((!recover&&candidate == start) || !PhysicalCorpseStacks.AllowsMotion(state,start,candidate,shape.HalfExtents,Size)||FixedPlayerBlocked(candidate,shape)) return false;
        bool FixedPlayerBlocked(SpatialCoordinate p,PhysicalClearanceShape s)=>fixedPlayer is { } fp&&Overlaps(p,s,fp,playerShape);
        var staged = new Dictionary<MonsterInstance, SpatialCoordinate>();
        var player = candidate;
        foreach (var actor in state.Monsters.Where(m=>m!=moving&&Living(m)).OrderBy(m => m.Id.Value))
        {
            var actorShape=Shape(actor);
            if (!Overlaps(player, shape, actor.Position, actorShape)) continue;
            var delta = Difference(player, actor.Position);
            // Ground pushing is horizontal only. Different elevations still use
            // actual three-dimensional clearance, not depth-level equality.
            var horizontal = new Vector2(delta.X, delta.Y);
            var length = horizontal.Length();
            if (length < .0001f)
            {
                var previous = Difference(start, actor.Position);
                horizontal = new Vector2(previous.X, previous.Y);
                if (horizontal.LengthSquared() < .000001f)
                {
                    if(!recover||moving is null)return false;
                    horizontal=moving.Id.Value.CompareTo(actor.Id.Value)<0?Vector2.UnitX:-Vector2.UnitX;
                }
            }
            var normal = Vector2.Normalize(horizontal);
            var overlap=shape.Separation(delta,actorShape,normal)+.0001f;
            var ratio = moving is null?Math.Clamp(CollisionService.PushRatio(Math.Max(0,strength),Math.Max(0,actor.Strength)), 0, 1):.5f;
            var push = new Vector3(normal.X, normal.Y, 0) * overlap;
            var movedActor = actorShape.Sweep(terrain,actor.Position,-push*ratio,false);
            // A supported actor must not be pushed into an unsupported shaft or ledge.
            if(HasGroundSupport(actor.Position,actorShape)&&!HasGroundSupport(movedActor,actorShape))return false;
            var movedPlayer = shape.Sweep(terrain,player,push * (1 - ratio), false);
            if (!shape.CanOccupy(terrain,movedPlayer)||!actorShape.CanOccupy(terrain,movedActor)||
                Overlaps(movedPlayer, shape, movedActor, actorShape) ||
                FixedPlayerBlocked(movedActor,actorShape)||FixedPlayerBlocked(movedPlayer,shape)||
                !PhysicalCorpseStacks.AllowsMotion(state,actor.Position,movedActor,actorShape.HalfExtents,Size) ||
                !PhysicalCorpseStacks.AllowsMotion(state,start,movedPlayer,shape.HalfExtents,Size)) return false;
            staged[actor] = movedActor;
            player = movedPlayer;
        }
        // Check against all final positions before publishing any push.
        foreach (var actor in state.Monsters.Where(m=>m!=moving&&Living(m)))
        {
            var position = staged.GetValueOrDefault(actor, actor.Position);
            if (Overlaps(player, shape, position, Shape(actor))||
                SweptConflict(start,player,shape,actor.Position,position,Shape(actor)))return false;
            if (!staged.ContainsKey(actor)) continue;
            foreach (var other in state.Monsters.Where(m => m != moving && m != actor && Living(m)))
                if (Overlaps(position, Shape(actor), staged.GetValueOrDefault(other, other.Position), Shape(other))||
                    SweptConflict(actor.Position,position,Shape(actor),other.Position,
                        staged.GetValueOrDefault(other,other.Position),Shape(other)))return false;
            if(fixedPlayer is { } fp&&SweptConflict(actor.Position,position,Shape(actor),fp,fp,playerShape))return false;
        }
        if(moving is not null&&(HasGroundSupport(start,shape)&&!HasGroundSupport(player,shape)||
            fixedPlayer is { } fixedPosition&&SweptConflict(start,player,shape,fixedPosition,fixedPosition,playerShape)))return false;
        // Validate any final change of frame before publishing staged pushes.
        if(acceptStep is not null&&!acceptStep(start,player,staged.Count>0))return false;
        foreach (var (actor, position) in staged)
        {
            var previous = actor.Position.Segment;
            actor.Position = position;
            if (previous != position.Segment) segmentChanged?.Invoke(previous, position.Segment);
        }
        accepted = player;
        return true;
    }

    private bool SweptConflict(SpatialCoordinate a0,SpatialCoordinate a1,PhysicalClearanceShape ar,
        SpatialCoordinate b0,SpatialCoordinate b1,PhysicalClearanceShape br)
        =>ar.SweptConflict(Difference(a0,b0),Difference(a1,b1),br);

    private bool HasGroundSupport(SpatialCoordinate p,PhysicalClearanceShape shape)
        =>!shape.CanOccupy(terrain,SpatialCoordinateMath.Translate(p,Size,0,0,-.025));

    private Vector3 Difference(SpatialCoordinate a,SpatialCoordinate b)=>PhysicalSight.Difference(a,b,Size);

    private bool Overlaps(SpatialCoordinate a,PhysicalClearanceShape ar,SpatialCoordinate b,PhysicalClearanceShape br)
        =>ar.Overlaps(Difference(a,b),br);
}
