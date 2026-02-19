using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public interface ICraftRequest { }

    public sealed record ProcessMaterialsRequest(
        EntityId CrafterId,
        IReadOnlyList<MaterialStack> Inputs,
        DefinitionId ProcessingSkillId,
        EntityId? StationItemId,
        double OptionalMagicInfusionAmount) : ICraftRequest;

    public sealed record CraftPartRequest(
        EntityId CrafterId,
        DefinitionId PartDefId,
        DefinitionId PrimaryMaterialId,
        int MaterialMQ,
        IReadOnlyList<MaterialStack> AdditionalMaterials,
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
