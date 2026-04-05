using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    /// <summary>
    /// Deterministic mutation service for ItemInstance assembly.
    /// </summary>
    public sealed class ItemAssemblyService : IItemAssemblyService
    {
        public CreateEmptyItemResult CreateEmptyItem(ItemPartComponent rootPart, SchemaVersion schema, DefinitionVersion defsVersion)
        {
            var itemId = EntityId.New();
            var item = new ItemInstance(schema, defsVersion, itemId, rootPart.PartId);
            item.Parts[rootPart.PartId] = rootPart;

            var events = new List<IGameEvent>
            {
                new GameEvent(0, "ITEM_CREATED", new Dictionary<string,string>
                {
                    ["itemId"] = itemId.ToString(),
                    ["rootPartId"] = rootPart.PartId.ToString()
                })
            };

            return new CreateEmptyItemResult(item, events);
        }

        public AssemblyResult Attach(
            ItemInstance item,
            AttachPartRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();

            // Pre-check basic presence
            if (!item.Parts.ContainsKey(request.ParentPartId) || !item.Parts.ContainsKey(request.ChildPartId))
            {
                var fail = new ValidationResult(false,
                    new[] { new ValidationViolation("ASM_MISSING_PART", "Parent or child part does not exist in item.") },
                    null);
                return new AssemblyResult(item, fail, events);
            }

            // Apply connection (tentatively)
            var conn = new ConnectionInstance(
                request.ParentPartId,
                request.ChildPartId,
                request.AnchorKind,
                request.AnchorSlotId);

            item.Connections.Add(conn);

            // Validate
            var v = validation.ValidateItemGraph(item, ctx);

            if (!v.IsValid)
            {
                // Revert
                item.Connections.Remove(conn);
                return new AssemblyResult(item, v, events);
            }

            events.Add(new GameEvent(0, "PART_ATTACHED", new Dictionary<string, string>
            {
                ["itemId"] = item.ItemId.ToString(),
                ["parentPartId"] = request.ParentPartId.ToString(),
                ["childPartId"] = request.ChildPartId.ToString(),
                ["anchorKind"] = request.AnchorKind.ToString(),
                ["anchorSlotId"] = request.AnchorSlotId ?? ""
            }));

            return new AssemblyResult(item, v, events);
        }

        public DetachResult Detach(
            ItemInstance item,
            EntityId partId,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();

            if (!item.Parts.ContainsKey(partId))
                return new DetachResult(item, Array.Empty<EntityId>(), Array.Empty<EntityId>(), events);

            // Remove all incoming edges to partId (any kind) AND, for safety, allow removing its outgoing augment edges too.
            item.Connections.RemoveAll(c => c.ChildPartId.Equals(partId));

            // After removal, any major-disconnected parts are detached from this item.
            var detachedRoots = AssemblyGraphUtils.GetDetachedRootsAfterConnectionRemoval(item);

            // Actually remove detached parts from this item (they can be turned into pickup items later by caller).
            var removed = AssemblyGraphUtils.RemoveDetachedParts(item);

            if (removed.Count > 0)
            {
                events.Add(new GameEvent(0, "PARTS_DETACHED", new Dictionary<string, string>
                {
                    ["itemId"] = item.ItemId.ToString(),
                    ["detachedCount"] = removed.Count.ToString()
                }));
            }

            // Validate remaining graph; if invalid, mark lifecycle as Invalid (do not auto-repair here).
            var v = validation.ValidateItemGraph(item, ctx);
            if (!v.IsValid)
                item.LifecycleState = ItemLifecycleState.Invalid;

            return new DetachResult(item, detachedRoots, removed, events);
        }

        public AssemblyResult Finalize(
            ItemInstance item,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx)
        {
            var events = new List<IGameEvent>();
            var v = validation.ValidateItemGraph(item, ctx);

            if (!v.IsValid)
            {
                item.LifecycleState = ItemLifecycleState.Invalid;
                return new AssemblyResult(item, v, events);
            }

            item.LifecycleState = ItemLifecycleState.Finalized;
            events.Add(new GameEvent(0, "ITEM_FINALIZED", new Dictionary<string,string>
            {
                ["itemId"] = item.ItemId.ToString()
            }));

            return new AssemblyResult(item, v, events);
        }
    }
}
