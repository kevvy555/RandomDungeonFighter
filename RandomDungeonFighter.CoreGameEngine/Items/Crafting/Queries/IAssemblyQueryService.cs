using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries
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

        /// <summary>
        /// Gets all parts connected to the specified part in the assembly graph.
        /// Traverses both parent-to-child and child-to-parent connections.
        /// </summary>
        IReadOnlySet<EntityId> GetConnectedParts(
            ItemInstance item,
            EntityId startPartId);
    }
}
