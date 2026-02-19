using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed class DetachmentService : IDetachmentService
    {
        public DetachmentResult DetachParts(
            ItemInstance item,
            DetachmentRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();
            var detachedRoots = new List<EntityId>(request.RootPartsToDetach);
            var removedParts = new List<EntityId>();

            foreach (var detachedRootPartId in request.RootPartsToDetach)
            {
                if (!item.Parts.ContainsKey(detachedRootPartId))
                    continue;

                // Stub logic - collect downstream parts and remove
                var toRemove = new HashSet<EntityId> { detachedRootPartId };
                
                foreach (var partId in toRemove)
                {
                    if (item.Parts.Remove(partId))
                    {
                        removedParts.Add(partId);
                    }
                }

                item.Connections.RemoveAll(c => toRemove.Contains(c.ParentPartId) || toRemove.Contains(c.ChildPartId));
            }

            return new DetachmentResult(item, detachedRoots, removedParts, events);
        }
    }
}
