using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade
{
    public sealed record SnapPreviewResult(
        Queries.SnapCandidate? BestCandidate,
        ItemDerivedStats? DerivedStatsPreview,
        IReadOnlyList<IGameEvent> Events,
        bool HasCandidate);

    public sealed record TryAttachResultData(
        ItemInstance Item,
        ValidationResult Validation,
        ItemDerivedStats? DerivedStatsPreview,
        IReadOnlyList<IGameEvent> Events);

    /// <summary>
    /// Optional helper facade for builder UIs: snap preview + snap attach.
    /// Does not replace your core crafting facade; it complements it.
    /// </summary>
    public sealed class SnapBuilderFacade
    {
        private readonly IAssemblyQueryService _query;
        private readonly IItemAssemblyService _assembly;
        private readonly IValidationService _validation;
        private readonly IDerivedStatsService? _derived;

        public SnapBuilderFacade(
            IAssemblyQueryService query,
            IItemAssemblyService assembly,
            IValidationService validation,
            IDerivedStatsService? derived = null)
        {
            _query = query;
            _assembly = assembly;
            _validation = validation;
            _derived = derived;
        }

        public SnapPreviewResult GetSnapPreview(
            ItemInstance item,
            Queries.SnapQuery query,
            BuilderContext ctx,
            IDefinitionStore defs)
        {
            var events = new List<IGameEvent>();

            var vctx = new ValidationContext(
                GameMode.PvE,
                ctx.RequiredDefinitionVersion,
                ctx.Limits,
                ValidationScope.Assembly);

            var best = _query.GetBestSnapCandidate(item, query, defs, vctx);

            return new SnapPreviewResult(
                BestCandidate: best,
                DerivedStatsPreview: _derived?.ComputeItem(item, null, defs),
                Events: events,
                HasCandidate: best != null);
        }

        public TryAttachResultData TryAttachAtBestSnap(
            ItemInstance item,
            Queries.SnapQuery snapQuery,
            BuilderContext ctx,
            IDefinitionStore defs)
        {
            var events = new List<IGameEvent>();

            var vctx = new ValidationContext(
                GameMode.PvE,
                ctx.RequiredDefinitionVersion,
                ctx.Limits,
                ValidationScope.Assembly);

            var best = _query.GetBestSnapCandidate(item, snapQuery, defs, vctx);

            if (best is null)
            {
                var fail = new ValidationResult(
                    false,
                    new[] { new ValidationViolation("SNAP_NONE", "No valid snap targets in range.") },
                    null);

                return new TryAttachResultData(
                    Item: item,
                    Validation: fail,
                    DerivedStatsPreview: _derived?.ComputeItem(item, null, defs),
                    Events: events);
            }

            // Apply suggested transform so UI + resulting item match.
            if (item.Parts.TryGetValue(snapQuery.DraggedChildPartId, out var child))
            {
                var t2d = best.SnappedChildTransform;
                child.Transform2D = new Transform2D(
                    t2d.X, 
                    t2d.Y,
                    t2d.RotationDeg,
                    t2d.ScaleX,
                    t2d.ScaleY);
            }

            var req = new AttachPartRequest(
                item.ItemId,
                best.Slot.PartId,
                snapQuery.DraggedChildPartId,
                best.Slot.AnchorKind,
                best.Slot.AnchorSlotId);

            var res = _assembly.Attach(item, req, defs, _validation, vctx);
            if (res.Events != null) 
                events.AddRange(res.Events);

            return new TryAttachResultData(
                Item: res.Item,
                Validation: res.Validation,
                DerivedStatsPreview: _derived?.ComputeItem(res.Item, null, defs),
                Events: events);
        }
    }
}
