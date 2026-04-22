using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public interface ICraftRequest { }

    /// <summary>
    /// Chunk-based material processing request. Inputs are EntityIds pointing to
    /// <see cref="WorldObjects.ResourceChunkEntity"/> objects in the crafter's inventory.
    /// </summary>
    public sealed record ProcessChunksRequest(
        EntityId CrafterId,
        IReadOnlyList<EntityId> InputChunkIds,
        DefinitionId ProcessingSkillId,
        EntityId? StationItemId,
        double OptionalMagicInfusionAmount) : ICraftRequest;

    public sealed record CraftPartRequest(
        EntityId CrafterId,
        DefinitionId PartDefId,
        DefinitionId PrimaryMaterialId,
        int MaterialMQ,
        IReadOnlyList<EntityId> AdditionalChunkIds,
        EntityId? StationItemId,
        double OptionalMagicInfusionAmount,
        PartBuildParameters BuildParameters) : ICraftRequest;

    /// <summary>
    /// Chunk-based part crafting request. Additional materials are EntityIds pointing to
    /// <see cref="WorldObjects.ResourceChunkEntity"/> objects.
    /// </summary>
    public sealed record CraftPartFromChunksRequest(
        EntityId CrafterId,
        DefinitionId PartDefId,
        EntityId PrimaryChunkId,
        IReadOnlyList<EntityId> AdditionalChunkIds,
        EntityId? StationItemId,
        double OptionalMagicInfusionAmount,
        PartBuildParameters BuildParameters) : ICraftRequest;

    public sealed record PartBuildParameters(
        Transform2D DefaultTransform,
        IReadOnlyList<AnchorDefOverride> AnchorOverrides);

    public sealed record AnchorDefOverride(
        string AnchorSlotId,
        bool? AllowsMultipleChildren = null,
        int? MaxChildren = null);

    public sealed record AttachPartRequest(
        EntityId ItemId,
        EntityId ParentPartId,
        EntityId ChildPartId,
        AnchorKind AnchorKind,
        string? AnchorSlotId);
}
