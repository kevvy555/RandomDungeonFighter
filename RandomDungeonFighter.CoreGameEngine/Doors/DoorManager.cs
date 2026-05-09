using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

/// <summary>
/// Manages all <see cref="DoorInstance"/> objects for a single celestial body.
/// Provides spatial lookups, state transitions, swing animation, and destruction.
/// Owned by <c>CelestialBodyState</c>.
/// </summary>
public sealed class DoorManager
{
    // ── Storage ─────────────────────────────────────────────────
    private readonly Dictionary<EntityId, DoorInstance> _doors = [];
    private readonly Dictionary<(long X, long Y, long Z), EntityId> _doorsByPosition = [];
    private readonly Dictionary<(int DungeonIndex, int LevelIndex), DoorLevelConfig> _levelConfigs = [];

    /// <summary>
    /// True when any door's panel geometry changed since the last time this flag was
    /// cleared. Callers that rebuild density maps should check this flag and only
    /// re-slice when it is set, then call <see cref="ClearDirty"/>.
    /// </summary>
    public bool IsDirty { get; private set; }

    /// <summary>Clears the dirty flag after a density-map rebuild.</summary>
    public void ClearDirty() => IsDirty = false;

    /// <summary>All door instances (read-only, for serialization and enumeration).</summary>
    public IReadOnlyDictionary<EntityId, DoorInstance> Doors => _doors;

    /// <summary>All per-level configs (read-only, for serialization).</summary>
    public IReadOnlyDictionary<(int DungeonIndex, int LevelIndex), DoorLevelConfig> LevelConfigs => _levelConfigs;

    // ──────────────────────────────────────────────────────────────
    //  Registration
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Adds a door to the manager and registers all its doorway tiles in the spatial index.
    /// </summary>
    public void AddDoor(DoorInstance door)
    {
        _doors[door.DoorId] = door;
        RegisterDoorTiles(door);
    }

    /// <summary>
    /// Registers a per-level door configuration.
    /// </summary>
    /// <summary>
    /// Removes a door from the manager and its spatial index. Used during generation
    /// when a door's target room could not be placed.
    /// </summary>
    public void RemoveDoor(EntityId doorId)
    {
        if (_doors.TryGetValue(doorId, out var door))
        {
            UnregisterDoorTiles(door);
            _doors.Remove(doorId);
        }
    }

    public void AddLevelConfig(DoorLevelConfig config)
    {
        _levelConfigs[(config.DungeonIndex, config.LevelIndex)] = config;
    }

    /// <summary>
    /// Gets the level config for the given dungeon and level, or null.
    /// </summary>
    public DoorLevelConfig? GetLevelConfig(int dungeonIndex, int levelIndex)
    {
        return _levelConfigs.TryGetValue((dungeonIndex, levelIndex), out var c) ? c : null;
    }

    // ──────────────────────────────────────────────────────────────
    //  Spatial queries
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the door at the given tile position, or null if no door exists there.
    /// </summary>
    public DoorInstance? GetDoorAt(long x, long y, long z)
    {
        if (_doorsByPosition.TryGetValue((x, y, z), out var id) &&
            _doors.TryGetValue(id, out var door) &&
            door.IsAlive)
        {
            return door;
        }
        return null;
    }

    /// <summary>
    /// Returns the door whose visual panel is closest to the given absolute world
    /// position, or null if no door panel is within <paramref name="maxDistance"/>
    /// tiles of the point. Uses the same line-segment geometry as collision and
    /// rendering so that clicking the visible door panel always works — even when
    /// the panel has swung away from the original doorway tile.
    /// </summary>
    public DoorInstance? GetDoorNearPoint(float absX, float absY, long absZ, float maxDistance = 0.6f)
    {
        DoorInstance? best = null;
        var bestDistSq = maxDistance * maxDistance;

        foreach (var door in _doors.Values)
        {
            if (!door.IsAlive || door.AbsZ != absZ || door.State == DoorState.Destroyed)
                continue;

            var (hx, hy) = DoorSwingCalculator.GetHingePosition(door);
            var rotation = DoorSwingCalculator.GetRenderRotationRadians(door);
            var dirX = MathF.Cos(rotation);
            var dirY = MathF.Sin(rotation);

            // Segment from hinge edge to tip (face-normal offset matches ComputeDoorSegment)
            var (fnx, fny) = DoorSwingCalculator.GetFaceNormal(door.FaceDirection);
            var afnx = MathF.Abs(fnx);
            var afny = MathF.Abs(fny);
            var segAx = hx + (afnx - fnx) * 0.5f + MathF.Max(0, fny);
            var segAy = hy + (afny - fny) * 0.5f + MathF.Max(0, -fnx);
            var segBx = segAx + dirX * door.Width;
            var segBy = segAy + dirY * door.Width;

            // Closest point on segment to the test point
            var ex = segBx - segAx;
            var ey = segBy - segAy;
            var fx = absX - segAx;
            var fy = absY - segAy;
            var segLenSq = ex * ex + ey * ey;
            if (segLenSq < 0.0001f) continue;

            var t = (fx * ex + fy * ey) / segLenSq;
            t = Math.Clamp(t, 0f, 1f);
            var closestX = segAx + t * ex;
            var closestY = segAy + t * ey;
            var dx = absX - closestX;
            var dy = absY - closestY;
            var distSq = dx * dx + dy * dy;

            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = door;
            }
        }

