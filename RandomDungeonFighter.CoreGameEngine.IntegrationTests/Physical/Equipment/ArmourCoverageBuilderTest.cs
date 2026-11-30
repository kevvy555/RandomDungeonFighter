using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Equipment;

public sealed class ArmourCoverageBuilderTest
{
    [Test]
    public void ReequipRetainsDamageAndReplacesPriorBodyMapping()
    {
        var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var definitions=new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(),
                new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(folder,"parts.json"))));
            var builder=new ArmourCoverageBuilder(definitions);
            var part=new ItemPartComponent(EntityId.New(),new("armour_chestplate"),new("mat_iron"),50,50,
                Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.4,.6,.05);
            var item=new ItemInstance(new SchemaVersion(1),definitions.DefinitionVersion,EntityId.New(),part.PartId);
            item.Parts.Add(part.PartId,part);
            var a=new BodyPartComponent(EntityId.New(),new("torso"),BodyPartType.Torso,.4,.6,.2);
            var b=new BodyPartComponent(EntityId.New(),new("torso"),BodyPartType.Torso,.4,.6,.2);
            Assert.That(builder.BuildCoverage(item,a,part.PartId),Is.True);
            var coverage=item.ArmourCoverage!.Single();
            coverage.Durability=coverage.MaxDurability*.4f;
            Assert.That(builder.BuildCoverage(item,b,part.PartId),Is.True);
            var remapped=item.ArmourCoverage.Single();
            Assert.That(remapped.BodyPartId,Is.EqualTo(b.ComponentId));
            Assert.That(remapped.Durability/remapped.MaxDurability,Is.EqualTo(.4f).Within(1e-6));
            Assert.That(builder.BuildCoverage(item,b,part.PartId),Is.True);
            Assert.That(item.ArmourCoverage,Has.Count.EqualTo(1));
            Assert.That(item.ArmourCoverage.Single().Durability/item.ArmourCoverage.Single().MaxDurability,
                Is.EqualTo(.4f).Within(1e-6));
        }
        finally{Directory.Delete(folder,true);}
    }
}
