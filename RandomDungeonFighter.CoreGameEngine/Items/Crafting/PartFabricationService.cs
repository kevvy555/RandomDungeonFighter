using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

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

            // AQ = capped crafting skill; MQ = from the material stack
            var aq = Math.Clamp(request.MaterialMQ, 0, 100);
            var mq = request.MaterialMQ;

            // Compute initial instability based on crafting quality gap
            var aqNorm = aq / 100.0;
            var initialInstability = (int)((1.0 - aqNorm) * 15);

            // Build the PartInstance
            var part = new PartInstance(
                EntityId.New(),
                request.PartDefId,
                request.PrimaryMaterialId,
                mq,
                aq,
                request.BuildParameters.DefaultTransform,
                new DurabilityState(1.0),
                new InstabilityState(initialInstability));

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
