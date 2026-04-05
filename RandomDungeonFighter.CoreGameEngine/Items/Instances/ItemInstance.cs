using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    public sealed class ItemInstance
    {
        public SchemaVersion SchemaVersion { get; init; }
        public DefinitionVersion DefinitionVersion { get; init; }

        public EntityId ItemId { get; init; }
        public EntityId RootPartId { get; set; }

        public string Name { get; set; } = string.Empty;

        public Dictionary<EntityId, ItemPartComponent> Parts { get; } = new();
        public List<ConnectionInstance> Connections { get; } = new();

        public HashSet<string> Tags { get; } = new(StringComparer.OrdinalIgnoreCase);
        public EntityId? OwnerCharacterId { get; set; }

        public ItemLifecycleState LifecycleState { get; set; } = ItemLifecycleState.Draft;

        public ItemStressState StressState { get; } = new();
        public ItemMagicState MagicState { get; } = new();

        public ItemInstance(SchemaVersion schemaVersion, DefinitionVersion definitionVersion, EntityId itemId, EntityId rootPartId)
        {
            SchemaVersion = schemaVersion;
            DefinitionVersion = definitionVersion;
            ItemId = itemId;
            RootPartId = rootPartId;
        }
    }

    public sealed class ItemStressState
    {
        public double CurrentStress { get; set; } = 0.0;
        public double MaxTolerance { get; set; } = 100.0;
        public Dictionary<string, double> ConnectionStress { get; } = new();

        public bool IsOverstressed => CurrentStress > MaxTolerance;
    }

    public sealed class ItemMagicState
    {
        public double CurrentEnergy { get; set; } = 0.0;
        public double MaxEnergy { get; set; } = 100.0;
        public double InstabilityLevel { get; set; } = 0.0;
        public HashSet<string> MagicDependentJoints { get; } = new();
        public bool IsMagicDependent { get; set; } = false;
        public double PassiveDrainPerMinuteEstimate { get; set; } = 0.0;

        public bool IsCollapsed => InstabilityLevel >= 1.0;
        public bool IsEnergyDepleted => CurrentEnergy <= 0.0;
    }
}
