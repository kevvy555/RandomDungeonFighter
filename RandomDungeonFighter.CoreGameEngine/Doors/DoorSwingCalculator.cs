using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Doors;

/// <summary>
/// Static utility that computes door swing geometry: hinge position, blocked tiles
/// for a given swing angle, and the set of tiles swept by the door arc.
/// All calculations operate in absolute tile coordinates.
/// <para>
/// Coordinate conventions follow <see cref="RoomShapeGenerator.DirectionOffset"/>:
/// North = (0,−1), South = (0,+1), East = (+1,0), West = (−1,0).
/// </para>
/// </summary>
public static class DoorSwingCalculator
{
    // ──────────────────────────────────────────────────────────────
    //  Hinge position
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Computes the hinge tile position for a door.
    /// The hinge is at one edge of the door, determined by the face direction and swing direction.
    /// </summary>
    /// <param name="door">The door instance.</param>
    /// <returns>Absolute tile coordinates (X, Y) of the hinge.</returns>
    public static (long HingeX, long HingeY) GetHingePosition(DoorInstance door)
    {
        // The perpendicular axis is the axis along which the door spans (its width).
        // For N/S facing doors, the door spans along X. For E/W, along Y.
        var halfW = (door.Width - 1) / 2;

        // Determine which end of the door the hinge sits at based on swing direction.
        // Left swing: hinge on the left side (negative perpendicular).
        // Right swing: hinge on the right side (positive perpendicular).
        var hingeOffset = door.SwingDirection == DoorSwingDirection.Left ? -halfW : halfW;

        return door.FaceDirection switch
        {
            CardinalDirection.North or CardinalDirection.South =>
                (door.AbsX + hingeOffset, door.AbsY),
            CardinalDirection.East or CardinalDirection.West =>
                (door.AbsX, door.AbsY + hingeOffset),
            _ => (door.AbsX, door.AbsY)
        };
    }

    // ──────────────────────────────────────────────────────────────
    //  Blocked tiles (current door panel position)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the set of tiles currently occupied by the door panel at its
    /// current swing angle. These tiles block movement.
    /// </summary>
    public static HashSet<(long X, long Y)> GetBlockedTiles(DoorInstance door)
    {
        if (!door.IsAlive)
            return [];

        var blocked = new HashSet<(long X, long Y)>();

        if (door.CurrentAngleDegrees < 0.5f)
        {
            // Door is closed — panel occupies the doorway tiles.
            AddDoorwayTiles(door, blocked);
            return blocked;
        }

        // Door is partially or fully open — panel has rotated around the hinge.
        var (hx, hy) = GetHingePosition(door);
        var angleDeg = door.CurrentAngleDegrees;

        // Compute the base angle of the door when closed (along the wall).
        var baseAngleRad = GetBaseAngleRadians(door);

        // The swing direction determines sign of rotation.
        var swingSign = door.SwingDirection == DoorSwingDirection.Left ? -1.0 : 1.0;
        var currentAngleRad = baseAngleRad + swingSign * angleDeg * Math.PI / 180.0;

        // Trace the door panel from hinge outward for door.Width tiles.
        var dirX = Math.Cos(currentAngleRad);
        var dirY = Math.Sin(currentAngleRad);

        for (var t = 0; t < door.Width; t++)
        {
            var tileX = hx + (long)Math.Round(dirX * t);
            var tileY = hy + (long)Math.Round(dirY * t);
            blocked.Add((tileX, tileY));
        }

        return blocked;
    }

    /// <summary>
    /// Adds all tiles currently blocked by <paramref name="door"/>'s swung panel into
    /// <paramref name="target"/>. Prefer this overload in hot paths (e.g. building a
    /// per-frame blocked-tile set) because it avoids allocating a new <see cref="HashSet{T}"/>.
    /// The caller is responsible for pre-filtering by Z level and alive state.
    /// </summary>
    public static void AddBlockedTiles(DoorInstance door, HashSet<(long X, long Y)> target)
    {
        if (!door.IsAlive)
            return;

        if (door.CurrentAngleDegrees < 0.5f)
        {
            // Closed — panel occupies the doorway tiles.
            AddDoorwayTiles(door, target);
            return;
        }

        var (hx, hy) = GetHingePosition(door);
        var baseAngleRad = GetBaseAngleRadians(door);
        var swingSign = door.SwingDirection == DoorSwingDirection.Left ? -1.0 : 1.0;
        var currentAngleRad = baseAngleRad + swingSign * door.CurrentAngleDegrees * Math.PI / 180.0;

        var dirX = Math.Cos(currentAngleRad);
        var dirY = Math.Sin(currentAngleRad);

        for (var t = 0; t < door.Width; t++)
        {
            var tileX = hx + (long)Math.Round(dirX * t);
            var tileY = hy + (long)Math.Round(dirY * t);
            target.Add((tileX, tileY));
        }
    }

