using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Dynamic actors on the canonical grid. Queries never mutate actors;
/// accepted movement commits pushes only after terrain and all affected actors are clear.</summary>
public sealed class PhysicalActorCollision(TerrainMotionSolver terrain, Func<CelestialBodyState?> body,
    Action<SegmentAddress, SegmentAddress>? segmentChanged = null)
{
    private int Size => terrain.SegmentSize;
    public static float Radius(float value)=>float.IsFinite(value)&&value>0?Math.Min(value,.49f):.35f;
    private static float Radius(MonsterInstance actor)=>Radius(actor.CollisionRadius);
    private static bool Living(MonsterInstance actor) =>
        actor.UsesPhysicalPosition && actor.IsActive && !actor.IsDead && actor.State == MonsterState.Alive;
    private static bool Corpse(MonsterInstance actor) => PhysicalCorpseStacks.IsPresent(actor);

    public bool IsBlocked(SpatialCoordinate position, float radius, MonsterInstance? ignore = null)
    {
        var state = body();
        if (state is null) return false;
        return state.Monsters.Any(m => m != ignore && Living(m) &&
            Overlaps(position, radius, m.Position, Radius(m))) ||
            IsCorpseStackBlocked(state, position, radius);
    }

    /// <summary>Read-only envelope query for the coordinated collision migration.
    /// The caller supplies the other actor's stable, posture-aware half extents.
    /// Push resolution still uses the existing radius contract until migrated.</summary>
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

    public float CorpseSpeed(SpatialCoordinate position, float radius)
    {
        var state = body();
        if (state is null) return 1;
        return state.DeadMonsters.Any(m => Corpse(m) &&
            Overlaps(position, radius, m.Position, CollisionService.CorpseCollisionRadius))
            ? CollisionService.CorpseSpeedBump : 1;
    }

    private bool IsCorpseStackBlocked(CelestialBodyState state, SpatialCoordinate position, float radius)
        =>PhysicalCorpseStacks.BlocksVolume(state,position,radius,Size);

    public SpatialCoordinate MovePlayer(SpatialCoordinate start, Vector3 displacement, float radius, double strength,
        Func<SpatialCoordinate, bool>? stopAfter = null)
    {
        return Move(start,displacement,radius,strength,stopAfter,null,null,0);
    }

    public SpatialCoordinate MoveMonster(MonsterInstance actor,Vector3 displacement,SpatialCoordinate player,float playerRadius)
        =>Move(actor.Position,displacement,Radius(actor),actor.Strength,null,actor,player,playerRadius);

    /// <summary>Recover overlaps created by spawn, restoration or another actor.
    /// The player is never displaced by the monster-side correction.</summary>
    public SpatialCoordinate RecoverMonster(MonsterInstance actor,SpatialCoordinate player,float playerRadius,double playerStrength)
    {
        var start=actor.Position;
        var radius=Radius(actor);
        if(!Living(actor))return start;
        var state=body();
        if(state is null)return start;
        if(Overlaps(start,radius,player,playerRadius))
        {
            var difference=Difference(start,player);
            var horizontal=new Vector2(difference.X,difference.Y);
            var required=MathF.Sqrt(Math.Max(0,(radius+playerRadius)*(radius+playerRadius)-difference.Z*difference.Z));
            var length=horizontal.Length();
            var share=Math.Clamp(CollisionService.PushRatio(Math.Max(0,playerStrength),Math.Max(0,actor.Strength)),0,1);
            if(!float.IsFinite(share))return start;
            // Preserve the legacy monster-side share. At exact coincidence,
            // try deterministic escape directions rather than normalizing zero.
            var directions=length>.0001f?new[]{horizontal/length}:
                new[]{Vector2.UnitX,-Vector2.UnitX,Vector2.UnitY,-Vector2.UnitY};
            foreach(var direction in directions)
            {
                var amount=(required-length)*share+.0001f;
                var candidate=terrain.Sweep(start,new Vector3(direction.X,direction.Y,0)*amount,radius,false);
                if(candidate==start||Difference(candidate,player).LengthSquared()<=difference.LengthSquared()||
                    state.Monsters.Any(m=>m!=actor&&Living(m)&&Overlaps(candidate,radius,m.Position,Radius(m)))||
                    !PhysicalCorpseStacks.AllowsMotion(state,start,candidate,radius,Size)||
                    HasGroundSupport(start,radius)&&!HasGroundSupport(candidate,radius))continue;
                return candidate;
            }
            return start;
        }
        if(IsCorpseStackBlocked(state,start,radius))
        {
            foreach(var direction in new[]{Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY})
            {
                var candidate=terrain.Sweep(start,direction*.2f,radius,false);
                if(candidate==start||Overlaps(candidate,radius,player,playerRadius)||
                    state.Monsters.Any(m=>m!=actor&&Living(m)&&Overlaps(candidate,radius,m.Position,Radius(m)))||
                    HasGroundSupport(start,radius)&&!HasGroundSupport(candidate,radius)||
                    !PhysicalCorpseStacks.AllowsMotion(state,start,candidate,radius,Size))continue;
                return candidate;
            }
            return start;
        }
        if(!state.Monsters.Any(m=>m!=actor&&Living(m)&&Overlaps(start,radius,m.Position,Radius(m))))return start;
        return TryPush(start,start,radius,actor.Strength,actor,player,playerRadius,out var accepted,true)?accepted:start;
    }

    private SpatialCoordinate Move(SpatialCoordinate start,Vector3 displacement,float radius,double strength,
        Func<SpatialCoordinate,bool>? stopAfter,MonsterInstance? moving,SpatialCoordinate? fixedPlayer,float playerRadius)
    {
        var length = displacement.Length();
        if (!float.IsFinite(length) || length > 2000 || !double.IsFinite(strength)) throw new ArgumentOutOfRangeException(nameof(displacement));
        if(!float.IsFinite(radius)||radius<=0)throw new ArgumentOutOfRangeException(nameof(radius));
        if (length == 0) return start;
        // Substeps smaller than the moving collision envelope prevent skipping small actors.
        var steps = checked((int)Math.Ceiling(length / Math.Min(.2f,radius)));
        if(steps>10000)throw new ArgumentOutOfRangeException(nameof(displacement));
        var delta = displacement / steps;
        var current = start;
        for (var i = 0; i < steps; i++)
        {
            var before = current;
            var step = delta * CorpseSpeed(current, radius);
            var candidate = terrain.Sweep(current, step, radius);
            if (candidate == current) break;
            if (!TryPush(current, candidate, radius, strength, moving,fixedPlayer,playerRadius,out var accepted))
            {
                // Try each horizontal axis independently rather than passing through a blocked actor.
                candidate = terrain.Sweep(current, new Vector3(step.X, 0, 0), radius);
                if (!TryPush(current, candidate, radius, strength, moving,fixedPlayer,playerRadius,out accepted)) accepted = current;
                current = accepted;
                candidate = terrain.Sweep(current, new Vector3(0, step.Y, 0), radius);
                if (!TryPush(current, candidate, radius, strength, moving,fixedPlayer,playerRadius,out accepted)) accepted = current;
            }
            current = accepted;
            if (current == before || stopAfter?.Invoke(current) == true) break;
        }
        return current;
    }

    private bool TryPush(SpatialCoordinate start, SpatialCoordinate candidate, float radius, double strength,
        MonsterInstance? moving,SpatialCoordinate? fixedPlayer,float playerRadius,out SpatialCoordinate accepted,bool recover=false)
    {
        accepted = start;
        var state = body();
        if (state is null) { accepted = candidate; return true; }
        if ((!recover&&candidate == start) || !PhysicalCorpseStacks.AllowsMotion(state,start,candidate,radius,Size)||FixedPlayerBlocked(candidate,radius)) return false;
        bool FixedPlayerBlocked(SpatialCoordinate p,float r)=>fixedPlayer is { } fp&&Overlaps(p,r,fp,playerRadius);
        var staged = new Dictionary<MonsterInstance, SpatialCoordinate>();
        var player = candidate;
        foreach (var actor in state.Monsters.Where(m=>m!=moving&&Living(m)).OrderBy(m => m.Id.Value))
        {
            var actorRadius = Radius(actor);
            if (!Overlaps(player, radius, actor.Position, actorRadius)) continue;
            var delta = Difference(player, actor.Position);
            // Ground pushing is horizontal only. Different elevations still use
            // actual three-dimensional clearance, not depth-level equality.
            var horizontal = new Vector2(delta.X, delta.Y);
            var required = MathF.Sqrt(Math.Max(0, (radius + actorRadius) * (radius + actorRadius) - delta.Z * delta.Z));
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
            var overlap = Math.Max(0, required - length) + .0001f;
            var ratio = moving is null?Math.Clamp(CollisionService.PushRatio(Math.Max(0,strength),Math.Max(0,actor.Strength)), 0, 1):.5f;
            var push = new Vector3(normal.X, normal.Y, 0) * overlap;
            var movedActor = terrain.Sweep(actor.Position, -push * ratio, actorRadius, false);
            // A supported actor must not be pushed into an unsupported shaft or ledge.
            if(HasGroundSupport(actor.Position,actorRadius)&&!HasGroundSupport(movedActor,actorRadius))return false;
            var movedPlayer = terrain.Sweep(player, push * (1 - ratio), radius, false);
            if (!terrain.CanOccupy(movedPlayer,radius)||!terrain.CanOccupy(movedActor,actorRadius)||
                Overlaps(movedPlayer, radius, movedActor, actorRadius) ||
                FixedPlayerBlocked(movedActor,actorRadius)||FixedPlayerBlocked(movedPlayer,radius)||
                !PhysicalCorpseStacks.AllowsMotion(state,actor.Position,movedActor,actorRadius,Size) ||
                !PhysicalCorpseStacks.AllowsMotion(state,start,movedPlayer,radius,Size)) return false;
            staged[actor] = movedActor;
            player = movedPlayer;
        }
        // Check against all final positions before publishing any push.
        foreach (var actor in state.Monsters.Where(m=>m!=moving&&Living(m)))
        {
            var position = staged.GetValueOrDefault(actor, actor.Position);
            if (Overlaps(player, radius, position, Radius(actor))||
                SweptConflict(start,player,radius,actor.Position,position,Radius(actor)))return false;
            if (!staged.ContainsKey(actor)) continue;
            foreach (var other in state.Monsters.Where(m => m != moving && m != actor && Living(m)))
                if (Overlaps(position, Radius(actor), staged.GetValueOrDefault(other, other.Position), Radius(other))||
                    SweptConflict(actor.Position,position,Radius(actor),other.Position,
                        staged.GetValueOrDefault(other,other.Position),Radius(other)))return false;
            if(fixedPlayer is { } fp&&SweptConflict(actor.Position,position,Radius(actor),fp,fp,playerRadius))return false;
        }
        if(moving is not null&&(HasGroundSupport(start,radius)&&!HasGroundSupport(player,radius)||
            fixedPlayer is { } fixedPosition&&SweptConflict(start,player,radius,fixedPosition,fixedPosition,playerRadius)))return false;
        foreach (var (actor, position) in staged)
        {
            var previous = actor.Position.Segment;
            actor.Position = position;
            if (previous != position.Segment) segmentChanged?.Invoke(previous, position.Segment);
        }
        accepted = player;
        return true;
    }

    /// <summary>Check relative motion of the committed positions, not the
    /// provisional penetration used to calculate the push.</summary>
    private bool SweptConflict(SpatialCoordinate a0,SpatialCoordinate a1,float ar,
        SpatialCoordinate b0,SpatialCoordinate b1,float br)
    {
        var initial=Difference(a0,b0);
        var final=Difference(a1,b1);
        var delta=final-initial;
        var limit=(ar+br)*(ar+br)*(1-1e-6f);
        if(initial.LengthSquared()<limit)
            return Vector3.Dot(initial,delta)<-1e-7f||final.LengthSquared()<limit;
        var length=delta.LengthSquared();
        if(length<1e-12f)return false;
        var t=Math.Clamp(-Vector3.Dot(initial,delta)/length,0,1);
        return (initial+delta*t).LengthSquared()<limit;
    }

    private bool HasGroundSupport(SpatialCoordinate p,float radius)=>
        !terrain.CanOccupy(SpatialCoordinateMath.Translate(p,Size,0,0,-.025),radius);

    private Vector3 Difference(SpatialCoordinate a, SpatialCoordinate b)
    {
        var (x, y, z) = SpatialCoordinateMath.RelativeTo(a, b, Size);
        return new((float)x, (float)y, (float)z);
    }

    private bool Overlaps(SpatialCoordinate a, float ar, SpatialCoordinate b, float br)
    {
        var (x, y, z) = SpatialCoordinateMath.RelativeTo(a, b, Size);
        var r = ar + br;
        return x * x + y * y + z * z < r * r * (1-1e-6);
    }
}
