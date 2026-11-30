using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Commands.Handlers;

/// <summary>Canonical equipment commands; presentation supplies stable IDs, never wear rules.</summary>
public sealed class EquipmentCommandHandler
{
    private readonly Func<EntityId, Character?> _resolveCharacter;
    private readonly EquipService _equipService = new();
    private readonly Func<string, SpeciesDefinition?>? _resolveSpecies;
    private readonly ArmourCoverageBuilder? _armourCoverageBuilder;
    private readonly Func<EntityId, ItemInstance?>? _resolveItem;
    private readonly ContainerService? _containers;
    private readonly Action<ItemInstance>? _persist;
    private readonly IDefinitionStore? _definitions;

    public EquipmentCommandHandler(Func<EntityId, Character?> resolveCharacter,
        Func<string, SpeciesDefinition?>? resolveSpecies = null,
        ArmourCoverageBuilder? armourCoverageBuilder = null,
        Func<EntityId, ItemInstance?>? resolveItem = null,
        ContainerService? containers = null, Action<ItemInstance>? persist = null,
        IDefinitionStore? definitions = null)
    {
        _resolveCharacter = resolveCharacter;
        _resolveSpecies = resolveSpecies;
        _armourCoverageBuilder = armourCoverageBuilder;
        _resolveItem = resolveItem;
        _containers = containers;
        _persist = persist;
        _definitions = definitions;
    }

    private static EquipmentCommandResult Fail(string message) => new(false,message);
    private static HashSet<EntityId> Detached(Character character) =>
        character.BodyParts.Any(p=>p.IsSevered)?CreatureRigLayout.Build(character.BodyParts).GetDetachedPartIds():new();

    public EquipmentCommandResult HandleEquip(EquipItemCommand cmd)
    {
        var character=_resolveCharacter(cmd.CharacterId);
        if(character is null||character.IsDead)return Fail("Character unavailable.");
        if(!character.OwnsItem(cmd.ItemId))return Fail("Item is not owned by this character.");
        if(character.HeldBodyParts.ContainsKey(cmd.ItemId)||character.ResourceChunks.ContainsKey(cmd.ItemId))
            return Fail("This object is not equipment.");
        var item=_resolveItem?.Invoke(cmd.ItemId);
        if(_resolveItem is not null&&(item is null||item.OwnerCharacterId!=character.Id||
            item.PhysicalLifecycleState==LifecycleState.Destroyed||item.LifecycleState==ItemLifecycleState.Broken))
            return Fail("Item is unavailable or damaged beyond use.");
        if(cmd.ComponentMappings is not null)
            return item is null?Fail("Equipment unavailable."):WearMapped(character,item,cmd.ComponentMappings);
        return cmd.BodyPartComponentId.HasValue
            ?Wear(character,cmd,item):Hold(character,cmd,item);
    }

