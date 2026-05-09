using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Materials
{
    public interface IMaterialAggregationService
    {
        /// <summary>
        /// Aggregates a part's materials using physical resource chunks as additional inputs.
        /// Mass is used as the weighting factor instead of abstract quantity.
        /// </summary>
        AggregatedMaterialResult AggregateForPart(
            ItemPartComponent part,
            IReadOnlyList<ResourceChunkEntity>? additionalChunks,
            IDefinitionStore defs);

        /// <summary>
        /// Aggregates raw resource chunks into an effective output for processing.
        /// </summary>
        AggregatedMaterialResult AggregateForChunkProcessing(
            IReadOnlyList<ResourceChunkEntity> inputs,
            DefinitionId outputMaterialId,
            IDefinitionStore defs);
    }
}
