using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.World.Collision;

/// <summary>
/// A weapon part OBB expressed relative to the wielder's world position (in tile units).
/// Shift by the wielder's (x, y) to get the absolute world-tile OBB centre.
/// </summary>
public readonly record struct PartRelativeObb(
    float RelCenterX,
    float RelCenterY,
    float HalfW,
    float HalfH,
    float RotationRad);

/// <summary>
/// A world-space axis-aligned or oriented bounding box in tile units used as a
/// generic non-tile obstacle shape. Furniture, monster torsos, and any future
/// entity obstacle type converts to this for weapon-wall collision checks.
/// </summary>
public readonly record struct WorldObb(
    float CX,
    float CY,
    float HalfW,
    float HalfH,
    float RotationRad);

/// <summary>
/// Builds per-part weapon OBBs relative to the wielder's position for weapon-wall
/// and weapon-obstacle collision. Uses the same coordinate pipeline as
/// <c>WeaponMeleeHitboxBuilder</c> (grip offset, tile conversion, facing rotation)
/// but without swing arc, melee-specific reach clamping, or impact scoring.
/// </summary>
public static class WeaponWorldObbBuilder
{
    private static readonly IReadOnlyList<PartRelativeObb> EmptyObbs = Array.Empty<PartRelativeObb>();
    private static readonly IReadOnlyList<WorldObb> EmptyObstacles = Array.Empty<WorldObb>();

    private const float MetresPerTile = WorldLayoutConstants.DefinitionMetresPerWorldTile;

    /// <summary>
    /// Builds <see cref="PartRelativeObb"/> values for each physical weapon part.
    /// Each OBB is centred relative to the wielder's world position (tile space) and
    /// oriented by <paramref name="facingRad"/> plus the part's own rotation.
    /// Returns an empty list when the weapon has no parts or all parts have zero size.
    /// </summary>
    /// <param name="handOffsetX">
    /// Tile-space X offset of the grip anchor from the wielder's world position.
    /// When non-zero the OBB centres are shifted so the grip is at the wielder + offset
    /// rather than at the wielder's exact world position.
    /// Pass 0 (default) to keep the grip at the wielder centre (e.g. for monsters).
    /// </param>
    /// <param name="handOffsetY">See <paramref name="handOffsetX"/>.</param>
    /// <param name="weaponWidthScale">
    /// Optional scale factor applied to each part's half-width (across the weapon axis) to simulate
    /// in-hand roll/tilt when the weapon points down into the scene.
    /// Pass 1 (default) for no scaling. Clamped to a small positive value internally so the OBB never
    /// fully collapses. Derive this from <c>cos(weaponHoldTiltRadians)</c>, matching the visual renderer.
    /// </param>
    /// <param name="weaponLengthScale">
    /// Optional scale factor applied to each part's half-height (depth along weapon axis) to simulate
    /// foreshortening when the arm is pitched toward the facing direction.
    /// Pass 1 (default) for no scaling. Clamped to a small positive value internally so the OBB never
    /// fully collapses. Derive this from <c>cos(totalArmPitchRadians)</c> at the impact moment,
    /// identical to the formula used by the visual renderer.
    /// </param>
    /// <param name="weaponAnimationRotationOffsetRad">
    /// Optional in-plane animation rotation offset (radians) applied at the hand/arm level.
    /// This is added to <paramref name="facingRad"/> so OBB orientation tracks weapon animation.
    /// Pass 0 (default) when no animation offset is active.
    /// </param>
    public static IReadOnlyList<PartRelativeObb> BuildRelativePartObbs(
        ItemInstance weapon,
        IDefinitionStore? defs,
        float facingRad,
        float handOffsetX = 0f,
        float handOffsetY = 0f,
        float weaponWidthScale = 1f,
        float weaponLengthScale = 1f,
        float weaponAnimationRotationOffsetRad = 0f)
    {
        if (weapon is null || weapon.Parts.Count == 0)
            return EmptyObbs;

        var effectiveFacingRad = facingRad + weaponAnimationRotationOffsetRad;

        WeaponAssemblyLayout.TryResolvePrimaryGripItemSpaceMetres(
            weapon, defs, out var gripX, out var gripY);

        var result = new List<PartRelativeObb>(weapon.Parts.Count);

        foreach (var part in weapon.Parts.Values)
        {
            var clampedWidthScale = (float)Math.Max(weaponWidthScale, 1e-4);
            var hw = (float)(Math.Abs(part.Width * part.Transform.ScaleX) * 0.5 / MetresPerTile) * clampedWidthScale;
            var clampedScale = (float)Math.Max(weaponLengthScale, 1e-4);
            var hh = (float)(Math.Abs(part.Height * part.Transform.ScaleY) * 0.5 / MetresPerTile) * clampedScale;

            if (hw < 1e-4f && hh < 1e-4f)
                continue;

            var dmx = (float)(part.Transform.X - gripX);
            var dmy = (float)(part.Transform.Y - gripY);

            var dTilesX = dmx / MetresPerTile * clampedWidthScale;
            // Scale the along-weapon (item Y) component of the centre offset so the OBB
            // centre tracks with the foreshortened tip, not the full-reach position.
            var dTilesY = dmy / MetresPerTile * clampedScale;

            WeaponAssemblyLayout.RotateItemDeltaToWorldTiles(
                dTilesX, dTilesY, effectiveFacingRad, out var worldDx, out var worldDy);

            var partRotRad = (float)(part.Transform.RotationDeg * (Math.PI / 180.0));
            var obbRot = effectiveFacingRad + partRotRad;

            result.Add(new PartRelativeObb(handOffsetX + worldDx, handOffsetY + worldDy, hw, hh, obbRot));
        }

        return result.Count > 0 ? result : EmptyObbs;
    }

