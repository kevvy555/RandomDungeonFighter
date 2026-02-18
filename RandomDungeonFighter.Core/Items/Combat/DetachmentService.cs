using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Utilities;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Combat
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