    /// <summary>
    /// Returns the set of tiles that the door sweeps through during its animation
    /// from <paramref name="fromAngle"/> to <paramref name="toAngle"/> (in degrees).
    /// Used to determine which tiles are temporarily blocked during swing.
    /// </summary>
    public static HashSet<(long X, long Y)> GetSweptTiles(
        DoorInstance door, float fromAngle, float toAngle)
    {
        if (!door.IsAlive)
            return [];

        var swept = new HashSet<(long X, long Y)>();
        var (hx, hy) = GetHingePosition(door);
        var baseAngleRad = GetBaseAngleRadians(door);
        var swingSign = door.SwingDirection == DoorSwingDirection.Left ? -1.0 : 1.0;

        var minAngle = Math.Min(fromAngle, toAngle);
        var maxAngle = Math.Max(fromAngle, toAngle);

        // Sample angles at 5-degree increments between min and max
        const float step = 5f;
        for (var a = minAngle; a <= maxAngle + 0.01f; a += step)
        {
            var clampedAngle = Math.Min(a, maxAngle);
            var currentRad = baseAngleRad + swingSign * clampedAngle * Math.PI / 180.0;
            var dirX = Math.Cos(currentRad);
            var dirY = Math.Sin(currentRad);

            for (var t = 0; t < door.Width; t++)
            {
                var tileX = hx + (long)Math.Round(dirX * t);
                var tileY = hy + (long)Math.Round(dirY * t);
                swept.Add((tileX, tileY));
            }
        }

        return swept;
    }

    // ──────────────────────────────────────────────────────────────
    //  Doorway tiles (the tiles the door occupies when fully closed)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the tiles that the door occupies in its closed position (the doorway).
    /// </summary>
    public static bool MatchesLayoutDoor(DoorInstance door,SphereDungeonLayout.DoorInfo layout)
    {
        if(door.FaceDirection!=layout.FaceDirection)return false;
        var horizontal=door.FaceDirection is CardinalDirection.North or CardinalDirection.South;
        var offset=horizontal?door.AbsX-layout.AbsX:door.AbsY-layout.AbsY;
        if(horizontal?door.AbsY!=layout.AbsY:door.AbsX!=layout.AbsX)return false;
        var low=offset-door.Width/2;
        return low>=-(layout.Width/2)&&low+door.Width<=-(layout.Width/2)+layout.Width;
    }

    public static void AddDoorwayTiles(DoorInstance door, HashSet<(long X, long Y)> set)
    {
        GetDoorwayTiles(door, set);
    }

    /// <summary>
    /// Returns the tiles that the door occupies in its closed position (the doorway).
    /// </summary>
    public static HashSet<(long X, long Y)> GetDoorwayTiles(DoorInstance door)
    {
        var tiles = new HashSet<(long X, long Y)>();
        GetDoorwayTiles(door, tiles);
        return tiles;
    }

