using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Commands.Handlers;

/// <summary>
/// Handles equipment-related commands. Supports body-part-based equip via <see cref="EquipService"/>
/// when a <see cref="EquipItemCommand.BodyPartComponentId"/> is provided.
/// Falls back to hand-based hold/release for backward compatibility.
/// </summary>
public sealed class EquipmentCommandHandler
{
    private readonly Func<EntityId, Character?> _resolveCharacter;
    private readonly EquipService _equipService = new();
    private readonly Func<string, SpeciesDefinition?>? _resolveSpecies;
    private readonly ArmourCoverageBuilder? _armourCoverageBuilder;
    private readonly Func<EntityId, ItemInstance?>? _resolveItem;

    public EquipmentCommandHandler(Func<EntityId, Character?> resolveCharacter)
    {
        _resolveCharacter = resolveCharacter;
    }

    public EquipmentCommandHandler(
        Func<EntityId, Character?> resolveCharacter,
        Func<string, SpeciesDefinition?> resolveSpecies)
    {
        _resolveCharacter = resolveCharacter;
        _resolveSpecies = resolveSpecies;
    }

    public EquipmentCommandHandler(
        Func<EntityId, Character?> resolveCharacter,
        Func<string, SpeciesDefinition?>? resolveSpecies,
        ArmourCoverageBuilder? armourCoverageBuilder,
        Func<EntityId, ItemInstance?>? resolveItem)
    {
        _resolveCharacter = resolveCharacter;
        _resolveSpecies = resolveSpecies;
        _armourCoverageBuilder = armourCoverageBuilder;
        _resolveItem = resolveItem;
    }

    public EquipmentCommandResult HandleEquip(EquipItemCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new EquipmentCommandResult(false, "Character not found.");

        // Body-part-based equip path.
        if (cmd.BodyPartComponentId.HasValue)
        {
            var bodyPart = character.BodyParts
                .FirstOrDefault(bp => bp.ComponentId.Value == cmd.BodyPartComponentId.Value);
            if (bodyPart == null)
                return new EquipmentCommandResult(false, "Body part not found.");

            var capabilities = ResolveWearCapabilities(character.SpeciesId);

            // WornItemEntry.ItemPartId must match ArmourPartCoverage.ItemPartId (root part id).
            // Legacy bug used ItemId when ItemPartId was omitted; coverage rows use RootPartId.
            var itemForEquip = _resolveItem?.Invoke(cmd.ItemId);
            var wornPartId = cmd.ItemPartId ?? itemForEquip?.RootPartId ?? cmd.ItemId;

            var result = _equipService.Equip(
                bodyPart,
                cmd.ItemId,
                wornPartId,
                cmd.MaterialCategory ?? string.Empty,
                capabilities);

            if (result.Success && _armourCoverageBuilder != null && itemForEquip is { IsWearable: true })
                _armourCoverageBuilder.BuildCoverage(itemForEquip, bodyPart);

            return new EquipmentCommandResult(result.Success, result.Reason);
        }

        // Fallback: hand-based hold for MainHand-style equip.
        var currentHeld = character.MainHandItemId;
        if (currentHeld is not null)
            character.TryReleaseItem(currentHeld.Value);

        if (!character.TryHoldItem(cmd.ItemId))
            return new EquipmentCommandResult(false, "No available hand to hold item.");

        return new EquipmentCommandResult(true, null, currentHeld);
    }

    public EquipmentCommandResult HandleUnequip(UnequipItemCommand cmd)
    {
        var character = _resolveCharacter(cmd.CharacterId);
        if (character == null)
            return new EquipmentCommandResult(false, "Character not found.");

        // Body-part-based unequip path.
        if (cmd.BodyPartComponentId.HasValue && cmd.ItemId.HasValue)
        {
            var bodyPart = character.BodyParts
                .FirstOrDefault(bp => bp.ComponentId.Value == cmd.BodyPartComponentId.Value);
            if (bodyPart == null)
                return new EquipmentCommandResult(false, "Body part not found.");

            var result = _equipService.Unequip(bodyPart, cmd.ItemId.Value);
            return new EquipmentCommandResult(result.Success, result.Reason);
        }

        // Fallback: release held item from main hand.
        var heldId = character.MainHandItemId;
        if (heldId is null)
            return new EquipmentCommandResult(false, "No item held in main hand.");

        character.TryReleaseItem(heldId.Value);
        return new EquipmentCommandResult(true, null, heldId);
    }

    private IReadOnlyDictionary<BodyPartType, BodyPartWearCapability>? ResolveWearCapabilities(string speciesId)
    {
        if (_resolveSpecies == null)
            return null;

        var species = _resolveSpecies(speciesId);
        return species?.WearCapabilities;
    }
}
