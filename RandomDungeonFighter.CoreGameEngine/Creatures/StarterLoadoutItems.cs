using System;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Generation;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;

namespace RandomDungeonFighter.CoreGameEngine.Creatures;

/// <summary>
/// Builds non-equipped starter items for new player characters (inventory-only).
/// </summary>
public static class StarterLoadoutItems
{
    public const string ClothBagPartId = "container_cloth_bag";

    public const string StarterMiningPickStructPartHaftSmallId = "struct_haft_small";
    public const string StarterMiningPickStructPartHaftMediumId = "struct_haft_medium";
    public const string StarterMiningPickStructPartHaftLargeId = "struct_haft_great";
    public const string StarterMiningPickFinishPartIdSmall = "finish_pick_head_small";
    public const string StarterMiningPickFinishPartIdMedium = "finish_pick_head_medium";
    public const string StarterMiningPickFinishPartIdLarge = "finish_pick_head_large";
    public const string StarterMiningSledgeFinishPartId = "finish_sledge_head";
    public const string StarterMiningPickMaterialId = "mat_mithril";
    public const string StarterMiningPickDisplayNameSmall = "Small Mithril mining pick";
    public const string StarterMiningPickDisplayNameMedium = "Mithril mining pick";
    public const string StarterMiningPickDisplayNameLarge = "Mithril mining pick";

    private const int StarterMiningPickMq = 100;
    private const int StarterMiningPickAq = 100;

    /// <summary>
    /// Single-part cloth bag with container capacity. Not wearable; stored in inventory.
    /// </summary>
    public static ItemInstance? BuildClothBag(IDefinitionStore defs, EntityId ownerId, Random rng)
    {
        ArgumentNullException.ThrowIfNull(defs);
        ArgumentNullException.ThrowIfNull(rng);

        var rootId = new DefinitionId(ClothBagPartId);
        if (!defs.TryGetPart(rootId, out _))
            return null;

        var mat = new DefinitionId("mat_cloth");
        if (!defs.TryGetMaterial(mat, out _))
            return null;

        var mq = 45 + rng.Next(16);
        var req = new ItemGenerationRequest
        {
            AssemblyMode = ItemAssemblyMode.SinglePart,
            RootPartDefinitionId = rootId,
            MaterialId = mat,
            MQ = mq,
            AQ = 50,
            IsWearable = false,
        };

        var gen = new ItemGenerator(defs, new Random(rng.Next()));
        var built = gen.Generate(ownerId, new FixedSingleRequestProfile(req));
        return built.Count == 0 ? null : built[0].Item;
    }

    /// <summary>
    /// Two-part mining sledge (great haft + sledge head), full mithril, high quality. Inventory-only starter.
    /// </summary>
    public static ItemInstance? BuildStarterMiningSledge(IDefinitionStore defs, EntityId ownerId)
    {
        ArgumentNullException.ThrowIfNull(defs);

        var structId = new DefinitionId(StarterMiningPickStructPartHaftMediumId);
        var finishId = new DefinitionId(StarterMiningSledgeFinishPartId);
        var materialId = new DefinitionId(StarterMiningPickMaterialId);

        if (!defs.TryGetPart(structId, out _) || !defs.TryGetPart(finishId, out _) || !defs.TryGetMaterial(materialId, out _))
            return null;

        if (!WeaponItemAssembler.TryBuildSingleHead(
                defs,
                ownerId,
                structId,
                finishId,
                materialId,
                StarterMiningPickMq,
                StarterMiningPickAq,
                out var item))
        {
            return null;
        }

        item.Name = StarterMiningPickDisplayNameLarge;
        return item;
    }

    /// <summary>
    /// Two-part mining pick (great haft + pick head), full mithril, high quality. Inventory-only starter.
    /// </summary>
    public static ItemInstance? BuildStarterMiningPickSmall(IDefinitionStore defs, EntityId ownerId)
    {
        ArgumentNullException.ThrowIfNull(defs);

        var structId = new DefinitionId(StarterMiningPickStructPartHaftSmallId);
        var finishId = new DefinitionId(StarterMiningPickFinishPartIdSmall);
        var materialId = new DefinitionId(StarterMiningPickMaterialId);

        if (!defs.TryGetPart(structId, out _) )
            return null;

        if ( !defs.TryGetPart(finishId, out _) )
            return null;

        if ( !defs.TryGetMaterial(materialId, out _))
            return null;

        if (!WeaponItemAssembler.TryBuildSingleHead(
                defs,
                ownerId,
                structId,
                finishId,
                materialId,
                StarterMiningPickMq,
                StarterMiningPickAq,
                out var item))
        {
            return null;
        }

        item.Name = StarterMiningPickDisplayNameSmall;
        return item;
    }

    /// <summary>
    /// Two-part mining pick medium (great haft + pick head), full mithril, high quality. Inventory-only starter.
    /// </summary>
    public static ItemInstance? BuildStarterMiningPickMedium(IDefinitionStore defs, EntityId ownerId)
    {
        ArgumentNullException.ThrowIfNull(defs);

        var structId = new DefinitionId(StarterMiningPickStructPartHaftMediumId);
        var finishId = new DefinitionId(StarterMiningPickFinishPartIdMedium);
        var materialId = new DefinitionId(StarterMiningPickMaterialId);

        if (!defs.TryGetPart(structId, out _) || !defs.TryGetPart(finishId, out _) || !defs.TryGetMaterial(materialId, out _))
            return null;

        if (!WeaponItemAssembler.TryBuildSingleHead(
                defs,
                ownerId,
                structId,
                finishId,
                materialId,
                StarterMiningPickMq,
                StarterMiningPickAq,
                out var item))
        {
            return null;
        }

        item.Name = StarterMiningPickDisplayNameMedium;
        return item;
    }

    /// <summary>
    /// Two-part mining pick large (great haft + pick head), full mithril, high quality. Inventory-only starter.
    /// </summary>
    public static ItemInstance? BuildStarterMiningPickLarge(IDefinitionStore defs, EntityId ownerId)
    {
        ArgumentNullException.ThrowIfNull(defs);

        var structId = new DefinitionId(StarterMiningPickStructPartHaftLargeId);
        var finishId = new DefinitionId(StarterMiningPickFinishPartIdLarge);
        var materialId = new DefinitionId(StarterMiningPickMaterialId);

        if (!defs.TryGetPart(structId, out _) || !defs.TryGetPart(finishId, out _) || !defs.TryGetMaterial(materialId, out _))
            return null;

        if (!WeaponItemAssembler.TryBuildSingleHead(
                defs,
                ownerId,
                structId,
                finishId,
                materialId,
                StarterMiningPickMq,
                StarterMiningPickAq,
                out var item))
        {
            return null;
        }

        item.Name = StarterMiningPickDisplayNameLarge;
        return item;
    }
}