        return best;
    }

    /// <summary>
    /// Returns the door with the given ID, or null.
    /// </summary>
    public DoorInstance? GetDoor(EntityId doorId)
    {
        return _doors.TryGetValue(doorId, out var door) ? door : null;
    }

    /// <summary>
    /// Returns true if the tile at (x, y, z) is blocked by a door for movement purposes.
    /// A tile is movement-blocked when it's under the door panel (closed or mid-swing).
    /// </summary>
    public bool IsDoorBlockingMovement(long x, long y, long z)
    {
        if (!_doorsByPosition.TryGetValue((x, y, z), out var id))
            return false;
        if (!_doors.TryGetValue(id, out var door))
            return false;
        if (!door.IsAlive)
            return false;

        // When closed, all doorway tiles block movement.
        if (door.State == DoorState.Closed)
            return true;

        // When destroyed, nothing blocks.
        if (door.State == DoorState.Destroyed)
            return false;

        // When opening/closing/open, check if this tile is under the current panel position.
        // Use AddBlockedTiles to avoid allocating a new HashSet on every call.
        var check = new HashSet<(long X, long Y)>();
        DoorSwingCalculator.AddBlockedTiles(door, check);
        return check.Contains((x, y));
    }

    /// <summary>
    /// Returns true if the tile at (x, y, z) blocks line of sight due to a door
    /// that is closed or nearly closed. Doors that are barely opening/closing
    /// (angle &lt; 30°) still block LOS since the panel covers most of the doorway.
    /// </summary>
    public bool IsDoorBlockingLos(long x, long y, long z)
    {
        if (!_doorsByPosition.TryGetValue((x, y, z), out var id))
            return false;
        if (!_doors.TryGetValue(id, out var door))
            return false;
        if (!door.IsAlive)
            return false;

        // Closed doors always block. Opening/Closing doors block when their
        // swing angle is still small enough that the panel covers the doorway.
        return door.State == DoorState.Closed
            || ((door.State == DoorState.Closing || door.State == DoorState.Opening)
                && door.CurrentAngleDegrees < 30f);
    }

    /// <summary>
    /// Returns true if there is a closed (and alive) door at (x, y, z) for pathfinding.
    /// Callers decide based on monster state whether to treat it as passable.
    /// </summary>
    public bool IsClosedDoorAt(long x, long y, long z)
    {
        var door = GetDoorAt(x, y, z);
        return door is not null && door.State == DoorState.Closed;
    }

    /// <summary>
    /// Returns true if there is a locked door at (x, y, z).
    /// </summary>
    public bool IsLockedDoorAt(long x, long y, long z)
    {
        var door = GetDoorAt(x, y, z);
        return door is not null && door.IsLocked;
    }

    /// <summary>
    /// Returns true if any door's swung panel currently occupies the tile at (x, y, z),
    /// even if that tile is not a registered doorway tile. Used by the density map to
    /// mark non-doorway tiles as solid when a door panel is resting on them (spec 6.2/6.3).
    /// </summary>
    /// <remarks>
    /// ⚠️ Performance: Do NOT call this in a per-tile loop — it is O(doorCount) per call.
    /// Instead, call <see cref="BuildPanelBlockedSet"/> once before the tile loop and use
    /// <see cref="HashSet{T}.Contains"/> for O(1) per-tile lookups.
    /// </remarks>
    public bool IsDoorPanelBlockingTile(long x, long y, long z)
    {
        foreach (var door in _doors.Values)
        {
            if (!door.IsAlive || door.AbsZ != z)
                continue;
            if (door.CurrentAngleDegrees < 0.5f)
                continue; // closed doors block only their doorway tiles (handled elsewhere)
            var blocked = DoorSwingCalculator.GetBlockedTiles(door);
            if (blocked.Contains((x, y)))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Builds a set of all tile positions currently blocked by swung door panels at the
    /// given absolute Z level. Iterates doors exactly once — call this ONCE before a tile
    /// loop and use <see cref="HashSet{T}.Contains"/> for O(1) per-tile queries.
    /// </summary>
    /// <param name="absZ">The absolute Z coordinate of the slice being evaluated.</param>
    /// <param name="reuse">
    /// Optional existing set to populate. If provided it is cleared and reused,
    /// avoiding a heap allocation on repeated calls (e.g. per-frame use).
    /// </param>
    /// <returns>The populated set (either <paramref name="reuse"/> or a new instance).</returns>
    public HashSet<(long X, long Y)> BuildPanelBlockedSet(long absZ, HashSet<(long X, long Y)>? reuse = null)
    {
        var set = reuse ?? new HashSet<(long X, long Y)>();
        set.Clear();
        foreach (var door in _doors.Values)
        {
            if (!door.IsAlive || door.AbsZ != absZ)
                continue;
            if (door.CurrentAngleDegrees < 0.5f)
                continue; // closed doors block only their doorway tiles (handled elsewhere)
            DoorSwingCalculator.AddBlockedTiles(door, set);
        }
        return set;
    }

    // ──────────────────────────────────────────────────────────────
    //  State transitions
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Opens a door. If <paramref name="fullSwing"/> is true, the door animates
    /// to its max swing angle. Otherwise, sets the target angle directly.
    /// </summary>
    public void OpenDoor(EntityId doorId, bool fullSwing = true, float? targetAngle = null)
    {
        if (!_doors.TryGetValue(doorId, out var door))
            return;
        if (door.State == DoorState.Destroyed || door.IsLocked)
            return;
        if (door.State == DoorState.Open && door.CurrentAngleDegrees >= door.MaxSwingDegrees - 0.5f)
            return;

        door.TargetAngleDegrees = fullSwing
            ? door.MaxSwingDegrees
            : Math.Clamp(targetAngle ?? door.MaxSwingDegrees, 0f, door.MaxSwingDegrees);
        door.State = DoorState.Opening;
        door.IsClickOpening = true;
        IsDirty = true;

        // For double doors, also open the paired leaf in the same swing direction.
        if (door.IsDoubleLeaf && door.PairedDoorId.HasValue)
        {
            if (_doors.TryGetValue(door.PairedDoorId.Value, out var paired) &&
                paired.State == DoorState.Closed)
            {
                paired.SwingDirection = door.SwingDirection;
                paired.TargetAngleDegrees = door.TargetAngleDegrees;
                paired.State = DoorState.Opening;
                paired.IsClickOpening = true;
            }
        }
    }

    /// <summary>
    /// Sets the door angle directly (for push-to-open). Does not start an animation,
    /// just sets the current angle and updates state.
    /// </summary>
    public void SetDoorAngle(EntityId doorId, float angleDegrees)
    {
        if (!_doors.TryGetValue(doorId, out var door))
            return;
        if (door.State == DoorState.Destroyed || door.IsLocked)
            return;

        var clamped = Math.Clamp(angleDegrees, 0f, door.MaxSwingDegrees);
        door.CurrentAngleDegrees = clamped;

        if (clamped < 0.5f)
            door.State = DoorState.Closed;
        else if (clamped >= door.MaxSwingDegrees - 0.5f)
            door.State = DoorState.Open;
        else
            door.State = DoorState.Opening;

        door.TargetAngleDegrees = clamped;
        door.IsClickOpening = false;
        IsDirty = true;

        // Mirror on paired leaf.
        if (door.IsDoubleLeaf && door.PairedDoorId.HasValue &&
            _doors.TryGetValue(door.PairedDoorId.Value, out var paired))
        {
            paired.CurrentAngleDegrees = clamped;
            paired.TargetAngleDegrees = clamped;
            paired.State = door.State;
        }
    }

    /// <summary>
    /// Starts closing a door (animates back to angle 0).
    /// </summary>
    public void CloseDoor(EntityId doorId)
    {
        if (!_doors.TryGetValue(doorId, out var door))
            return;
        if (door.State == DoorState.Destroyed || door.State == DoorState.Closed)
            return;

        door.TargetAngleDegrees = 0f;
        door.State = DoorState.Closing;
        door.IsClickOpening = false;
        IsDirty = true;

        // Mirror on paired leaf.
        if (door.IsDoubleLeaf && door.PairedDoorId.HasValue &&
            _doors.TryGetValue(door.PairedDoorId.Value, out var paired) &&
            paired.State != DoorState.Destroyed && paired.State != DoorState.Closed)
        {
            paired.TargetAngleDegrees = 0f;
            paired.State = DoorState.Closing;
            paired.IsClickOpening = false;
        }
    }

    /// <summary>
    /// Attempts to unlock a door with the given key. Returns true if successful.
    /// The caller is responsible for removing the key from the player's inventory.
    /// </summary>
    public bool UnlockDoor(EntityId doorId, EntityId keyId)
    {
        if (!_doors.TryGetValue(doorId, out var door))
            return false;
        if (!door.IsLocked || door.LinkedKeyId != keyId)
            return false;
        if (!door.IsAlive)
            return false;

        door.IsLocked = false;
        door.LinkedKeyId = null;

        // Unlock paired leaf too.
        if (door.IsDoubleLeaf && door.PairedDoorId.HasValue &&
            _doors.TryGetValue(door.PairedDoorId.Value, out var paired))
        {
            paired.IsLocked = false;
            paired.LinkedKeyId = null;
        }

        return true;
    }

    // ──────────────────────────────────────────────────────────────
    //  Animation update
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Advances all swing animations by <paramref name="deltaSeconds"/>. Call once per frame.
    /// Sets <see cref="IsDirty"/> to true if any door angle actually changed.
    /// </summary>
    public void UpdateSwingAnimations(float deltaSeconds)
    {
        foreach (var door in _doors.Values)
        {
            if (door.State == DoorState.Opening)
            {
                var prev = door.CurrentAngleDegrees;
                StepAngleToward(door, door.TargetAngleDegrees, deltaSeconds);
                if (door.CurrentAngleDegrees != prev)
                    IsDirty = true;
            }
            else if (door.State == DoorState.Closing)
            {
                var prev = door.CurrentAngleDegrees;
                StepAngleToward(door, 0f, deltaSeconds);
                if (door.CurrentAngleDegrees != prev)
                    IsDirty = true;
            }
        }
    }

    private static void StepAngleToward(DoorInstance door, float target, float deltaSeconds)
    {
        var speed = door.SwingSpeedDegreesPerSecond * deltaSeconds;
        var diff = target - door.CurrentAngleDegrees;

        if (MathF.Abs(diff) <= speed)
        {
            door.CurrentAngleDegrees = target;

            // Transition to final state.
            if (target < 0.5f)
            {
                door.State = DoorState.Closed;
                door.IsClickOpening = false;
            }
            else
            {
                door.State = DoorState.Open;
                door.IsClickOpening = false;
            }
        }
        else
        {
            door.CurrentAngleDegrees += MathF.Sign(diff) * speed;
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Destruction
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Destroys a door, removing it from the active set. When <paramref name="bodyState"/>
    /// is provided, door tiles are transitioned from Door to Corridor in the voxel grid
    /// (spec 5.2: "All tiles the door occupied become walkable floor").
    /// Returns the material ID for yield purposes, or null if the door was already destroyed.
    /// </summary>
    public DefinitionId? DestroyDoor(EntityId doorId, CelestialBodyState? bodyState = null)
    {
        if (!_doors.TryGetValue(doorId, out var door))
            return null;

        var materialId = door.MaterialId;

        if (door.IsAlive)
        {
            door.State = DoorState.Destroyed;
            door.CurrentAngleDegrees = 0f;
            door.Durability = 0;
            IsDirty = true;
        }

        // Transition door voxels to walkable corridor (spec 5.2).
        if (bodyState is not null)
        {
            var doorwayTiles = DoorSwingCalculator.GetDoorwayTiles(door);
            foreach (var (tx, ty) in doorwayTiles)
            {
                if (bodyState.IsDoor(tx, ty, door.AbsZ))
                {
                    bodyState.Structures.UnsetDoor(tx, ty, door.AbsZ);
                    bodyState.SetCorridor(tx, ty, door.AbsZ);
                }
            }
        }

        // Unregister position entries so spatial queries no longer find this door.
        UnregisterDoorTiles(door);

        return materialId;
    }

    // ──────────────────────────────────────────────────────────────
    //  Tile index management
    // ──────────────────────────────────────────────────────────────

    private void RegisterDoorTiles(DoorInstance door)
    {
        var tiles = DoorSwingCalculator.GetDoorwayTiles(door);
        foreach (var (x, y) in tiles)
            _doorsByPosition[(x, y, door.AbsZ)] = door.DoorId;
    }

    private void UnregisterDoorTiles(DoorInstance door)
    {
        var tiles = DoorSwingCalculator.GetDoorwayTiles(door);
        foreach (var (x, y) in tiles)
            _doorsByPosition.Remove((x, y, door.AbsZ));
    }

    // ──────────────────────────────────────────────────────────────
    //  Serialization / Restore helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>All doors (read-only snapshot for serialization).</summary>
    public IReadOnlyCollection<DoorInstance> AllDoors => _doors.Values;

    /// <summary>All level configs (read-only snapshot for serialization).</summary>
    public IReadOnlyCollection<DoorLevelConfig> AllLevelConfigs => _levelConfigs.Values;

    /// <summary>
    /// Restores a door during deserialization. Same as <see cref="AddDoor"/> but
    /// named distinctly for clarity.
    /// </summary>
    public void RestoreDoor(DoorInstance door) => AddDoor(door);

    /// <summary>
    /// Restores a level config during deserialization.
    /// </summary>
    public void RestoreLevelConfig(DoorLevelConfig config) => AddLevelConfig(config);
}