    private static void GetDoorwayTiles(DoorInstance door, HashSet<(long X, long Y)> tiles)
    {
        // Door is 1 tile deep, Width tiles wide perpendicular to face.
        var (perpX, perpY) = door.FaceDirection is CardinalDirection.North or CardinalDirection.South
            ? (1, 0) : (0, 1);

        var halfW = door.Width / 2;
        for (var i = -halfW; i <= halfW; i++)
        {
            // For even widths, shift by half to keep consistent with generation
            if (door.Width % 2 == 0 && i == halfW)
                continue;
            tiles.Add((door.AbsX + perpX * i, door.AbsY + perpY * i));
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Push-to-open direction helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the face normal direction offset for a door's face direction.
    /// North → (0,−1), South → (0,+1), East → (+1,0), West → (−1,0).
    /// </summary>
    public static (int Dx, int Dy) GetFaceNormal(CardinalDirection faceDirection)
    {
        return faceDirection switch
        {
            CardinalDirection.North => (0, -1),
            CardinalDirection.South => (0, +1),
            CardinalDirection.East => (+1, 0),
            CardinalDirection.West => (-1, 0),
            _ => (0, 0)
        };
    }

    /// <summary>
    /// Determines whether the player is on the face-normal side of the door
    /// (positive = face side) or the opposite side (negative = back side).
    /// Returns true if the player is on the face-normal side.
    /// Accepts float coordinates for sub-tile precision — using integer (floored)
    /// positions causes a zero-dot-product when the player stands on the door tile.
    /// </summary>
    public static bool IsPlayerOnFaceSide(DoorInstance door, float playerAbsX, float playerAbsY)
    {
        var (nx, ny) = GetFaceNormal(door.FaceDirection);
        // Use door center (+0.5) for a fair comparison against sub-tile player position
        var dx = playerAbsX - (door.AbsX + 0.5f);
        var dy = playerAbsY - (door.AbsY + 0.5f);
        return dx * nx + dy * ny < 0; // player is on the side the normal points toward
    }

    /// <summary>Canonical-coordinate equivalent of the legacy face-side test.</summary>
    public static bool IsPlayerOnFaceSide(DoorInstance door, SpatialCoordinate position, int size)
    {
        var center=VoxelAddress.FromAbsolute(door.AbsX,door.AbsY,door.AbsZ,size).Center;
        var (x,y,_)=SpatialCoordinateMath.RelativeTo(position,center,size);
        var (nx,ny)=GetFaceNormal(door.FaceDirection);
        return x*nx+y*ny<0;
    }

    /// <summary>
    /// Determines whether a push-to-open attempt from the given player position
    /// is allowed and, for two-way doors, what swing direction should be used.
    /// </summary>
    /// <param name="door">The door to push.</param>
    /// <param name="playerAbsX">Player absolute X.</param>
    /// <param name="playerAbsY">Player absolute Y.</param>
    /// <param name="effectiveSwingDirection">
    /// If the push is allowed, the swing direction to use. For one-way doors,
    /// this is always the door's configured direction. For two-way doors, it is
    /// computed so the door swings away from the player.
    /// </param>
    /// <returns>True if the player can push the door open from this side.</returns>
    public static bool CanPushFrom(
        DoorInstance door, float playerAbsX, float playerAbsY,
        out DoorSwingDirection effectiveSwingDirection)
    {
        effectiveSwingDirection = door.SwingDirection;

        // A door that's already partially open can only continue in its current swing direction
        if (door.CurrentAngleDegrees > 0.5f)
            return true;

        var onFaceSide = IsPlayerOnFaceSide(door, playerAbsX, playerAbsY);

        if (door.IsTwoWaySwing)
        {
            // Two-way: door swings away from the player regardless of side.
            // For all cardinal face directions, Left swing rotates the panel tip
            // toward the face-normal direction, Right swing rotates it away.
            // Face-side push (player in room) → swing toward face normal → Left.
            // Back-side push (player in corridor) → swing away from face normal → Right.
            effectiveSwingDirection = onFaceSide
                ? DoorSwingDirection.Left
                : DoorSwingDirection.Right;
            return true;
        }

        // One-way: the door only opens when pushed from the face side.
        // The face side is where the player sees the door face (room side).
        return onFaceSide;
    }

    // ──────────────────────────────────────────────────────────────
    //  Push-to-open angle mapping
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Maps a player's push distance (in tiles, from the door surface) to a
    /// swing angle in degrees. Linear mapping: 1 tile of push = 90 degrees.
    /// Clamped to [0, maxSwingDegrees].
    /// </summary>
    public static float PushDistanceToAngle(float pushDistanceTiles, float maxSwingDegrees)
    {
        const float degreesPerTile = 90f;
        var angle = pushDistanceTiles * degreesPerTile;
        return Math.Clamp(angle, 0f, maxSwingDegrees);
    }

    // ──────────────────────────────────────────────────────────────
    //  Rendering helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the rotation angle in radians for rendering the door sprite.
    /// This is the total rotation from the sprite's default orientation.
    /// </summary>
    public static float GetRenderRotationRadians(DoorInstance door) => GetRenderRotationRadians(door,door.CurrentAngleDegrees);

    public static float GetRenderRotationRadians(DoorInstance door,float angleDegrees)
    {
        var baseAngleRad = (float)GetBaseAngleRadians(door);
        var swingSign = door.SwingDirection == DoorSwingDirection.Left ? -1f : 1f;
        return baseAngleRad + swingSign * angleDegrees * MathF.PI / 180f;
    }

    // ──────────────────────────────────────────────────────────────
    //  Internal helpers
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the base angle (in radians) of the door panel when fully closed,
    /// measured from the positive X axis. This depends on the face direction:
    /// a door facing North/South spans along the X axis (angle 0),
    /// a door facing East/West spans along the Y axis (angle π/2).
    /// </summary>
    private static double GetBaseAngleRadians(DoorInstance door)
    {
        return door.FaceDirection switch
        {
            CardinalDirection.North => 0.0,              // door spans along +X
            CardinalDirection.South => Math.PI,          // door spans along −X
            CardinalDirection.East => Math.PI / 2.0,     // door spans along +Y
            CardinalDirection.West => -Math.PI / 2.0,    // door spans along −Y
            _ => 0.0
        };
    }

    // ──────────────────────────────────────────────────────────────
    //  Spatial swing analysis (used during generation)
    // ──────────────────────────────────────────────────────────────

    /// <summary>Result of analysing the space around a door to decide hinge side and swing arc.</summary>
    public readonly struct SwingAnalysis
    {
        /// <summary>Direction the door should swing (determines hinge end and rotation sign).</summary>
        public DoorSwingDirection SwingDirection { get; init; }

        /// <summary>Maximum swing angle in degrees based on available space (90 or 180).</summary>
        public float MaxSwingDegrees { get; init; }
    }

    /// <summary>
    /// Probes the tiles surrounding a door to determine the optimal swing direction
    /// and maximum swing arc. The door should swing into the side with the most open
    /// space so it doesn't collide with walls.
    /// <para>
    /// For a North-facing door: Left swing opens toward the face-normal side (North),
    /// Right swing opens toward the back side (South). The method counts free tiles
    /// on each side and picks the direction with more room.
    /// </para>
    /// <para>
    /// MaxSwingDegrees is 90° if only 1 tile of depth is free on the swing side
    /// (e.g. door between two corridors), or 180° if 2+ tiles are free (e.g. door
    /// opening into a room).
    /// </para>
    /// </summary>
    /// <param name="absX">Absolute X of the door center tile.</param>
    /// <param name="absY">Absolute Y of the door center tile.</param>
    /// <param name="absZ">Absolute Z level.</param>
    /// <param name="width">Door width in tiles.</param>
    /// <param name="faceDirection">Which direction the door faces.</param>
    /// <param name="state">The celestial body state for tile queries.</param>
    /// <returns>Recommended swing direction and max angle.</returns>
    public static SwingAnalysis AnalyseSwingSpace(
        long absX, long absY, long absZ,
        int width, CardinalDirection faceDirection,
        CelestialBodyState state)
    {
        // Face normal: the direction perpendicular to the wall, pointing "forward"
        var (fnx, fny) = GetFaceNormal(faceDirection);
        // Perpendicular (along the wall / door span axis)
        var (perpX, perpY) = faceDirection is CardinalDirection.North or CardinalDirection.South
            ? (1, 0) : (0, 1);

        var halfW = width / 2;

        // Count free-space depth on the face-normal side (front) and opposite side (back).
        // We check each column across the door width and take the minimum depth
        // (the door arc needs ALL columns to be clear).
        var faceSideDepth = int.MaxValue;
        var backSideDepth = int.MaxValue;

        for (var w = -halfW; w <= halfW; w++)
        {
            if (width % 2 == 0 && w == halfW) continue; // even-width correction

            var tileX = absX + perpX * w;
            var tileY = absY + perpY * w;

            // Probe face side (positive face-normal direction)
            var fDepth = 0;
            for (var d = 1; d <= 4; d++)
            {
                var px = tileX + fnx * d;
                var py = tileY + fny * d;
                if (state.IsDug(px, py, absZ) && !state.IsStairs(px, py, absZ))
                    fDepth++;
                else
                    break;
            }
            faceSideDepth = Math.Min(faceSideDepth, fDepth);

            // Probe back side (negative face-normal direction)
            var bDepth = 0;
            for (var d = 1; d <= 4; d++)
            {
                var px = tileX - fnx * d;
                var py = tileY - fny * d;
                if (state.IsDug(px, py, absZ) && !state.IsStairs(px, py, absZ))
                    bDepth++;
                else
                    break;
            }
            backSideDepth = Math.Min(backSideDepth, bDepth);
        }

        if (faceSideDepth == int.MaxValue) faceSideDepth = 0;
        if (backSideDepth == int.MaxValue) backSideDepth = 0;

        // Also probe perpendicular clearance: when the door swings 90°, the tip
        // sweeps along the face-normal axis. When it swings past 90° toward 180°,
        // the tip sweeps back along the perpendicular in the opposite direction.
        // For the hinge to work, we also need space beside the doorway on the
        // side opposite the hinge.

        // For Left swing: door sweeps toward face-normal side.
        // For Right swing: door sweeps toward back side.
        // Pick the direction with more depth.
        DoorSwingDirection bestDirection;
        int swingDepth;

        if (faceSideDepth >= backSideDepth)
        {
            // More space on face side → Left swing (opens toward face normal)
            bestDirection = DoorSwingDirection.Left;
            swingDepth = faceSideDepth;
        }
        else
        {
            // More space on back side → Right swing (opens away from face normal)
            bestDirection = DoorSwingDirection.Right;
            swingDepth = backSideDepth;
        }

        // If both sides are tight (0 depth), default to Left with 90°
        if (swingDepth <= 0)
        {
            return new SwingAnalysis
            {
                SwingDirection = DoorSwingDirection.Left,
                MaxSwingDegrees = 90f,
            };
        }

        // Max angle: 90° if only 1 tile deep on swing side, 180° if 2+ tiles deep
        // AND the swept arc from 90° to 180° is clear of walls.
        float maxAngle;

        if (swingDepth >= 2)
        {
            // Compute the actual hinge tile position for the chosen swing direction.
            var hingePerp = bestDirection == DoorSwingDirection.Left ? -halfW : halfW;
            long hingeX, hingeY;
            if (faceDirection is CardinalDirection.North or CardinalDirection.South)
            {
                hingeX = absX + hingePerp;
                hingeY = absY;
            }
            else
            {
                hingeX = absX;
                hingeY = absY + hingePerp;
            }

            // Base angle of the closed door panel.
            var baseAngle = faceDirection switch
            {
                CardinalDirection.North => 0.0,
                CardinalDirection.South => Math.PI,
                CardinalDirection.East => Math.PI / 2.0,
                CardinalDirection.West => -Math.PI / 2.0,
                _ => 0.0
            };
            var swingSign = bestDirection == DoorSwingDirection.Left ? -1.0 : 1.0;

            // Sample angles from 95° to 180° in 15° steps to check the swept arc.
            // At each angle, verify that every tile the door panel covers is dug.
            // The rendered hinge sits at a tile edge, so the panel extends from
            // that edge outward. Check tiles at offset (t+1) so we verify the
            // tile the far end of each panel segment reaches (i.e. the tile the
            // sprite actually covers).
            var clearFor180 = true;
            for (var deg = 95.0; deg <= 180.0 && clearFor180; deg += 15.0)
            {
                var rad = baseAngle + swingSign * deg * Math.PI / 180.0;
                var dirX = Math.Cos(rad);
                var dirY = Math.Sin(rad);

                for (var t = 0; t < width && clearFor180; t++)
                {
                    // Check the tile at the far edge of this panel segment.
                    // offset (t+1) matches the rendered sprite which starts at
                    // the tile edge and covers 'width' full tiles.
                    var checkX = hingeX + (long)Math.Round(dirX * (t + 1));
                    var checkY = hingeY + (long)Math.Round(dirY * (t + 1));

                    if (!state.IsDug(checkX, checkY, absZ))
                    {
                        clearFor180 = false;
                    }
                }
            }
            maxAngle = clearFor180 ? 180f : 90f;
        }
        else
        {
            maxAngle = 90f;
        }

        return new SwingAnalysis
        {
            SwingDirection = bestDirection,
            MaxSwingDegrees = maxAngle,
        };
    }
}
