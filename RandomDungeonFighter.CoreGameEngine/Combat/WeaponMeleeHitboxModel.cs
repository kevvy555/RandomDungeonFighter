using System;

using System.Collections.Generic;

using System.Linq;

using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

using RandomDungeonFighter.CoreGameEngine.Items.Common;

using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

using RandomDungeonFighter.CoreGameEngine.Items.Instances;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;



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
    /// <param name="weaponLengthScale">
    /// Optional scale factor applied to each part's length along the weapon axis to simulate
    /// foreshortening when the arm is pitched toward the facing direction.
    /// Pass 1 (default) for no scaling. Derive from <c>cos(totalArmPitchRadians)</c> at the impact moment,
    /// matching the visual renderer formula. The existing minimum-clamp on <c>lengthTiles</c> ensures
    /// the OBB never fully collapses to zero.
    /// </param>

    public static IReadOnlyList<MeleeWeaponPartHitbox> BuildFromWeaponParts(

        ItemInstance weapon,

        float weaponOriginWorldX,

        float weaponOriginWorldY,

        float attackerFacingRadians,

        float weaponReachTiles,

        MeleeSwingShape shape,

        MeleeShapeGeometry spec,

        IDefinitionStore? defs = null,

        float weaponLengthScale = 1f)

    {

        if (weapon is null)

            throw new ArgumentNullException(nameof(weapon));

        if (weapon.Parts.Count == 0)

            throw new InvalidOperationException($"Weapon '{weapon.Name}' (Id={weapon.ItemId}) has no parts.");



        var maxReach = MathF.Max(0.05f, weaponReachTiles * (float)spec.ReachMultiplier);

        var contactBand = MathF.Max(0.03f, spec.ThicknessTiles);



        var forwardX = MathF.Sin(attackerFacingRadians);

        var forwardY = -MathF.Cos(attackerFacingRadians);

        var sideX = -forwardY;

        var sideY = forwardX;



        var longAxisX = shape == MeleeSwingShape.Side ? sideX : forwardX;

        var longAxisY = shape == MeleeSwingShape.Side ? sideY : forwardY;



        WeaponAssemblyLayout.TryResolvePrimaryGripItemSpaceMetres(weapon, defs, out var gripX, out var gripY);



        var metresPerTile = WorldLayoutConstants.DefinitionMetresPerWorldTile;

        var hitboxes = new List<MeleeWeaponPartHitbox>(weapon.Parts.Count);



        var clampedLengthScale = MathF.Max(weaponLengthScale, 1e-4f);

        foreach (var part in weapon.Parts.Values.OrderBy(p => p.PartId.Value))

        {

            // Compute raw (unscaled) length so we can apply scale after Max to avoid the
            // contact-band masking the foreshortening when scaled length < band+width.

            var lengthTilesFull = MathF.Max(0.03f, (float)(Math.Abs(part.Height * part.Transform.ScaleY) / metresPerTile));

            var widthTiles = MathF.Max(0.03f, (float)(Math.Abs(part.Width * part.Transform.ScaleX) / metresPerTile));



            var dmx = part.Transform.X - gripX;

            var dmy = part.Transform.Y - gripY;

            var dTilesX = (float)(dmx / metresPerTile);

            // Scale the along-weapon (item Y) component of the centre offset so the OBB

            // centre tracks with the foreshortened tip, not the full-reach position.

            var dTilesY = (float)(dmy / metresPerTile) * clampedLengthScale;

            WeaponAssemblyLayout.RotateItemDeltaToWorldTiles(dTilesX, dTilesY, attackerFacingRadians, out var worldDx, out var worldDy);



            var centerX = weaponOriginWorldX + worldDx;

            var centerY = weaponOriginWorldY + worldDy;



            // Derive halfAlong from full dimensions first, then apply the scale so the
            // contact-band (halfExtentB) cannot mask the foreshortening.

            var halfExtentAFull = MathF.Max(0.015f, lengthTilesFull * 0.5f);

            var halfExtentB = MathF.Max(0.015f, (widthTiles * 0.5f) + (contactBand * 0.5f));

            var halfAlongFull = MathF.Max(halfExtentAFull, halfExtentB);

            var halfAcross = MathF.Min(halfExtentAFull, halfExtentB);

            var halfAlong = halfAlongFull * clampedLengthScale;



            var radDx = centerX - weaponOriginWorldX;

            var radDy = centerY - weaponOriginWorldY;

            var rLenSq = radDx * radDx + radDy * radDy;

            float rotation;

            if (rLenSq > 1e-8f)

                rotation = NormalizeAngleRadians(MathF.Atan2(radDy, radDx));

            else

            {

                var baseSwingRotation = MathF.Atan2(longAxisY, longAxisX);

                var partRotRad = (float)(part.Transform.RotationDeg * (Math.PI / 180.0));

                rotation = NormalizeAngleRadians(baseSwingRotation + partRotRad);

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


