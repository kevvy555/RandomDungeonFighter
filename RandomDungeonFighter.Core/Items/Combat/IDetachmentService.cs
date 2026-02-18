using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Combat
{
    public sealed record DetachmentRequest(
        EntityId ItemId,
        IReadOnlyList<EntityId> RootPartsToDetach);

    public sealed record DetachmentResult(
        ItemInstance Item,
        IReadOnlyList<EntityId> DetachedRootParts,
        IReadOnlyList<EntityId> RemovedParts,
        IReadOnlyList<Events.IGameEvent> Events);

    public interface IDetachmentService
    {
        DetachmentResult DetachParts(
            ItemInstance item,
            DetachmentRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);
    }
}
