using System;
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
}