    /// <summary>
    /// Converts a <see cref="PartRelativeObb"/> to an absolute <see cref="WorldObb"/>
    /// at the given base position.
    /// </summary>
    public static WorldObb ToWorldObb(in PartRelativeObb rel, float baseCX, float baseCY) =>
        new(baseCX + rel.RelCenterX, baseCY + rel.RelCenterY, rel.HalfW, rel.HalfH, rel.RotationRad);

    /// <summary>
    /// Computes the 4 rotated corner positions of an OBB in world tile space.
    /// </summary>
    public static void GetCorners(
        float cx, float cy, float hw, float hh, float rotRad,
        out (float X, float Y) c0, out (float X, float Y) c1,
        out (float X, float Y) c2, out (float X, float Y) c3)
    {
        var cos = MathF.Cos(rotRad);
        var sin = MathF.Sin(rotRad);

        var ax = cos * hw;
        var ay = sin * hw;
        var bx = -sin * hh;
        var by = cos * hh;

        c0 = (cx + ax + bx, cy + ay + by);
        c1 = (cx - ax + bx, cy - ay + by);
        c2 = (cx - ax - bx, cy - ay - by);
        c3 = (cx + ax - bx, cy + ay - by);
    }

    /// <summary>
    /// Returns true if all 4 corners of the weapon part OBB (centred at
    /// <c>(baseCX + obb.RelCenterX, baseCY + obb.RelCenterY)</c>) are on walkable tiles
    /// according to <paramref name="tileFloorCheck"/>.
    /// </summary>
    public static bool IsObbClearOfTiles(
        float baseCX, float baseCY,
        in PartRelativeObb obb,
        Func<int, int, bool> tileFloorCheck)
    {
        var cx = baseCX + obb.RelCenterX;
        var cy = baseCY + obb.RelCenterY;

        GetCorners(cx, cy, obb.HalfW, obb.HalfH, obb.RotationRad,
            out var c0, out var c1, out var c2, out var c3);

        return tileFloorCheck((int)MathF.Floor(c0.X), (int)MathF.Floor(c0.Y))
            && tileFloorCheck((int)MathF.Floor(c1.X), (int)MathF.Floor(c1.Y))
            && tileFloorCheck((int)MathF.Floor(c2.X), (int)MathF.Floor(c2.Y))
            && tileFloorCheck((int)MathF.Floor(c3.X), (int)MathF.Floor(c3.Y));
    }

    /// <summary>
    /// Returns true if none of the weapon part OBBs (at baseCX/Y) intersect any
    /// <see cref="WorldObb"/> obstacle using SAT OBB-OBB intersection.
    /// </summary>
    public static bool IsWeaponClearOfObstacles(
        float baseCX, float baseCY,
        IReadOnlyList<PartRelativeObb> obbs,
        IReadOnlyList<WorldObb> obstacles)
    {
        if (obstacles.Count == 0)
            return true;

        foreach (var obb in obbs)
        {
            var wx = baseCX + obb.RelCenterX;
            var wy = baseCY + obb.RelCenterY;

            foreach (var obs in obstacles)
            {
                if (ObbCollision2D.Intersects(
                    wx, wy, obb.HalfW, obb.HalfH, obb.RotationRad,
                    obs.CX, obs.CY, obs.HalfW, obs.HalfH, obs.RotationRad))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Returns true if all weapon part OBBs (at baseCX/Y) are clear of both tile walls
    /// and entity obstacles. Use the <paramref name="tileFloorCheck"/> delegate to
    /// abstract the underlying tile system (works with <see cref="SegmentWorld"/> tile
    /// floor checks and <c>VoxelGeometryState</c>-based checks without coupling to either).
    /// </summary>
    public static bool IsWeaponClear(
        float baseCX, float baseCY,
        IReadOnlyList<PartRelativeObb> obbs,
        Func<int, int, bool> tileFloorCheck,
        IReadOnlyList<WorldObb>? obstacles = null)
    {
        var obs = obstacles ?? EmptyObstacles;

        foreach (var obb in obbs)
        {
            if (!IsObbClearOfTiles(baseCX, baseCY, obb, tileFloorCheck))
                return false;
        }

        return IsWeaponClearOfObstacles(baseCX, baseCY, obbs, obs);
    }
}
