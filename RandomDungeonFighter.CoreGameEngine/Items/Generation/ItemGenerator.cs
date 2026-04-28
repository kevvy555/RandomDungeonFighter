using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Builds <see cref="ItemInstance"/> objects from <see cref="IItemGenerationProfile"/> strategies.
/// Creature-agnostic: does not store items or interact with creatures in any way.
/// Callers use <see cref="CreatureEquipmentService"/> (or equivalent) to attach generated items.
/// </summary>
public sealed class ItemGenerator
{
    private readonly IDefinitionStore _defs;
    private readonly Random _rng;

    public ItemGenerator(IDefinitionStore defs, Random rng)
    {
        _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
    }

    public ItemGenerator(IDefinitionStore defs, int seed)
        : this(defs, new Random(seed))
    {
    }

    /// <summary>
    /// Generates items from a profile, assigning them to the given owner.
    /// Returns only successfully built items; failed requests are silently skipped.
    /// </summary>
    public IReadOnlyList<GeneratedItem> Generate(EntityId ownerId, IItemGenerationProfile profile)
    {
        var requests = profile.CreateRequests(_rng, _defs);
        var results = new List<GeneratedItem>(requests.Count);

        foreach (var request in requests)
        {
            var item = BuildItem(request, ownerId);
            if (item is not null)
                results.Add(new GeneratedItem(item, request));
        }

        return results;
    }

    private ItemInstance? BuildItem(ItemGenerationRequest request, EntityId ownerId)
    {
        return request.AssemblyMode switch
        {
            ItemAssemblyMode.SinglePart => BuildSinglePartItem(request, ownerId),
            ItemAssemblyMode.WeaponSingleHead => BuildWeaponSingleHead(request, ownerId),
            ItemAssemblyMode.WeaponDualHead => BuildWeaponDualHead(request, ownerId),
            _ => null,
        };
    }

    private ItemInstance? BuildSinglePartItem(ItemGenerationRequest request, EntityId ownerId)
    {
        if (!_defs.TryGetPart(request.RootPartDefinitionId, out var partDef))
            return null;

        var rootPartId = EntityId.New();
        var rootPart = CreatePart(rootPartId, request.RootPartDefinitionId, request.MaterialId,
            request.MQ, request.AQ, partDef, 0, 0);

        if (partDef.CompartmentMaxVolume is not null)
        {
            rootPart.Compartment = new Compartment
            {
                SourcePartId = rootPartId,
                DisplayName = partDef.DisplayName,
                MaxVolume = partDef.CompartmentMaxVolume.Value,
                MaxWeight = partDef.CompartmentMaxWeight ?? partDef.CompartmentMaxVolume.Value * 2.0
            };
        }

        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), _defs.DefinitionVersion, itemId, rootPartId);
        item.Parts[rootPartId] = rootPart;
        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.IsWearable = request.IsWearable;
        item.Name = partDef.DisplayName;

        return item;
    }

    private ItemInstance? BuildWeaponSingleHead(ItemGenerationRequest request, EntityId ownerId)
    {
        if (request.FinishingPartId1 is null)
            return null;

        if (WeaponItemAssembler.TryBuildSingleHead(
                _defs, ownerId,
                request.RootPartDefinitionId,
                request.FinishingPartId1.Value,
                request.MaterialId,
                request.MQ, request.AQ,
                out var item))
        {
            return item;
        }

        return null;
    }

    private ItemInstance? BuildWeaponDualHead(ItemGenerationRequest request, EntityId ownerId)
    {
        if (request.FinishingPartId1 is null || request.FinishingPartId2 is null)
            return null;

        if (WeaponItemAssembler.TryBuildDualHead(
                _defs, ownerId,
                request.RootPartDefinitionId,
                request.FinishingPartId1.Value,
                request.FinishingPartId2.Value,
                request.MaterialId,
                request.MQ, request.AQ,
                out var item))
        {
            return item;
        }

        return null;
    }

    private static ItemPartComponent CreatePart(
        EntityId partId, DefinitionId defId, DefinitionId materialId,
        int mq, int aq, PartDef def, double offsetX, double offsetY)
    {
        return new ItemPartComponent(
            partId, defId, materialId, mq, aq,
            Transform3D.From2D(new Transform2D(offsetX, offsetY, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: def.DefaultWidth,
            height: def.DefaultHeight,
            depth: def.DefaultDepth);
    }
}

/// <summary>
/// Pairs a built <see cref="ItemInstance"/> with the <see cref="ItemGenerationRequest"/>
/// that produced it, so the equip layer has access to placement metadata
/// (e.g. target body part type, material category).
/// </summary>
public sealed record GeneratedItem(ItemInstance Item, ItemGenerationRequest Request);
