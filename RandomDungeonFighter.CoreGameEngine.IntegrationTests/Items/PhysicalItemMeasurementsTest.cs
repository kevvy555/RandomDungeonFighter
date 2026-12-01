using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items;

public sealed class PhysicalItemMeasurementsTest
{
    [TestCase(7.8)]
    [TestCase(7800)]
    public void StarterMassAgreesAcrossDerivedCarryContainerAndReload(double storedDensity)
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try
        {
            var seed=GameDataSeeder.CreateSeedDocument();
            var index=seed.Materials.FindIndex(m=>m.Id.Value=="mat_iron");
            var iron=seed.Materials[index];
            seed.Materials[index]=iron with {BaseProps=iron.BaseProps with {Density=storedDensity}};
            var defs=new GameDefinitionStore(seed,new StubPartDefinitionService(
                new PartLibraryStorage(Path.Combine(path,"parts.json")),true),physicalCatalogue:true);
            var character=new Character{Strength=10};
            var weapon=DefaultWeaponCatalog.BuildDefault(defs,character.Id)!;
            var loaded=weapon.ToDto().ToDomain();
            var items=new ItemStorageService();
            items.StoreItem(loaded);
            var derived=new DerivedStatsService(new MaterialAggregationService());
            var stats=derived.ComputeItem(loaded,character,defs);
            var expected=loaded.Parts.Values.Sum(p=>p.Width*p.Height*p.Depth)*
                Math.Pow(PhysicalItemMeasurements.CatalogueMetresPerUnit,3)*7800;
            Assert.That(stats.TotalMass,Is.EqualTo(expected).Within(.0001));
            Assert.That(stats.TotalMass,Is.InRange(.1,10.0));
            Assert.That(character.Strength/stats.HandlingDemand,Is.GreaterThan(defs.Limits.MinHandlingRatioToInitiateAttack));
            Assert.That(stats.WeaponReachTiles,Is.InRange(.5,1.5));
            var container=new ContainerService(items,definitions:defs);
            Assert.That(container.TryGetItemLoad(loaded,out var litres,out var mass),Is.True);
            Assert.That(mass,Is.EqualTo(stats.TotalMass).Within(.0001));
            Assert.That(litres,Is.EqualTo(mass/7800*1000).Within(.0001));
            character.AddOwnedItem(loaded.ItemId);
            CharacterCarryState.Refresh(character,items.GetItem,derived,defs);
            Assert.That(character.CurrentCarryMass,Is.EqualTo(stats.TotalMass).Within(.0001));
            Assert.That(loaded.RootPartId,Is.EqualTo(weapon.RootPartId));
            Assert.That(loaded.Parts[loaded.RootPartId].Height,Is.EqualTo(weapon.Parts[weapon.RootPartId].Height));
        }
        finally{Directory.Delete(path,true);}
    }
}
