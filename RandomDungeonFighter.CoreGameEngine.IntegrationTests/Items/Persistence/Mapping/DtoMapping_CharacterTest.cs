using NUnit.Framework;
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
}
