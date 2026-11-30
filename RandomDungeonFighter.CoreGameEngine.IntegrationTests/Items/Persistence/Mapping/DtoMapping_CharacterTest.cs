using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Persistence.Mapping;

public sealed class DtoMapping_CharacterTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void HeldLimbRoundTripsOnExactHandEvenForDeadCharacter(bool dead)
    {
        var creature=new Character{Id=EntityId.New(),SpeciesId="orc"};
        var first=new BodyPartComponent(EntityId.New(),new DefinitionId("hand"),BodyPartType.Hand,.1,.1,.1);
        var second=new BodyPartComponent(EntityId.New(),new DefinitionId("hand"),BodyPartType.Hand,.1,.1,.1){SideIndex=1};
        creature.SetBodyParts(new[]{first,second});
        var limb=new HeldBodyPart{ObjectId=EntityId.New(),DisplayName="Severed arm",SpeciesId="orc",
            PrimaryMaterialId=new DefinitionId("mat_flesh"),MaterialId=new DefinitionId("mat_flesh"),
            PartType=BodyPartType.UpperArm,Width=.2,Height=.5,Depth=.1,DetachedMass=2.25,GameSecondsCreated=123};
        var weapon=EntityId.New();first.HeldItemId=weapon;creature.AddOwnedItem(weapon);
        Assert.That(creature.TryHoldBodyPart(limb),Is.True);
        creature.IsDead=dead;
        var restored=creature.ToDto().ToDomain();
        Assert.That(restored.IsDead,Is.EqualTo(dead));
        Assert.That(restored.BodyParts.Single(p=>p.ComponentId==second.ComponentId).HeldItemId,Is.EqualTo(limb.ObjectId));
        Assert.That(restored.MainHandItemId,Is.EqualTo(weapon));
        Assert.That(restored.HeldBodyParts[limb.ObjectId].Mass,Is.EqualTo(2.25));
        Assert.That(restored.HeldBodyParts[limb.ObjectId].GameSecondsCreated,Is.EqualTo(123));
        Assert.That(restored.OwnedItemIds.Count(id=>id==limb.ObjectId),Is.EqualTo(1));
    }
    [Test]
    public void ResourcesAndActiveDeathCountdownRoundTripWithoutReset()
    {
        var creature=new Character{StaminaCurrent=12.5,StaminaMax=90,StaminaRegenPerSecond=3,
            LifeforceCurrent=17,LifeforceMax=80,Essence=23};
        creature.DeathState=new DeathState{ActiveTimers=new(){new DeathTimer
            {OrganType="Heart",Cause="Heart failure",RemainingGameSeconds=19,IsPaused=false}}};
        var restored=creature.ToDto().ToDomain();
        Assert.That(restored.StaminaCurrent,Is.EqualTo(12.5));
        Assert.That(restored.StaminaMax,Is.EqualTo(90));
        Assert.That(restored.StaminaRegenPerSecond,Is.EqualTo(3));
        Assert.That(restored.LifeforceCurrent,Is.EqualTo(17));
        Assert.That(restored.Essence,Is.EqualTo(23));
        Assert.That(restored.DeathState!.ActiveTimers.Single().RemainingGameSeconds,Is.EqualTo(19));
        new DeathTimerService().Tick(restored,20);
        Assert.That(restored.IsDead,Is.True);
        Assert.That(restored.DeathState.CauseOfDeath,Is.EqualTo("Heart failure"));
    }
}
