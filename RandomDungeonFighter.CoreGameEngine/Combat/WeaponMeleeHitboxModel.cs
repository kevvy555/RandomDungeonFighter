using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public readonly record struct MeleeWeaponPartHitbox(
    EntityId PartId,
    float CenterX,
    float CenterY,
    float HalfWidth,
    float HalfDepth,
    float RotationRadians,
    float ImpactScore);

public readonly record struct MeleeBodyHitbox(
    EntityId CreatureId,
    float CenterX,
    float CenterY,
    float HalfWidth,
    float HalfDepth,
    float RotationRadians);

public sealed class MeleeHitboxDebugSnapshot
{
    public int DepthLevel { get; init; }
    public int DungeonIndex { get; init; }
    public IReadOnlyList<MeleeWeaponPartHitbox> WeaponPartHitboxes { get; init; } = Array.Empty<MeleeWeaponPartHitbox>();
    public IReadOnlyList<MeleeBodyHitbox> DefenderBodyHitboxes { get; init; } = Array.Empty<MeleeBodyHitbox>();
    public IReadOnlyList<EntityId> ContactedDefenderIds { get; init; } = Array.Empty<EntityId>();
}

public static class WeaponMeleeHitboxBuilder
{
    public static IReadOnlyList<MeleeWeaponPartHitbox> BuildFromWeaponParts(
        ItemInstance weapon,
        float weaponOriginWorldX,
        float weaponOriginWorldY,
        float attackerFacingRadians,
        float weaponReachTiles,
        MeleeSwingType swingType)
    {
        if (weapon is null)
            throw new ArgumentNullException(nameof(weapon));
        if (weapon.Parts.Count == 0)
            throw new InvalidOperationException($"Weapon '{weapon.Name}' (Id={weapon.ItemId}) has no parts.");

        var spec = MeleeSwingModel.GetSpec(swingType);
        var maxReach = MathF.Max(0.05f, weaponReachTiles * (float)spec.ReachMultiplier);
        var contactBand = MathF.Max(0.03f, spec.ThicknessTiles);

        // Match CreatureEntity.FacingAngle / GameSessionController: 0 = up (-world Y), clockwise.
        // Forward unit vector is (Sin(theta), -Cos(theta)); right/strafe is (Cos(theta), Sin(theta)).
        var forwardX = MathF.Sin(attackerFacingRadians);
        var forwardY = -MathF.Cos(attackerFacingRadians);
        var sideX = -forwardY;
        var sideY = forwardX;

        // Forward swing: long axis follows facing.
        // Side swing: long axis follows lateral slash direction.
        var longAxisX = swingType == MeleeSwingType.Forward ? forwardX : sideX;
        var longAxisY = swingType == MeleeSwingType.Forward ? forwardY : sideY;
        var crossAxisX = swingType == MeleeSwingType.Forward ? sideX : forwardX;
        var crossAxisY = swingType == MeleeSwingType.Forward ? sideY : forwardY;
        var rotation = MathF.Atan2(longAxisY, longAxisX);

        var hitboxes = new List<MeleeWeaponPartHitbox>(weapon.Parts.Count);
        var metresPerTile = WorldLayoutConstants.DefinitionMetresPerWorldTile;

        foreach (var part in weapon.Parts.Values.OrderBy(p => p.PartId.Value))
        {
            var lengthTiles = MathF.Max(0.03f, (float)(Math.Abs(part.Height * part.Transform.ScaleY) / metresPerTile));
            var widthTiles = MathF.Max(0.03f, (float)(Math.Abs(part.Width * part.Transform.ScaleX) / metresPerTile));

            var localForwardTiles = (float)(part.Transform.Y / metresPerTile);
            var localSideTiles = (float)(part.Transform.X / metresPerTile);

            var centerDistance = Math.Clamp(localForwardTiles + (lengthTiles * 0.5f), spec.MinDistanceTiles, maxReach);
            var centerX = weaponOriginWorldX + longAxisX * centerDistance + crossAxisX * localSideTiles;
            var centerY = weaponOriginWorldY + longAxisY * centerDistance + crossAxisY * localSideTiles;

            var halfLong = MathF.Max(0.015f, lengthTiles * 0.5f);
            var halfCross = MathF.Max(0.015f, (widthTiles * 0.5f) + (contactBand * 0.5f));
            var impactScore = centerDistance + halfLong;

            hitboxes.Add(new MeleeWeaponPartHitbox(
                part.PartId,
                centerX,
                centerY,
                halfLong,
                halfCross,
                rotation,
                impactScore));
        }

        if (hitboxes.Count == 0)
            throw new InvalidOperationException($"Weapon '{weapon.Name}' (Id={weapon.ItemId}) produced no melee hitboxes.");

        return hitboxes;
    }
}
