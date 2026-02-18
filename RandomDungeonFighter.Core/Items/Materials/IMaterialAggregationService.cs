using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Materials
{
    public interface IMaterialAggregationService
    {
        /// <summary>
        /// Aggregates a part's materials into a single effective property set.
        /// Current runtime supports any material for any part; additional materials are treated as minor alloy/overlay inputs.
        /// </summary>
        AggregatedMaterialResult AggregateForPart(
            PartInstance part,
            IReadOnlyList<MaterialStack>? additionalMaterials,
            IDefinitionStore defs);

        /// <summary>
        /// Aggregates raw input materials into an effective output (for processing/refining flows).
        /// </summary>
        AggregatedMaterialResult AggregateForMaterialProcessing(
            IReadOnlyList<MaterialStack> inputs,
            DefinitionId outputMaterialId,
            int outputMQ,
            IDefinitionStore defs);
    }
}
