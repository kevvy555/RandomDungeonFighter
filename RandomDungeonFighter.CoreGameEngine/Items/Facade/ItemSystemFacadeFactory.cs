using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
{
    public static class ItemSystemFacadeFactory
    {
        public static IItemSystemFacade CreateDefault()
        {
            var materials = new Materials.MaterialAggregationService();
            var derived = new DerivedStatsService(materials);

            var impact = new CombatContactPartSelector();
            var validation = new Validation.ValidationService();
            var assembly = new Crafting.ItemAssemblyService();

            var lifeforce = new LifeforceService();
            var dep = new MagicDependencyService();
            var reinforce = new MagicalReinforcementService(materials, lifeforce);

            var detach = new DetachmentService();
            var stress = new StructuralStressService(impact, derived, materials, detach, reinforce, dep);
            var magicTick = new MagicCollapseService(lifeforce, assembly, dep);

            var effects = new EffectsEngine();
            var serializer = new ItemSerializer();
            var stamina = new StaminaService();
            var durability = new DurabilityService(materials);

            return new ItemSystemFacade(
                assembly: assembly,
                derived: derived,
                stress: stress,
                magicTick: magicTick,
                effects: effects,
                serializer: serializer,
                durability: durability,
                stamina: stamina);
        }

        /// <summary>
        /// Creates a <see cref="MiningSwingOrchestrator"/> wired to all required services.
        /// </summary>
        public static IMiningSwingOrchestrator CreateMiningOrchestrator(
            IDefinitionStore defs,
            IDerivedStatsService? derivedOverride = null)
        {
            var materials = new Materials.MaterialAggregationService();
            var derived = derivedOverride ?? new DerivedStatsService(materials);
            var tuning = CombatTuning.Default;

            var impact = new CombatContactPartSelector();
            var contactSelector = new WeaponContactSelector(impact);
            var validation = new Validation.ValidationService();

            var lifeforce = new LifeforceService();
            var dep = new MagicDependencyService();
            var reinforce = new MagicalReinforcementService(materials, lifeforce);
            var assembly = new Crafting.ItemAssemblyService();

            var detach = new DetachmentService();
            var stress = new StructuralStressService(impact, derived, materials, detach, reinforce, dep, tuning);
            var magicTick = new MagicCollapseService(lifeforce, assembly, dep);

            var effects = new EffectsEngine();
            var stamina = new StaminaService();
            var durability = new DurabilityService(materials, tuning);
            var instability = new InstabilityEngine();
            var cascade = new DetachCascadeService(materials, detach, validation, tuning);
            var weaponImpact = new WeaponImpactPipeline(
                stress, durability, instability, cascade, validation, magicTick, tuning);
            var effectsBuilder = new EffectsContextBuilder(derived);
            var combatDamage = new MiningDamageService(defs, derived);

            return new MiningSwingOrchestrator(
                defs, derived, stamina, effects, weaponImpact, contactSelector,
                combatDamage, effectsBuilder, tuning);
        }

        /// <summary>
        /// Weapon impact pipeline for creature melee (no magic passive tick per hit).
        /// </summary>
        public static WeaponImpactPipeline CreateWeaponImpactPipeline(
            IDefinitionStore defs,
            IDerivedStatsService? derivedOverride = null)
        {
            var materials = new Materials.MaterialAggregationService();
            var derived = derivedOverride ?? new DerivedStatsService(materials);
            var tuning = CombatTuning.Default;
            var impact = new CombatContactPartSelector();
            var validation = new Validation.ValidationService();
            var lifeforce = new LifeforceService();
            var dep = new MagicDependencyService();
            var reinforce = new MagicalReinforcementService(materials, lifeforce);
            var detach = new DetachmentService();
            var stress = new StructuralStressService(impact, derived, materials, detach, reinforce, dep, tuning);
            var durability = new DurabilityService(materials, tuning);
            var instability = new InstabilityEngine();
            var cascade = new DetachCascadeService(materials, detach, validation, tuning);

            return new WeaponImpactPipeline(
                stress, durability, instability, cascade, validation, magicTick: null, tuning);
        }
    }
}
