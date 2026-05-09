using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
{
    public static class ItemSystemFacadeFactory
    {
        public static IItemSystemFacade CreateDefault()
        {
            // Core services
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

            // Phase 4 services
            var stamina = new StaminaService();
            var durability = new DurabilityService(materials);
            var stressSolver = new StressSolver(stress, validation);
            var magicFlow = new MagicFlowSolver();
            var instability = new InstabilityEngine();
            var cascade = new DetachCascadeService(materials, detach, validation);
            var effectsBuilder = new EffectsContextBuilder(derived);
            var combat = new CombatResolutionService(
                derived, impact, effects, stressSolver, magicFlow,
                durability, instability, cascade, stamina, effectsBuilder);

            return new ItemSystemFacade(
                assembly: assembly,
                derived: derived,
                stress: stress,
                magicTick: magicTick,
                effects: effects,
                serializer: serializer,
                combat: combat,
                durability: durability,
                stamina: stamina);
        }

        /// <summary>
        /// Creates a <see cref="MiningSwingOrchestrator"/> wired to all required services.
        /// The caller must supply the <see cref="IDefinitionStore"/> because it is
        /// game-session-specific (not a singleton).
        /// </summary>
        public static IMiningSwingOrchestrator CreateMiningOrchestrator(IDefinitionStore defs, IDerivedStatsService? derivedOverride = null)
        {
            var materials = new Materials.MaterialAggregationService();
            var derived = derivedOverride ?? new DerivedStatsService(materials);

            var impact = new CombatContactPartSelector();
            var validation = new Validation.ValidationService();

            var lifeforce = new LifeforceService();
            var dep = new MagicDependencyService();
            var reinforce = new MagicalReinforcementService(materials, lifeforce);
            var assembly = new Crafting.ItemAssemblyService();

            var detach = new DetachmentService();
            var stress = new StructuralStressService(impact, derived, materials, detach, reinforce, dep);
            var magicTick = new MagicCollapseService(lifeforce, assembly, dep);

            var effects = new EffectsEngine();
            var stamina = new StaminaService();
            var durability = new DurabilityService(materials);
            var instability = new InstabilityEngine();
            var cascade = new DetachCascadeService(materials, detach, validation);
            var effectsBuilder = new EffectsContextBuilder(derived);

            var combatDamage = new MiningDamageService(defs, derived);

            return new MiningSwingOrchestrator(
                defs, derived, stamina, effects, stress,
                durability, instability, cascade, magicTick,
                impact, validation, combatDamage, effectsBuilder);
        }
    }
}
