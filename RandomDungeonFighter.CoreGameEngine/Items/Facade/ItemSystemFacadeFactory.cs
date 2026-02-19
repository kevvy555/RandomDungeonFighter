using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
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
