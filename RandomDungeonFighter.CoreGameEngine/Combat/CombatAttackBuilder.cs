using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Combat
{
    /// <summary>
    /// Builds an <see cref="AttackDefinition"/> from a weapon, its pre-computed derived stats,
    /// and the attacker's stats. Uses <see cref="CombatContactPartSelector"/> to pick the
    /// striking part and reads the per-part combat profile from <see cref="ItemDerivedStats.DamagePotentialByPart"/>.
    /// </summary>
    public sealed class CombatAttackBuilder
    {
        private readonly CombatContactPartSelector _contactSelector;
        private readonly IDerivedStatsService _derivedStats;

        public CombatAttackBuilder(CombatContactPartSelector contactSelector, IDerivedStatsService derivedStats)
        {
            _contactSelector = contactSelector ?? throw new ArgumentNullException(nameof(contactSelector));
            _derivedStats = derivedStats ?? throw new ArgumentNullException(nameof(derivedStats));
        }

        /// <summary>
        /// Constructs an <see cref="AttackDefinition"/> for a creature-vs-creature attack.
        /// </summary>
        public CombatAttackResult Build(
            ItemInstance weapon,
            ICreatureStats attacker,
            IDefinitionStore defs,
            int contactRoll)
        {
            var derived = _derivedStats.ComputeItem(weapon, attacker, defs);
            var contactPartId = _contactSelector.SelectContactPart(weapon, defs, contactRoll);
            return BuildForResolvedContactPart(weapon, attacker, defs, derived, contactPartId);
        }

        /// <summary>
        /// Builds an attack for an explicit contacting part chosen by external collision logic.
        /// </summary>
        public CombatAttackResult BuildForContactPart(
            ItemInstance weapon,
            ICreatureStats attacker,
            IDefinitionStore defs,
            EntityId contactPartId)
        {
            var derived = _derivedStats.ComputeItem(weapon, attacker, defs);
            return BuildForResolvedContactPart(weapon, attacker, defs, derived, contactPartId);
        }

        private static CombatAttackResult BuildForResolvedContactPart(
            ItemInstance weapon,
            ICreatureStats attacker,
            IDefinitionStore defs,
            ItemDerivedStats derived,
            EntityId contactPartId)
        {
            double rawDamage;
            double surfaceHardness;
            WeaponType weaponType;

            if (derived.DamagePotentialByPart != null &&
                derived.DamagePotentialByPart.TryGetValue(contactPartId, out var profile))
            {
                rawDamage = profile.Damage;
                surfaceHardness = profile.SurfaceHardness;
                weaponType = profile.DamageType;
            }
            else
            {
                rawDamage = derived.DamagePotential;
                surfaceHardness = 0.0;
                weaponType = WeaponType.Blunt;
            }

            var effectiveStrengthMul = attacker.BloodStrengthMultiplier;
            var finalRawDamage = rawDamage * effectiveStrengthMul;

            var weaponMassKg = derived.TotalMass > 1e-6
                ? derived.TotalMass
                : WeaponImpactFallbacks.MassKgForWeaponType(weaponType);
            weaponMassKg = Math.Max(weaponMassKg, 0.01);

            var contactVolumeM3 = ResolveContactVolumeM3(weapon, contactPartId, defs, weaponType);

            var strikeIntensity = Math.Sqrt(Math.Max(finalRawDamage, 0.0))
                * Math.Max(effectiveStrengthMul, 0.1)
                * Math.Max(weaponMassKg, 0.25);

            var attack = new AttackDefinition
            {
                RawDamage = finalRawDamage,
                StrikeIntensity = strikeIntensity,
                WeaponSurfaceHardness = surfaceHardness,
                WeaponType = weaponType,
                WeaponMass = weaponMassKg,
                WeaponContactVolume = contactVolumeM3
            };

            return new CombatAttackResult(attack, contactPartId, derived, weapon.ItemId);
        }

        private static double ResolveContactVolumeM3(
            ItemInstance weapon,
            EntityId contactPartId,
            IDefinitionStore defs,
            WeaponType weaponType)
        {
            if (weapon.Parts.TryGetValue(contactPartId, out var contactPart))
            {
                var v = contactPart.Volume;
                if (v > 1e-12)
                    return WeaponImpactFallbacks.ClampContactVolume(v);

                if (defs.TryGetPart(contactPart.DefinitionId, out var partDef))
                {
                    var fromDef = partDef.DefaultWidth * partDef.DefaultHeight * partDef.DefaultDepth;
                    if (fromDef > 1e-12)
                        return WeaponImpactFallbacks.ClampContactVolume(fromDef);
                }
            }

            return WeaponImpactFallbacks.ContactVolumeM3ForWeaponType(weaponType);
        }

        /// <summary>
        /// Computes only the <see cref="ItemDerivedStats"/> for a weapon without selecting
        /// a contact part or building an <see cref="AttackDefinition"/>. Useful for reading
        /// <see cref="ItemDerivedStats.HandlingDemand"/> or <see cref="ItemDerivedStats.WeaponReachTiles"/>
        /// without committing to a strike.
        /// </summary>
        public ItemDerivedStats? ComputeDerivedOnly(
            ItemInstance weapon,
            ICreatureStats wielder,
            IDefinitionStore defs)
        {
            return _derivedStats.ComputeItem(weapon, wielder, defs);
        }
    }

    /// <summary>
    /// Result of <see cref="CombatAttackBuilder.Build"/>, bundling the attack definition
    /// with the contact-part selection and derived stats for downstream consumers.
    /// </summary>
    public sealed record CombatAttackResult(
        AttackDefinition Attack,
        EntityId ContactPartId,
        ItemDerivedStats DerivedStats,
        EntityId WeaponId = default);
}
