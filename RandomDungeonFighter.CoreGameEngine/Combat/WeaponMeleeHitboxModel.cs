using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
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
    /// <summary>
    /// Builds per-part melee OBBs from assembly layout: union-centred part positions relative to primary grip,
    /// rotated into world tiles by <paramref name="attackerFacingRadians"/> (same convention as <see cref="CreatureEntity.FacingAngle"/>).
    /// </summary>
    /// <param name="defs">Optional definition store for part extents and grip anchors; when null, extents fall back to instance dimensions and grip falls back to union bottom-centre.</param>
    /// <param name="swingTimelinePhase01">When set with <see cref="CombatMotionSettings.UseCombatChannelForWeapon"/>, applies sampled weapon assembly rotation around the grip.</param>
    public static IReadOnlyList<MeleeWeaponPartHitbox> BuildFromWeaponParts(
        ItemInstance weapon,
        float weaponOriginWorldX,
        float weaponOriginWorldY,
        float attackerFacingRadians,
        float weaponReachTiles,
        MeleeSwingType swingType,
        IDefinitionStore? defs = null,
        float? swingTimelinePhase01 = null)
    {
        if (weapon is null)
            throw new ArgumentNullException(nameof(weapon));
        if (weapon.Parts.Count == 0)
            throw new InvalidOperationException($"Weapon '{weapon.Name}' (Id={weapon.ItemId}) has no parts.");

        var spec = MeleeSwingModel.GetSpec(swingType);
        var maxReach = MathF.Max(0.05f, weaponReachTiles * (float)spec.ReachMultiplier);
        var contactBand = MathF.Max(0.03f, spec.ThicknessTiles);

        // Match CreatureEntity.FacingAngle / GameSessionController: 0 = up (-world Y), clockwise.
        var forwardX = MathF.Sin(attackerFacingRadians);
        var forwardY = -MathF.Cos(attackerFacingRadians);
        var sideX = -forwardY;
        var sideY = forwardX;

        var longAxisX = swingType == MeleeSwingType.Forward || swingType == MeleeSwingType.Whirl ? forwardX : sideX;
        var longAxisY = swingType == MeleeSwingType.Forward || swingType == MeleeSwingType.Whirl ? forwardY : sideY;

        WeaponAssemblyLayout.TryResolvePrimaryGripItemSpaceMetres(weapon, defs, out var gripX, out var gripY);

        var weaponChannelDelta = 0f;
        if (CombatMotionSettings.UseCombatChannelForWeapon && swingTimelinePhase01 is { } phase)
        {
            weaponChannelDelta = CombatPoseSampler.SampleWeaponAssemblyRotationDeltaRadians(swingType, phase);
            CombatMotionTelemetry.RecordWeaponChannelSampleApplied(weaponChannelDelta);
        }

        var metresPerTile = WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var hitboxes = new List<MeleeWeaponPartHitbox>(weapon.Parts.Count);
        var cosW = MathF.Cos(weaponChannelDelta);
        var sinW = MathF.Sin(weaponChannelDelta);

        // During whirl, reach clamps follow the weapon sweep direction (forward rotated by channel delta).
        if (swingType == MeleeSwingType.Whirl)
        {
            longAxisX = forwardX * cosW - forwardY * sinW;
            longAxisY = forwardX * sinW + forwardY * cosW;
        }

        foreach (var part in weapon.Parts.Values.OrderBy(p => p.PartId.Value))
        {
            var lengthTiles = MathF.Max(0.03f, (float)(Math.Abs(part.Height * part.Transform.ScaleY) / metresPerTile));
            var widthTiles = MathF.Max(0.03f, (float)(Math.Abs(part.Width * part.Transform.ScaleX) / metresPerTile));

            var dmx = part.Transform.X - gripX;
            var dmy = part.Transform.Y - gripY;
            var dTilesX = (float)(dmx / metresPerTile);
            var dTilesY = (float)(dmy / metresPerTile);
            WeaponAssemblyLayout.RotateItemDeltaToWorldTiles(dTilesX, dTilesY, attackerFacingRadians, out var worldDx, out var worldDy);

            var centerX = weaponOriginWorldX + worldDx;
            var centerY = weaponOriginWorldY + worldDy;

            if (weaponChannelDelta != 0f)
            {
                var rdx = centerX - weaponOriginWorldX;
                var rdy = centerY - weaponOriginWorldY;
                centerX = weaponOriginWorldX + rdx * cosW - rdy * sinW;
                centerY = weaponOriginWorldY + rdx * sinW + rdy * cosW;
            }

            var halfExtentA = MathF.Max(0.015f, lengthTiles * 0.5f);
            var halfExtentB = MathF.Max(0.015f, (widthTiles * 0.5f) + (contactBand * 0.5f));
            var halfAlong = MathF.Max(halfExtentA, halfExtentB);
            var halfAcross = MathF.Min(halfExtentA, halfExtentB);

            var radDx = centerX - weaponOriginWorldX;
            var radDy = centerY - weaponOriginWorldY;
            var rLenSq = radDx * radDx + radDy * radDy;
            float rotation;
            // Centers already include channel rotation around the grip; do not add weaponChannelDelta again here.
            if (rLenSq > 1e-8f)
                rotation = NormalizeAngleRadians(MathF.Atan2(radDy, radDx));
            else
            {
                var baseSwingRotation = MathF.Atan2(longAxisY, longAxisX);
                var partRotRad = (float)(part.Transform.RotationDeg * (Math.PI / 180.0));
                rotation = NormalizeAngleRadians(baseSwingRotation + partRotRad + weaponChannelDelta);
            }

            var wdx = centerX - weaponOriginWorldX;
            var wdy = centerY - weaponOriginWorldY;
            var reachComp = wdx * longAxisX + wdy * longAxisY;
            var centerDistance = Math.Clamp(reachComp, spec.MinDistanceTiles - halfAlong, maxReach - halfAlong);
            var impactScore = centerDistance + halfAlong;

            hitboxes.Add(new MeleeWeaponPartHitbox(
                part.PartId,
                centerX,
                centerY,
                halfAlong,
                halfAcross,
                rotation,
                impactScore));
        }

        if (hitboxes.Count == 0)
            throw new InvalidOperationException($"Weapon '{weapon.Name}' (Id={weapon.ItemId}) produced no melee hitboxes.");

        return hitboxes;
    }

    private static float NormalizeAngleRadians(float a)
    {
        const float twoPi = MathF.PI * 2f;
        a %= twoPi;
        if (a < -MathF.PI) a += twoPi;
        if (a > MathF.PI) a -= twoPi;
        return a;
    }
}
