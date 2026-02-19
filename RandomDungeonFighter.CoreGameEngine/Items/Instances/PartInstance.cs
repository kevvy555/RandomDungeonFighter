using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    public sealed class PartInstance
    {
        public EntityId PartId { get; init; }
        public DefinitionId DefinitionId { get; init; }
        public DefinitionId MaterialId { get; init; }

        public int MQ { get; set; }
        public int AQ { get; set; }

        public Transform2D Transform { get; set; }
        public DurabilityState Durability { get; set; }
        public InstabilityState Instability { get; set; }

        public PartInstance(
            EntityId partId,
            DefinitionId definitionId,
            DefinitionId materialId,
            int mq,
            int aq,
            Transform2D transform,
            DurabilityState durability,
            InstabilityState instability)
        {
            PartId = partId;
            DefinitionId = definitionId;
            MaterialId = materialId;
            MQ = mq;
            AQ = aq;
            Transform = transform;
            Durability = durability;
            Instability = instability;
        }
    }
}
