using RandomDungeonFighter.Core.Items.Combat;
using RandomDungeonFighter.Core.Items.Crafting;
using RandomDungeonFighter.Core.Items.Derived;
using RandomDungeonFighter.Core.Items.Magic;
using RandomDungeonFighter.Core.Items.Persistence;
using RandomDungeonFighter.Core.Items.Simulation;

namespace RandomDungeonFighter.Core.Items.Facade
{
    public static class ItemSystemFacadeFactory
    {
        public static IItemSystemFacade CreateDefault()
        {
            // Core services
            var materials = new Materials.MaterialAggregationService();
            var derived = new DerivedStatsService(materials);

            var impact = new RandomActiveContactResolver();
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

            return new ItemSystemFacade(
                assembly: assembly,
                derived: derived,
                stress: stress,
                magicTick: magicTick,
                effects: effects,
                serializer: serializer);
        }
    }
}