    private EquipmentCommandResult Hold(Character character,EquipItemCommand cmd,ItemInstance? item)
    {
        if(character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==cmd.ItemId)))
            return Fail("Remove worn equipment first.");
        var detached=Detached(character);
        var hands=character.BodyParts.Where(p=>p.PartType==BodyPartType.Hand&&!p.IsSevered&&
            !detached.Contains(p.ComponentId)).ToArray();
        var previous=character.MainHandItemId;
        if(hands.Any(h=>h.HeldItemId==cmd.ItemId))
            return item is not null&&_containers is not null&&!_containers.TryExtractForEquipment(character,item)
                ?Fail("Item is in inaccessible or inconsistent storage."):new(true,null,previous);
        var hand=hands.FirstOrDefault(h=>h.HeldItemId is null||previous.HasValue&&h.HeldItemId==previous);
        if(hand is null)return Fail("No available hand to hold item.");
        // Extract while the former container is still accessible. No anatomical state has changed yet.
        if(item is not null&&_containers is not null&&!_containers.TryExtractForEquipment(character,item))
            return Fail("Item is in inaccessible or inconsistent storage.");
        if(previous.HasValue)
            while(character.TryReleaseItem(previous.Value)) { }
        hand.HeldItemId=cmd.ItemId;
        return new(true,null,previous);
    }

    private EquipmentCommandResult Wear(Character character,EquipItemCommand cmd,ItemInstance? item)
    {
        var body=character.BodyParts.FirstOrDefault(p=>p.ComponentId.Value==cmd.BodyPartComponentId);
        if(body is null||body.IsSevered||Detached(character).Contains(body.ComponentId))
            return Fail("Body part is unavailable.");
        if(item is not null&&!item.IsWearable)return Fail("Item is not wearable.");
        if(item is {EquipMode:not EquipMode.Individual,Parts.Count:>1})
            return Fail("Multi-part equipment requires a complete body-part mapping.");
        var component=cmd.ItemPartId??item?.RootPartId??cmd.ItemId;
        if(item is not null&&(!item.Parts.TryGetValue(component,out var part)||part.Durability.Current01<=0))
            return Fail("Equipment component is unavailable.");
        if(character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==cmd.ItemId&&w.ItemPartId==component)))
            return body.WornItems.Any(w=>w.ItemId==cmd.ItemId&&w.ItemPartId==component)
                ?new(true,null):Fail("Component is already worn on another body part.");
        var category=ResolveCategory(item,component,cmd.MaterialCategory);
        if(category is null)return Fail("Equipment material is unavailable.");
        var caps=_resolveSpecies?.Invoke(character.SpeciesId)?.WearCapabilities;
        var result=category=="Ring"?_equipService.EquipRing(body,cmd.ItemId,component,caps):
            _equipService.Equip(body,cmd.ItemId,component,category,caps);
        if(!result.Success)return Fail(result.Reason??"Cannot wear equipment.");
        if(item is not null&&_containers is not null&&!_containers.TryExtractForEquipment(character,item))
        {
            body.WornItems.RemoveAll(w=>w.ItemId==cmd.ItemId&&w.ItemPartId==component);
            return Fail("Item is in inaccessible or inconsistent storage.");
        }
        while(character.TryReleaseItem(cmd.ItemId)) { }
        if(item is not null)
        {
            _armourCoverageBuilder?.BuildCoverage(item,body,component);
            _persist?.Invoke(item);
        }
        return new(true,null);
    }

    private string? ResolveCategory(ItemInstance? item,EntityId component,string? fallback)
    {
        if(item is not null&&(item.Tags.Contains("ring")||string.Equals(item.Parts[component].DefinitionId.Value,"ring",StringComparison.OrdinalIgnoreCase)))return "Ring";
        if(item is not null&&_definitions is not null)
        {
            if(!_definitions.TryGetMaterial(item.Parts[component].MaterialId,out var material))
                return null;
            return material.CategoryGroup switch
            {
                MaterialCategoryGroup.LightLayer=>"Cloth",
                MaterialCategoryGroup.MediumLayer=>"Leather",
                MaterialCategoryGroup.HeavyLayer=>"Metal",
                _=>string.Empty
            };
        }
        return fallback??string.Empty;
    }

    private EquipmentCommandResult WearMapped(Character character,ItemInstance item,
        IReadOnlyDictionary<EntityId,EntityId> mappings)
    {
        if(!item.IsWearable||item.EquipMode==EquipMode.Individual||mappings.Count==0)
            return Fail("A multi-part wearable item and mappings are required.");
        if(mappings.Keys.Any(id=>!item.Parts.ContainsKey(id))||
            item.Parts.Values.Any(p=>p.Durability.Current01>0&&!mappings.ContainsKey(p.PartId)))
            return Fail("Map every surviving equipment component.");
        if(character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId)))
            return Fail("Remove existing worn components first.");
        var detached=Detached(character);
        var caps=_resolveSpecies?.Invoke(character.SpeciesId)?.WearCapabilities;
        var added=new List<(BodyPartComponent Body,EntityId Part)>();
        EquipmentCommandResult Rollback(string reason)
        {
            foreach(var (body,part) in added)body.WornItems.RemoveAll(w=>w.ItemId==item.ItemId&&w.ItemPartId==part);
            return Fail(reason);
        }
        foreach(var (component,bodyId) in mappings.OrderBy(x=>_equipService.LayerConfigResolver?.Invoke(ResolveCategory(item,x.Key,null)??string.Empty)?.LayerOrder??0).ThenBy(x=>x.Key.Value))
        {
            var part=item.Parts[component];
            if(part.Durability.Current01<=0)
            {
                if(item.EquipMode==EquipMode.Inseparable)continue;
                return Rollback("Equipment component is destroyed.");
            }
            var body=character.BodyParts.FirstOrDefault(p=>p.ComponentId==bodyId);
            var category=ResolveCategory(item,component,null);
            if(category is null)return Rollback("Equipment material is unavailable.");
            if(body is null||body.IsSevered||detached.Contains(bodyId))
            {
                if(item.EquipMode==EquipMode.Inseparable&&body is not null)continue;
                return Rollback("Body part is unavailable.");
            }
            var result=category=="Ring"?_equipService.EquipRing(body,item.ItemId,component,caps):
                _equipService.Equip(body,item.ItemId,component,category,caps);
            if(!result.Success)return Rollback(result.Reason??"Cannot wear equipment.");
            added.Add((body,component));
        }
        if(added.Count==0)return Rollback("No surviving equipment components.");
        if(_containers is not null&&!_containers.TryExtractForEquipment(character,item))
            return Rollback("Item is in inaccessible or inconsistent storage.");
        while(character.TryReleaseItem(item.ItemId)) { }
        foreach(var (body,part) in added)_armourCoverageBuilder?.BuildCoverage(item,body,part);
        _persist?.Invoke(item);
        return new(true,null);
    }

    public EquipmentCommandResult HandleUnequip(UnequipItemCommand cmd)
    {
        var character=_resolveCharacter(cmd.CharacterId);
        if(character is null||character.IsDead)return Fail("Character unavailable.");
        if(cmd.WholeItem&&cmd.ItemId is { } whole)
        {
            if(!character.OwnsItem(whole))return Fail("Equipment is unavailable.");
            var result=_equipService.UnequipMultiPart(character.BodyParts,whole,_resolveItem?.Invoke(whole)?.EquipMode??EquipMode.Individual);
            return new(result.Success,result.Reason);
        }
        if(cmd.BodyPartComponentId.HasValue&&cmd.ItemId.HasValue)
        {
            var body=character.BodyParts.FirstOrDefault(p=>p.ComponentId.Value==cmd.BodyPartComponentId);
            if(body is null||!character.OwnsItem(cmd.ItemId.Value)||!body.WornItems.Any(w=>w.ItemId==cmd.ItemId.Value))return Fail("Equipment is unavailable.");
            var item=_resolveItem?.Invoke(cmd.ItemId.Value);
            var result=item?.EquipMode==EquipMode.Inseparable
                ?_equipService.UnequipMultiPart(character.BodyParts,cmd.ItemId.Value,item.EquipMode)
                :_equipService.Unequip(body,cmd.ItemId.Value);
            return new(result.Success,result.Reason);
        }
        var held=cmd.ItemId??character.MainHandItemId;
        if(!held.HasValue||character.HeldBodyParts.ContainsKey(held.Value)||
            !character.TryReleaseItem(held.Value))return Fail("No selected equipment held.");
        while(character.TryReleaseItem(held.Value)) { }
        return new(true,null,held);
    }
}
