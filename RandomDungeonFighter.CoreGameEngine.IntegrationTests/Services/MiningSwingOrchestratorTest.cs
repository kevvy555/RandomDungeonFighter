using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services;

public sealed class MiningSwingOrchestratorTest
{
    [Test]
    public void AcceptedMeleeContactUsesProvidedDamageAndDoesNotChargeStaminaAgain()
    {
        var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var parts=new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(folder,"parts.json")));
            var defs=new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(),parts);
            var partDef=parts.GetAllPartDefs().First(p=>p.Category==PartCategory.Structural);
            var part=new ItemPartComponent(EntityId.New(),partDef.Id,new("mat_iron"),50,50,
                Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.1,.2,.1,_=>1000);
            var weapon=new ItemInstance(new SchemaVersion(1),defs.DefinitionVersion,EntityId.New(),part.PartId)
                {LifecycleState=ItemLifecycleState.Finalized};
            weapon.Parts.Add(part.PartId,part);
            var attacker=new Character{Strength=10,StaminaCurrent=20,StaminaMax=100};
            var defender=new Character();
            var attack=new AttackDefinition{RawDamage=12,StrikeIntensity=.6,WeaponType=WeaponType.Blunt};
            var result=ItemSystemFacadeFactory.CreateMiningOrchestrator(defs).ExecuteSwing(
                new(attacker,weapon,new("mat_iron"),1,17,new(defender,attack,part.PartId)));
            Assert.That(result.Succeeded,Is.True);
            Assert.That(result.StaminaCost,Is.Zero);
            Assert.That(attacker.StaminaCurrent,Is.EqualTo(20));
            Assert.That(result.EffectiveDamage,Is.EqualTo(12));
            Assert.That(part.Durability.Current01,Is.LessThan(1));
            Assert.That(defender.IsDead,Is.False);
        }
        finally{Directory.Delete(folder,true);}
    }

    [Test]
    public void WitnessedEnvironmentalPartIsUsedForWearAndInvalidContactDoesNotSpendStamina()
    {
        var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var parts=new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(folder,"parts.json")));
            var defs=new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(),parts);
            var partDef=parts.GetAllPartDefs().First(p=>p.Category==PartCategory.Structural);
            ItemPartComponent Part()=>new(EntityId.New(),partDef.Id,new("mat_iron"),50,50,
                Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.1,.2,.1,_=>1000);
            var root=Part();var striking=Part();
            var weapon=new ItemInstance(new SchemaVersion(1),defs.DefinitionVersion,EntityId.New(),root.PartId)
                {LifecycleState=ItemLifecycleState.Finalized};
            weapon.Parts.Add(root.PartId,root);weapon.Parts.Add(striking.PartId,striking);
            var attacker=new Character{Strength=100,StaminaCurrent=100,StaminaMax=100};
            var service=ItemSystemFacadeFactory.CreateMiningOrchestrator(defs);
            var request=new MiningSwingRequest(attacker,weapon,new("mat_iron"),1,17)
                {PhysicalContactPartId=EntityId.New()};
            var blocked=service.ExecuteSwing(request);
            Assert.That(blocked.BlockReason,Is.EqualTo(SwingBlockReason.InvalidContactPart));
            Assert.That(attacker.StaminaCurrent,Is.EqualTo(100));
            Assert.That(root.Durability.Current01,Is.EqualTo(1));
            Assert.That(striking.Durability.Current01,Is.EqualTo(1));
            var result=service.ExecuteSwing(request with {PhysicalContactPartId=striking.PartId});
            Assert.That(result.Succeeded,Is.True);
            Assert.That(striking.Durability.Current01,Is.LessThan(1));
            Assert.That(attacker.StaminaCurrent,Is.LessThan(100));
        }
        finally{Directory.Delete(folder,true);}
    }
}
