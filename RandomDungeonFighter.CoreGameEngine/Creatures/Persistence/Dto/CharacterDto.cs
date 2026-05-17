using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto
{
    public sealed class CharacterDto
    {
        public int SchemaVersion { get; set; }
        public string DefinitionVersion { get; set; } = string.Empty;

        // Identity
        public string CharacterId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string SpeciesId { get; set; } = string.Empty;

        // Gameplay
        public int Race { get; set; }
        public int Class { get; set; }
        public int Kind { get; set; }
        public float BaseDamage { get; set; }
        public bool IsDead { get; set; }
        public float Health { get; set; }
        public float MaxHealth { get; set; }
        public float HealthRegenPerSecond { get; set; }
        public string BodyMaterialId { get; set; } = "mat_flesh";
        public float VisionRange { get; set; } = 20f;
        public float VisionArcDegrees { get; set; } = 120f;

        // Body parts & blood (wound/bleed system)
        public List<BodyPartDto> BodyParts { get; set; } = new();
        public BloodStateDto? Blood { get; set; }

        // Items system - attributes & crafting (forward-compatible)
        public AttributesDto Attributes { get; set; } = new();
        public CraftingDto Crafting { get; set; } = new();

        // Resource states
        public LifeforceDto Lifeforce { get; set; } = new();
        public StaminaDto Stamina { get; set; } = new();

        // Encumbrance
        public double CurrentCarryMass { get; set; }
        public double MaxCarryMass { get; set; }

        // Stats (flexible key-value)
        public Dictionary<string, double> Stats { get; set; } = new();

        // Inventory (items are persisted separately; materials for future use)
        public InventoryDto Inventory { get; set; } = new();

        // Equipment (slot-based)
        public EquipmentDto Equipped { get; set; } = new();

        // Hand slots
        public HandSlotDto[] HandSlots { get; set; } = System.Array.Empty<HandSlotDto>();

        // Dominant hand side index (0 = left default)
        public int DominantHandSideIndex { get; set; } = 0;

        // Dungeon completion records
        public List<DungeonCompletionRecordDto> CompletedDungeons { get; set; } = new();
    }
}
