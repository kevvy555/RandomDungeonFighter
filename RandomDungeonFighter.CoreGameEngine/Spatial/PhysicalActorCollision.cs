using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Dynamic actors on the canonical grid. Queries never mutate actors;
/// accepted movement commits pushes only after terrain and all affected actors are clear.</summary>
public sealed class PhysicalActorCollision(TerrainMotionSolver terrain, Func<CelestialBodyState?> body,
    Action<SegmentAddress, SegmentAddress>? segmentChanged = null)
{
    private int Size => terrain.SegmentSize;
    private static float Radius(MonsterInstance actor) =>
        actor.CollisionRadius > 0 ? Math.Min(actor.CollisionRadius, .49f) : .35f;
    private static bool Living(MonsterInstance actor) =>
        actor.UsesPhysicalPosition && actor.IsActive && !actor.IsDead && actor.State == MonsterState.Alive;
    private static bool Corpse(MonsterInstance actor) => actor.UsesPhysicalPosition && actor.IsActive;

    public bool IsBlocked(SpatialCoordinate position, float radius, MonsterInstance? ignore = null)
    {
        var state = body();
        if (state is null) return false;
        return state.Monsters.Any(m => m != ignore && Living(m) &&
            Overlaps(position, radius, m.Position, Radius(m))) ||
            IsCorpseStackBlocked(state, position, radius);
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
    {
        foreach (var corpse in state.DeadMonsters)
        {
            if (!Corpse(corpse) || !Overlaps(position, radius, corpse.Position, CollisionService.CorpseCollisionRadius))
                continue;
            if (corpse.DeathState?.StackHeight >= 2) return true;
            var cell = VoxelAddress.FromPosition(corpse.Position, Size);
            if (state.DeadMonsters.Count(c => Corpse(c) && VoxelAddress.FromPosition(c.Position, Size) == cell) >= 2)
                return true;
        }
        return false;
    }

    public SpatialCoordinate MovePlayer(SpatialCoordinate start, Vector3 displacement, float radius, double strength,
        Func<SpatialCoordinate, bool>? stopAfter = null)
    {
        var length = displacement.Length();
        if (!float.IsFinite(length) || length > 2000) throw new ArgumentOutOfRangeException(nameof(displacement));
        if (length == 0) return start;
        var steps = (int)Math.Ceiling(length / .2f);
        var delta = displacement / steps;
        var current = start;
        for (var i = 0; i < steps; i++)
        {
            var before = current;
            var step = delta * CorpseSpeed(current, radius);
            var candidate = terrain.Sweep(current, step, radius);
            if (candidate == current) break;
            if (!TryPush(current, candidate, radius, strength, out var accepted))
            {
                // Try each horizontal axis independently rather than passing through a blocked actor.
                candidate = terrain.Sweep(current, new Vector3(step.X, 0, 0), radius);
                if (!TryPush(current, candidate, radius, strength, out accepted)) accepted = current;
                current = accepted;
                candidate = terrain.Sweep(current, new Vector3(0, step.Y, 0), radius);
                if (!TryPush(current, candidate, radius, strength, out accepted)) accepted = current;
            }
            current = accepted;
            if (current == before || stopAfter?.Invoke(current) == true) break;
        }
        return current;
    }

    private bool TryPush(SpatialCoordinate start, SpatialCoordinate candidate, float radius, double strength,
        out SpatialCoordinate accepted)
    {
        accepted = start;
        var state = body();
        if (state is null) { accepted = candidate; return true; }
        if (candidate == start || IsCorpseStackBlocked(state, candidate, radius)) return false;
        var staged = new Dictionary<MonsterInstance, SpatialCoordinate>();
        var player = candidate;
        foreach (var actor in state.Monsters.Where(Living).OrderBy(m => m.Id.Value))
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
                if (horizontal.LengthSquared() < .000001f) return false;
            }
            var normal = Vector2.Normalize(horizontal);
            var overlap = Math.Max(0, required - length) + .0001f;
            var ratio = Math.Clamp(CollisionService.PushRatio(strength, actor.Strength), 0, 1);
            var push = new Vector3(normal.X, normal.Y, 0) * overlap;
            var movedActor = terrain.Sweep(actor.Position, -push * ratio, actorRadius, false);
            var movedPlayer = terrain.Sweep(player, push * (1 - ratio), radius, false);
            if (Overlaps(movedPlayer, radius, movedActor, actorRadius) ||
                IsCorpseStackBlocked(state, movedActor, actorRadius) ||
                IsCorpseStackBlocked(state, movedPlayer, radius)) return false;
            staged[actor] = movedActor;
            player = movedPlayer;
        }
        // Check against all final positions before publishing any push.
        foreach (var actor in state.Monsters.Where(Living))
        {
            var position = staged.GetValueOrDefault(actor, actor.Position);
            if (Overlaps(player, radius, position, Radius(actor))) return false;
            if (!staged.ContainsKey(actor)) continue;
            foreach (var other in state.Monsters.Where(m => m != actor && Living(m)))
                if (Overlaps(position, Radius(actor), staged.GetValueOrDefault(other, other.Position), Radius(other)))
                    return false;
        }
        foreach (var (actor, position) in staged)
        {
            var previous = actor.Position.Segment;
            actor.Position = position;
            if (previous != position.Segment) segmentChanged?.Invoke(previous, position.Segment);
        }
        accepted = player;
        return true;
    }

    private Vector3 Difference(SpatialCoordinate a, SpatialCoordinate b)
    {
        var (x, y, z) = SpatialCoordinateMath.RelativeTo(a, b, Size);
        return new((float)x, (float)y, (float)z);
    }

    private bool Overlaps(SpatialCoordinate a, float ar, SpatialCoordinate b, float br)
    {
        var (x, y, z) = SpatialCoordinateMath.RelativeTo(a, b, Size);
        var r = ar + br;
        return x * x + y * y + z * z < r * r - 1e-7;
    }
}
