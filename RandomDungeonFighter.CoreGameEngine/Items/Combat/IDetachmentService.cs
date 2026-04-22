using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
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
