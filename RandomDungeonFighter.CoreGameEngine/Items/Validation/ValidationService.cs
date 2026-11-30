using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Validation
{
    /// <summary>
    /// Deterministic validation for item graphs, character constraints, and craft requests.
    /// This is intentionally strict and limit-driven (HardLimitsDef).
    /// </summary>
    public sealed class ValidationService : IValidationService
    {
        public ValidationResult ValidateItemGraph(ItemInstance item, ValidationContext ctx)
        {
            var v = new List<ValidationViolation>();
            var limits = ctx.Limits;

            // Schema/definition version requirements
            if (!string.Equals(item.DefinitionVersion.Value, ctx.RequiredDefinitionVersion.Value, StringComparison.Ordinal))
            {
                v.Add(new ValidationViolation(
                    "DEF_VERSION_MISMATCH",
                    $"Item DefinitionVersion '{item.DefinitionVersion.Value}' does not match required '{ctx.RequiredDefinitionVersion.Value}'."));
            }

            // Root must exist
            if (!item.Parts.ContainsKey(item.RootPartId))
                v.Add(new ValidationViolation("ROOT_MISSING", "RootPartId is not present in Parts."));

            // Total parts caps
            var totalParts = item.Parts.Count;
            if (totalParts > limits.MaxTotalParts)
                v.Add(new ValidationViolation("MAX_TOTAL_PARTS", $"Total parts {totalParts} exceeds MaxTotalParts {limits.MaxTotalParts}."));

            // Per-category caps
            var categoryCounts = CountCategories(item, ctx.Definitions, out var missingDefs, out var defErrors);
            foreach (var err in defErrors) v.Add(err);
            if (missingDefs.Count > 0)
                v.Add(new ValidationViolation("PART_DEF_MISSING", $"Missing part definitions: {string.Join(",", missingDefs)}"));

            if (categoryCounts.Structural > limits.MaxStructuralParts)
                v.Add(new ValidationViolation("MAX_STRUCTURAL_PARTS", $"Structural parts {categoryCounts.Structural} exceeds {limits.MaxStructuralParts}."));
            if (categoryCounts.Finishing > limits.MaxFinishingParts)
                v.Add(new ValidationViolation("MAX_FINISHING_PARTS", $"Finishing parts {categoryCounts.Finishing} exceeds {limits.MaxFinishingParts}."));
            if (categoryCounts.Augment > limits.MaxAugmentParts)
                v.Add(new ValidationViolation("MAX_AUGMENT_PARTS", $"Augment parts {categoryCounts.Augment} exceeds {limits.MaxAugmentParts}."));

            // Connection sanity
            foreach (var c in item.Connections)
            {
                if (!item.Parts.ContainsKey(c.ParentPartId) || !item.Parts.ContainsKey(c.ChildPartId))
                    v.Add(new ValidationViolation("CONN_PART_MISSING", "Connection references missing part(s)."));

                if (c.ParentPartId.Equals(c.ChildPartId))
                    v.Add(new ValidationViolation("CONN_SELF", "Connection cannot attach a part to itself."));

                if (c.AnchorKind == AnchorKind.Major && string.IsNullOrWhiteSpace(c.AnchorSlotId))
                    v.Add(new ValidationViolation("MAJOR_SLOT_REQUIRED", "Major connection requires AnchorSlotId."));
            }

            // Slot capacity + multi finishing per major anchor slot
            ValidateSlotCaps(item, ctx, v);

            // Major graph constraints
            var majorLinks = item.Connections.Count(c => c.AnchorKind == AnchorKind.Major);
            if (majorLinks > limits.MaxMajorLinks)
                v.Add(new ValidationViolation("MAX_MAJOR_LINKS", $"Major links {majorLinks} exceeds {limits.MaxMajorLinks}."));

            var depth = AssemblyGraphUtils.ComputeMaxDepthMajor(item);
            if (depth > limits.MaxMajorDepth)
                v.Add(new ValidationViolation("MAX_MAJOR_DEPTH", $"Major depth {depth} exceeds {limits.MaxMajorDepth}."));

            var cycles = AssemblyGraphUtils.CountUndirectedCyclesMajor(item);
            if (cycles > limits.MaxCycles)
                v.Add(new ValidationViolation("MAX_CYCLES", $"Major cycles {cycles} exceeds {limits.MaxCycles}."));

            // Reachability: if finalized/runtime, no orphaned structural nodes allowed
            if (ctx.Scope is ValidationScope.Equip or ValidationScope.Runtime or ValidationScope.Load or ValidationScope.MultiplayerReceive or ValidationScope.PvPEntry)
            {
                var reachable = AssemblyGraphUtils.ReachableFromRootMajor(item);
                var orphans = item.Parts.Keys.Where(p => !reachable.Contains(p)).OrderBy(p => p.Value).ToList();
                if (orphans.Count > 0)
                    v.Add(new ValidationViolation("ORPHAN_PARTS", $"Found {orphans.Count} parts not reachable from RootPartId by Major anchors."));
            }

            return new ValidationResult(v.Count == 0, v, null);
        }

        public ValidationResult ValidateCharacter(ICreatureStats character, ValidationContext ctx)
        {
            var v = new List<ValidationViolation>();
            var limits = ctx.Limits;

            // Lifeforce bounds (basic)
            if (character.LifeforceMax < 0) v.Add(new ValidationViolation("LF_MAX_NEG", "LifeforceMax cannot be negative."));
            if (character.LifeforceCurrent < 0) v.Add(new ValidationViolation("LF_CUR_NEG", "LifeforceCurrent cannot be negative."));
            if (character.LifeforceCurrent > character.LifeforceMax)
                v.Add(new ValidationViolation("LF_OVERMAX", "LifeforceCurrent cannot exceed LifeforceMax."));

            // Encumbrance bounds (basic)
            if (character.MaxCarryMass < 0) v.Add(new ValidationViolation("CARRY_MAX_NEG", "MaxCarryMass cannot be negative."));
            if (character.CurrentCarryMass < 0) v.Add(new ValidationViolation("CARRY_CUR_NEG", "CurrentCarryMass cannot be negative."));

            return new ValidationResult(v.Count == 0, v, null);
        }

        public ValidationResult ValidateCraftRequest(ICraftRequest request, ValidationContext ctx)
        {
            var v = new List<ValidationViolation>();
            var limits = ctx.Limits;

            switch (request)
            {
                case CraftPartRequest cp:
                    // Material MQ bounds
                    if (cp.MaterialMQ < limits.MQMin || cp.MaterialMQ > limits.MQMax)
                        v.Add(new ValidationViolation("MQ_RANGE", $"MaterialMQ {cp.MaterialMQ} outside [{limits.MQMin},{limits.MQMax}]."));

                    // Size/scale safety (build parameters)
                    var sX = Math.Abs(cp.BuildParameters.DefaultTransform.ScaleX);
                    var sY = Math.Abs(cp.BuildParameters.DefaultTransform.ScaleY);
                    if (sX > limits.MaxPartScaleMultiplier || sY > limits.MaxPartScaleMultiplier)
                        v.Add(new ValidationViolation("SCALE_TOO_LARGE", $"Scale exceeds MaxPartScaleMultiplier {limits.MaxPartScaleMultiplier}."));

                    // Anchor overrides must be unique per slot id
                    var dup = cp.BuildParameters.AnchorOverrides
                        .GroupBy(a => a.AnchorSlotId, StringComparer.Ordinal)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (dup.Count > 0)
                        v.Add(new ValidationViolation("ANCHOR_OVERRIDE_DUP", $"Duplicate AnchorOverrides for slots: {string.Join(",", dup)}"));

                    // Optional infusion cannot be negative
                    if (cp.OptionalMagicInfusionAmount < 0)
                        v.Add(new ValidationViolation("MAGIC_INFUSION_NEG", "OptionalMagicInfusionAmount cannot be negative."));
                    break;

                default:
                    // Unknown request types should be rejected in strict scopes
                    if (ctx.Scope is ValidationScope.Crafting or ValidationScope.MultiplayerReceive or ValidationScope.PvPEntry)
                        v.Add(new ValidationViolation("UNKNOWN_CRAFT_REQ", $"Unknown craft request type '{request.GetType().Name}'."));
                    break;
            }

            return new ValidationResult(v.Count == 0, v, null);
        }

        private sealed record CategoryCounts(int Structural, int Finishing, int Augment);

        private CategoryCounts CountCategories(
            ItemInstance item,
            IDefinitionStore? definitions,
            out List<string> missingPartDefs,
            out List<ValidationViolation> defErrors)
        {
            missingPartDefs = new List<string>();
            defErrors = new List<ValidationViolation>();

            // We cannot access defs here (validation is defs-agnostic at the interface level),
            // so category caps are best-effort. If you want defs-aware validation,
            // call ValidateItemGraph from assembly/query services that have defs access and add violations there.
            //
            // For now: infer by PartDefId prefix convention if present; else count all as structural.
            int structural = 0, finishing = 0, augment = 0;

            foreach (var p in item.Parts.Values)
            {
                // Heuristic: if def id contains these tokens. Replace with defs-aware logic when wiring defs into validation.
                var id = p.DefinitionId.Value;
                if(definitions is not null)
                {
                    if(!definitions.TryGetPart(p.DefinitionId,out var definition)){missingPartDefs.Add(id);continue;}
                    switch(definition.Category)
                    {
                        case PartCategory.Structural: structural++;break;
                        case PartCategory.Finishing: finishing++;break;
                        case PartCategory.Augment: augment++;break;
                        default: defErrors.Add(new("CATEGORY_INVALID",$"Invalid category for {id}."));break;
                    }
                    continue;
                }

                if (id.Contains("augment", StringComparison.OrdinalIgnoreCase)) augment++;
                else if (id.Contains("finish", StringComparison.OrdinalIgnoreCase)) finishing++;
                else structural++;
            }

            return new CategoryCounts(structural, finishing, augment);
        }

        private static void ValidateSlotCaps(ItemInstance item, ValidationContext ctx, List<ValidationViolation> v)
        {
            var limits = ctx.Limits;

            // For each (parent, kind, slot), enforce MaxChildren by counting existing connections on that slot.
            var groups = item.Connections
                .GroupBy(c => (c.ParentPartId, c.AnchorKind, c.AnchorSlotId), new SlotKeyComparer())
                .ToList();

            foreach (var g in groups)
            {
                var count = g.Count();
                if(ctx.Definitions is { } defs&&item.Parts.TryGetValue(g.Key.ParentPartId,out var parent)&&
                   defs.TryGetPart(parent.DefinitionId,out var parentDef))
                {
                    var slot=parentDef.Anchors.FirstOrDefault(a=>a.Kind==g.Key.AnchorKind&&a.AnchorSlotId==g.Key.AnchorSlotId);
                    if(slot is null)v.Add(new("SLOT_MISSING","Connection anchor no longer exists."));
                    else if(count>slot.MaxChildren||(!slot.AllowsMultipleChildren&&count>1))
                        v.Add(new("SLOT_CAPACITY","Connection exceeds authored anchor capacity."));
                }
                // We do not have defs here, so we can only enforce global safety-like caps.
                // The real per-anchor MaxChildren enforcement is done in AssemblyQueryService.CanAttach (defs-aware).
                // Here, still enforce a hard upper bound for sanity in multiplayer/load validation:
                if (count > 64)
                    v.Add(new ValidationViolation("SLOT_CHILDREN_SANITY", "More than 64 children on a single slot is not allowed."));

                // Enforce the "multi finishing per major anchor" at a coarse level:
                // If Major and slot has many children, cap it.
                if (g.Key.AnchorKind == AnchorKind.Major && count > limits.MaxMultiFinishingPerMajorAnchor + 8)
                {
                    v.Add(new ValidationViolation(
                        "MAX_MULTI_FINISHING_PER_MAJOR_ANCHOR_SANITY",
                        $"Slot has {count} children; exceeds coarse sanity bound for MaxMultiFinishingPerMajorAnchor {limits.MaxMultiFinishingPerMajorAnchor}."));
                }
            }
        }

        private sealed class SlotKeyComparer : IEqualityComparer<(EntityId ParentPartId, AnchorKind AnchorKind, string? AnchorSlotId)>
        {
            public bool Equals((EntityId ParentPartId, AnchorKind AnchorKind, string? AnchorSlotId) x, (EntityId ParentPartId, AnchorKind AnchorKind, string? AnchorSlotId) y)
                => x.ParentPartId.Equals(y.ParentPartId) &&
                   x.AnchorKind == y.AnchorKind &&
                   string.Equals(x.AnchorSlotId, y.AnchorSlotId, StringComparison.Ordinal);

            public int GetHashCode((EntityId ParentPartId, AnchorKind AnchorKind, string? AnchorSlotId) obj)
                => HashCode.Combine(obj.ParentPartId, obj.AnchorKind, obj.AnchorSlotId ?? string.Empty);
        }
    }
}
