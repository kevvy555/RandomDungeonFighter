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
        /// <param name="weapon">The weapon item being swung.</param>
        /// <param name="attacker">The creature performing the attack.</param>
        /// <param name="defs">Definition store for part/material lookups.</param>
        /// <param name="contactRoll">External roll for deterministic contact-part selection.</param>
        /// <returns>
        /// A <see cref="CombatAttackResult"/> containing the built <see cref="AttackDefinition"/>,
        /// the selected contact part, and the pre-computed derived stats used.
        /// </returns>
        public CombatAttackResult Build(
            ItemInstance weapon,
            ICreatureStats attacker,
            IDefinitionStore defs,
            int contactRoll,EntityId? physicalContactPart=null)
        {
            if(physicalContactPart is { } explicitPart&&!CombatContactPartSelector.IsPhysicalContactPart(weapon,defs,explicitPart))
                throw new ArgumentException("Invalid physical contact component.",nameof(physicalContactPart));
            var derived = _derivedStats.ComputeItem(weapon, attacker, defs);
            var contactPartId = physicalContactPart??_contactSelector.SelectContactPart(weapon, defs, contactRoll);

            // Resolve per-part profile; fall back to whole-weapon DamagePotential with Blunt/0 hardness.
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
                // Fallback: use whole-weapon damage potential, default type.
                rawDamage = derived.DamagePotential;
                surfaceHardness = 0.0;
                weaponType = WeaponType.Blunt;
            }

            // Scale by effective strength (BloodStrengthMultiplier).
            var effectiveStrengthMul = attacker.BloodStrengthMultiplier;
            var strikeIntensity = effectiveStrengthMul;

            var attack = new AttackDefinition
            {
                RawDamage = rawDamage * effectiveStrengthMul,
                StrikeIntensity = strikeIntensity,
                WeaponSurfaceHardness = surfaceHardness,
                WeaponType = weaponType
            };

            return new CombatAttackResult(attack, contactPartId, derived, weapon.ItemId);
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
