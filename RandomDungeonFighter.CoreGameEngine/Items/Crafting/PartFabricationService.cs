using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public sealed class PartFabricationService : IPartFabricationService
    {
        private readonly IValidationService _validation;

        public PartFabricationService(IValidationService validation)
        {
            _validation = validation;
        }

        public CraftPartResult Craft(CraftPartRequest request, IDefinitionStore defs)
        {
            return CraftInternal(request, defs, chunkResolver: null);
        }

        public CraftPartResult Craft(CraftPartRequest request, IDefinitionStore defs,
            Func<EntityId, ResourceChunkEntity?> chunkResolver)
        {
            return CraftInternal(request, defs, chunkResolver);
        }

        private CraftPartResult CraftInternal(CraftPartRequest request, IDefinitionStore defs,
            Func<EntityId, ResourceChunkEntity?>? chunkResolver)
        {
            var events = new List<IGameEvent>();

            // Validate the request
            var ctx = new ValidationContext(
                GameMode.PvE,
                new DefinitionVersion("v1.0"),
                DefaultHardLimits.Create(),
                ValidationScope.Crafting);

            var validation = _validation.ValidateCraftRequest(request, ctx);
            if (!validation.IsValid)
            {
                var reasons = string.Join("; ", GetViolationMessages(validation));
                throw new InvalidOperationException($"CraftPartRequest validation failed: {reasons}");
            }

            // Resolve the part definition
            if (!defs.TryGetPart(request.PartDefId, out var partDef))
                throw new InvalidOperationException($"Part definition '{request.PartDefId}' not found.");

            // Material category check
            if (partDef.AllowedMaterialCategories != null &&
                defs.TryGetMaterial(request.PrimaryMaterialId, out var matDef))
            {
                if (!partDef.AllowedMaterialCategories.Contains(matDef.Category))
                    throw new InvalidOperationException(
                        $"Material '{matDef.DisplayName}' (category {matDef.Category}) is not allowed for part '{partDef.DisplayName}'.");
            }

            // Consume resource chunks when a resolver is provided and chunk IDs are specified
            if (chunkResolver != null && request.AdditionalChunkIds.Count > 0)
            {
                var partVolume = partDef.DefaultWidth * partDef.DefaultHeight * partDef.DefaultDepth;
                var density = defs.TryGetMaterial(request.PrimaryMaterialId, out var md)
                    ? md.BaseProps.Density : 1.0;
                var requiredMass = partDef.MetresPerAuthoringUnit.HasValue
                    ? PhysicalItemMeasurements.MaterialCost(partDef,defs.GetMaterial(request.PrimaryMaterialId))*
                        Math.Abs(request.BuildParameters.DefaultTransform.ScaleX*request.BuildParameters.DefaultTransform.ScaleY)
                    : partVolume * density;

                var resolvedChunks = new List<ResourceChunkEntity>();
                foreach (var chunkId in request.AdditionalChunkIds)
                {
                    var chunk = chunkResolver(chunkId);
                    if (chunk is null || !chunk.IsActive)
                        throw new InvalidOperationException($"Resource chunk '{chunkId}' not found or inactive.");
                    if (chunk.MaterialId != request.PrimaryMaterialId)
                        throw new InvalidOperationException(
                            $"Resource chunk '{chunkId}' material '{chunk.MaterialId}' does not match required '{request.PrimaryMaterialId}'.");
                    resolvedChunks.Add(chunk);
                }

                var totalAvailable = resolvedChunks.Sum(c => c.Mass);
                if (totalAvailable < requiredMass * 0.99)
                    throw new InvalidOperationException(
                        $"Insufficient chunk mass: need {requiredMass:F2} kg, have {totalAvailable:F2} kg.");

                // Consume mass from the provided chunks
                var remaining = requiredMass;
                foreach (var chunk in resolvedChunks.OrderByDescending(c => c.Mass))
                {
                    if (remaining <= 0.0) break;
                    var consumed = ResourceChunkService.ConsumeMass(chunk, remaining);
                    remaining -= consumed;
                }

                events.Add(new GameEvent(
                    DateTimeOffset.UtcNow.Ticks,
                    "ChunksConsumed",
                    new Dictionary<string, string>
                    {
                        ["RequiredMass"] = $"{requiredMass:F2}",
                        ["ChunkCount"] = request.AdditionalChunkIds.Count.ToString(),
                    }));
            }

            // AQ = capped crafting skill; MQ = from the material stack
            var aq = Math.Clamp(request.MaterialMQ, 0, 100);
            var mq = request.MaterialMQ;

            // Compute initial instability based on crafting quality gap
            var aqNorm = aq / 100.0;
            var initialInstability = (int)((1.0 - aqNorm) * 15);

            // Build the ItemPartComponent — successor to PartInstance
            var transform3d = Transform3D.From2D(request.BuildParameters.DefaultTransform);
            var part = new ItemPartComponent(
                EntityId.New(),
                request.PartDefId,
                request.PrimaryMaterialId,
                mq,
                aq,
                transform3d,
                new DurabilityState(1.0),
                new InstabilityState(initialInstability),
                width: partDef.DefaultWidth,
                height: partDef.DefaultHeight,
                depth: partDef.DefaultDepth);

            events.Add(new GameEvent(
                DateTimeOffset.UtcNow.Ticks,
                "PartCrafted",
                new Dictionary<string, string>
                {
                    ["PartId"] = part.PartId.Value.ToString(),
                    ["PartDef"] = partDef.DisplayName,
                    ["MQ"] = mq.ToString(),
                    ["AQ"] = aq.ToString(),
                    ["Instability"] = $"{initialInstability:F3}"
                }));

            return new CraftPartResult(part, events);
        }

        private static IEnumerable<string> GetViolationMessages(ValidationResult result)
        {
            foreach (var v in result.Violations)
                yield return v.Message;
        }
    }
}
