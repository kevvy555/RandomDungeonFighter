using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class CombatOutcomeProcessorTest
{
    [Test]
    public void SeveranceCascadeStartsVitalOrganTimerImmediatelyAndDoesNotRestartIt()
    {
        var creature=new Character();
        var torso=new BodyPartComponent(EntityId.New(),new("torso"),BodyPartType.Torso,.4,.6,.2);
        var heart=new BodyPartComponent(EntityId.New(),new("heart"),BodyPartType.Heart,.1,.1,.1)
            {OrganType="Heart",OrganHealth=1,ParentBodyPartId=torso.ComponentId.Value};
        torso.ChildOrganIds.Add(heart.ComponentId.Value);
        creature.SetBodyParts(new[]{torso,heart});
        var species=new SpeciesDefinition("test","Test",Array.Empty<BodyPartSlotTemplate>(),new("mat_meat"),1,2)
        {
            Organs=new(){new OrganDefinition{OrganType=BodyPartType.Heart,ContainedIn=BodyPartType.Torso,IsVital=true,DeathTimerSeconds=300}}
        };
        var equip=new EquipService();
        var processor=new CombatOutcomeProcessor(new SeveranceService(equip),equip);
        var source=CombatSource.FromCreature(EntityId.New(),"Test");
        torso.IsSevered=true;
        var report=new DamageReport{HitBodyPart=torso,NewlySevered=true,WoundSeverityResult=WoundSeverity.Severed};
        Assert.That(processor.ProcessOutcome(creature,report,source,species),Is.Not.Null);
        Assert.That(heart.OrganHealth,Is.Zero);
        var timer=creature.DeathState!.ActiveTimers.Single();
        Assert.That(timer.RemainingGameSeconds,Is.EqualTo(300));
        Assert.That(report.DeathTimersStarted.Single(),Is.SameAs(timer));
        new DeathTimerService().Tick(creature,10);
        var later=new DamageReport{HitBodyPart=torso,WoundSeverityResult=WoundSeverity.Severed};
        Assert.That(processor.ProcessOutcome(creature,later,source,species),Is.Null);
        Assert.That(creature.DeathState.ActiveTimers.Single().RemainingGameSeconds,Is.EqualTo(290));
        Assert.That(later.DeathTimersStarted,Is.Empty);
    }
}
