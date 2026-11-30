using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Commands.Handlers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Commands.Handlers;

public sealed class EquipmentCommandHandlerTest
{
    private static BodyPartComponent Body(BodyPartType type)=>new(EntityId.New(),new(type.ToString()),type,.2,.3,.2);
    private static ItemPartComponent Part()=>new(EntityId.New(),new("part"),new("mat_iron"),50,50,
        Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.1,.1,.1);
    private static SpeciesDefinition Species()=>new("human","Human",Array.Empty<BodyPartSlotTemplate>(),new("mat_flesh"),1,2)
    {
        WearCapabilities=new()
        {
            [BodyPartType.Torso]=new(){CanWear=true,MaxWearSlots=3},
            [BodyPartType.Head]=new(){CanWear=true,MaxWearSlots=3}
        }
    };

    [Test]
    public void MappedEquipRollsBackEveryComponentWhenOneBodyPartIsInvalid()
    {
        var character=new Character{Id=EntityId.New()};
        var torso=Body(BodyPartType.Torso);var head=Body(BodyPartType.Head);
        character.SetBodyParts(new[]{torso,head});
        var a=Part();var b=Part();
        var item=new ItemInstance(new SchemaVersion(1),default,EntityId.New(),a.PartId)
            {OwnerCharacterId=character.Id,IsWearable=true,EquipMode=EquipMode.Separable};
        item.Parts.Add(a.PartId,a);item.Parts.Add(b.PartId,b);character.AddOwnedItem(item.ItemId);
        var handler=new EquipmentCommandHandler(_=>character,_=>Species(),resolveItem:_=>item);
        var maps=new Dictionary<EntityId,EntityId>{{a.PartId,torso.ComponentId},{b.PartId,EntityId.New()}};
        Assert.That(handler.HandleEquip(new(character.Id,item.ItemId,ComponentMappings:maps)).Success,Is.False);
        Assert.That(torso.WornItems,Is.Empty);Assert.That(head.WornItems,Is.Empty);
        maps[b.PartId]=head.ComponentId;
        Assert.That(handler.HandleEquip(new(character.Id,item.ItemId,ComponentMappings:maps)).Success,Is.True);
        Assert.That(torso.WornItems.Single().ItemPartId,Is.EqualTo(a.PartId));
        Assert.That(head.WornItems.Single().ItemPartId,Is.EqualTo(b.PartId));
        Assert.That(handler.HandleUnequip(new(character.Id,ItemId:item.ItemId,WholeItem:true)).Success,Is.True);
        Assert.That(torso.WornItems,Is.Empty);Assert.That(head.WornItems,Is.Empty);
    }

    [Test]
    public void WholeItemUnequipCannotBypassOuterLayer()
    {
        var character=new Character{Id=EntityId.New()};
        var torso=Body(BodyPartType.Torso);var head=Body(BodyPartType.Head);
        character.SetBodyParts(new[]{torso,head});
        var inner=EntityId.New();var outer=EntityId.New();character.AddOwnedItem(inner);
        torso.WornItems.Add(new WornItemEntry{ItemId=inner,LayerIndex=0});
        torso.WornItems.Add(new WornItemEntry{ItemId=outer,LayerIndex=1});
        head.WornItems.Add(new WornItemEntry{ItemId=inner,LayerIndex=0});
        var handler=new EquipmentCommandHandler(_=>character);
        Assert.That(handler.HandleUnequip(new(character.Id,ItemId:inner,WholeItem:true)).Success,Is.False);
        Assert.That(torso.WornItems,Has.Count.EqualTo(2));Assert.That(head.WornItems,Has.Count.EqualTo(1));
        torso.WornItems.RemoveAll(w=>w.ItemId==outer);
        Assert.That(handler.HandleUnequip(new(character.Id,ItemId:inner,WholeItem:true)).Success,Is.True);
        Assert.That(torso.WornItems,Is.Empty);Assert.That(head.WornItems,Is.Empty);
    }

    [Test]
    public void WearLayerRejectsInnerLayerAfterOuterLayerAndDuplicateComponent()
    {
        var character=new Character{Id=EntityId.New()};
        var torso=Body(BodyPartType.Torso);character.SetBodyParts(new[]{torso});
        var heavy=EntityId.New();var light=EntityId.New();
        character.AddOwnedItem(heavy);character.AddOwnedItem(light);
        var handler=new EquipmentCommandHandler(_=>character,_=>Species());
        var cmd=new EquipItemCommand(character.Id,heavy,torso.ComponentId.Value,heavy,"Metal");
        Assert.That(handler.HandleEquip(cmd).Success,Is.True);
        Assert.That(handler.HandleEquip(cmd).Success,Is.True);
        Assert.That(handler.HandleEquip(new(character.Id,light,torso.ComponentId.Value,light,"Cloth")).Success,Is.False);
        Assert.That(torso.WornItems,Has.Count.EqualTo(1));
    }
    [Test]
    public void InseparableItemCanRetainCoverageGapOnSeveredBodyPart()
    {
        var character=new Character{Id=EntityId.New()};
        var torso=Body(BodyPartType.Torso);var head=Body(BodyPartType.Head);
        character.SetBodyParts(new[]{torso,head});head.IsSevered=true;
        var a=Part();var b=Part();
        var item=new ItemInstance(new SchemaVersion(1),default,EntityId.New(),a.PartId)
            {OwnerCharacterId=character.Id,IsWearable=true,EquipMode=EquipMode.Inseparable};
        item.Parts.Add(a.PartId,a);item.Parts.Add(b.PartId,b);character.AddOwnedItem(item.ItemId);
        var handler=new EquipmentCommandHandler(_=>character,_=>Species(),resolveItem:_=>item);
        var maps=new Dictionary<EntityId,EntityId>{{a.PartId,torso.ComponentId},{b.PartId,head.ComponentId}};
        Assert.That(handler.HandleEquip(new(character.Id,item.ItemId,ComponentMappings:maps)).Success,Is.True);
        Assert.That(torso.WornItems.Single().ItemPartId,Is.EqualTo(a.PartId));
        Assert.That(head.WornItems,Is.Empty);
    }

    [Test]
    public void RingUsesFingerLimitAndCannotBeWornOnTorso()
    {
        var character=new Character{Id=EntityId.New()};
        var torso=Body(BodyPartType.Torso);var finger=Body(BodyPartType.Finger);
        character.SetBodyParts(new[]{torso,finger});
        var a=EntityId.New();var b=EntityId.New();character.AddOwnedItem(a);character.AddOwnedItem(b);
        var species=Species();species.WearCapabilities![BodyPartType.Finger]=new(){MaxRings=1};
        var handler=new EquipmentCommandHandler(_=>character,_=>species);
        Assert.That(handler.HandleEquip(new(character.Id,a,torso.ComponentId.Value,a,"Ring")).Success,Is.False);
        Assert.That(handler.HandleEquip(new(character.Id,a,finger.ComponentId.Value,a,"Ring")).Success,Is.True);
        Assert.That(handler.HandleEquip(new(character.Id,b,finger.ComponentId.Value,b,"Ring")).Success,Is.False);
        Assert.That(finger.WornItems,Has.Count.EqualTo(1));
    }
}
