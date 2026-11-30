using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services;

public sealed class PlacedPickupServiceTest
{
    private static Character CharacterWithHand()
    {
        var character=new Character();
        character.SetBodyParts(new[]{new BodyPartComponent(EntityId.New(),new DefinitionId("hand"),BodyPartType.Hand,.1,.1,.1)});
        return character;
    }

    private static PlacedObject Limb()=>new()
    {
        ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.BodyPart,DisplayName="Severed hand",
        PartType="Hand",SpeciesId=new DefinitionId("orc"),MaterialId=new DefinitionId("mat_flesh"),
        Mass=1.25f,PhysicalWidth=.2,PhysicalHeight=.3,PhysicalDepth=.1,
        PhysicalPosition=VoxelAddress.FromAbsolute(-1,2,3,8).Center,GameSecondsCreated=42
    };

    [Test]
    public void PhysicalPickupRetainsIdentityAndCannotRepeat()
    {
        var creature=CharacterWithHand();
        var limb=Limb();
        var service=new PlacedPickupService(new ItemStorageService());
        Assert.That(service.TryPickupPhysicalBodyPart(limb,creature),Is.True);
        var id=new EntityId(limb.ObjectId);
        var carried=creature.HeldBodyParts[id];
        Assert.That(creature.OwnsItem(id),Is.True);
        Assert.That(creature.BodyParts.Single().HeldItemId,Is.EqualTo(id));
        Assert.That(creature.MainHandItemId,Is.Null);
        Assert.That(limb.IsActive,Is.False);
        Assert.That(limb.PhysicalPosition,Is.Null);
        Assert.That(carried.Mass,Is.EqualTo(1.25));
        Assert.That(carried.Height,Is.EqualTo(.3));
        Assert.That(carried.PrimaryMaterialId,Is.EqualTo(limb.MaterialId));
        Assert.That(service.TryPickupPhysicalBodyPart(limb,creature),Is.False);
        Assert.That(creature.HeldBodyParts.Count,Is.EqualTo(1));
        Assert.That(creature.TryTakeHeldBodyPart(id,out var held),Is.True);
        var dropped=held!.ToPlaced(VoxelAddress.FromAbsolute(9,2,3,8).Center);
        Assert.That(dropped.ObjectId,Is.EqualTo(limb.ObjectId));
        Assert.That(dropped.GameSecondsCreated,Is.EqualTo(42));
        Assert.That(creature.OwnsItem(id),Is.False);
        Assert.That(creature.BodyParts.Single().HeldItemId,Is.Null);
        Assert.That(service.TryPickupPhysicalBodyPart(dropped,creature),Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FullOrSeveredHandLeavesWorldObjectUnchanged(bool severed)
    {
        var creature=CharacterWithHand();
        if(severed)creature.BodyParts.Single().IsSevered=true;
        else creature.TryHoldItem(EntityId.New());
        var limb=Limb();var original=limb.PhysicalPosition;
        var service=new PlacedPickupService(new ItemStorageService());
        Assert.That(service.TryPickupPhysicalBodyPart(limb,creature),Is.False);
        Assert.That(limb.IsActive,Is.True);
        Assert.That(limb.PhysicalPosition,Is.EqualTo(original));
        Assert.That(creature.HeldBodyParts,Is.Empty);
    }

    [Test]
    public void InvalidGeometryDoesNotOccupyHand()
    {
        var creature=CharacterWithHand();
        var limb=Limb();limb.PhysicalHeight=double.NaN;
        Assert.That(new PlacedPickupService(new ItemStorageService()).TryPickupPhysicalBodyPart(limb,creature),Is.False);
        Assert.That(creature.BodyParts.Single().HeldItemId,Is.Null);
    }
}
