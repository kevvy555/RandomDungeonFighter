using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Interfaces;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    public sealed class ItemInstance : IComposite<ItemPartComponent>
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

        // ── Placement / World Presence ───────────────────────────────────
        /// <summary>Whether this item can be placed as a world object.</summary>
        public bool IsPlaceable { get; set; }

        /// <summary>Whether this item can be equipped/worn by a creature.</summary>
        public bool IsWearable { get; set; }

        /// <summary>
        /// How this item is equipped when it has multiple parts.
        /// Individual = equip each part separately; Separable = equip as one action, parts removable;
        /// Inseparable = equip as one action, parts cannot be separated without breaking.
        /// </summary>
        public EquipMode EquipMode { get; set; } = EquipMode.Individual;

        /// <summary>
        /// World presence when the item is placed in the world.
        /// <see langword="null"/> when the item is carried or in a container.
        /// </summary>
        public IWorldPresence? WorldPresence { get; set; }

        /// <summary>
        /// Physical condition state (Active / Damaged / Destroyed).
        /// Distinct from <see cref="LifecycleState"/>, which tracks the construction workflow.
        /// </summary>
        public Items.Common.LifecycleState PhysicalLifecycleState { get; set; } = Items.Common.LifecycleState.Active;

        /// <summary>True when this item is a scrap remnant of a destroyed item.</summary>
        public bool IsScrap { get; set; }

        /// <summary>
        /// Armour coverage mappings for this item, describing which body parts are covered
        /// by which item parts, with per-part durability.
        /// <see langword="null"/> for non-armour items.
        /// </summary>
        public List<ArmourPartCoverage>? ArmourCoverage { get; set; }

        public ItemInstance(SchemaVersion schemaVersion, DefinitionVersion definitionVersion, EntityId itemId, EntityId rootPartId)
        {
            SchemaVersion = schemaVersion;
            DefinitionVersion = definitionVersion;
            ItemId = itemId;
            RootPartId = rootPartId;
        }

        /// <summary><see cref="IComposite{T}"/> implementation — components are item parts.</summary>
        IReadOnlyList<ItemPartComponent> IComposite<ItemPartComponent>.Components
            => new List<ItemPartComponent>(Parts.Values);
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
