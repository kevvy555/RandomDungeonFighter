using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Crafting.Queries
{
    public interface IAssemblyQueryService
    {
        IReadOnlyList<AnchorSlotRef> GetParentAnchorSlots(
            ItemInstance item,
            EntityId parentPartId,
            AnchorKind anchorKind,
            IDefinitionStore defs);

        AttachmentFeasibility CanAttach(
            ItemInstance item,
            EntityId parentPartId,
            EntityId childPartId,
            AnchorKind anchorKind,
            string? anchorSlotId,
            IDefinitionStore defs,
            ValidationContext ctx);

        IReadOnlyList<SnapCandidate> GetSnapCandidates(
            ItemInstance item,
            SnapQuery query,
            IDefinitionStore defs,
            ValidationContext ctx);

        SnapCandidate? GetBestSnapCandidate(
            ItemInstance item,
            SnapQuery query,
            IDefinitionStore defs,
            ValidationContext ctx);

        Transform2D ComputeSnappedTransform(
            ItemInstance item,
            EntityId parentPartId,
            EntityId childPartId,
            AnchorKind anchorKind,
            string anchorSlotId,
            IDefinitionStore defs);
    }
}
