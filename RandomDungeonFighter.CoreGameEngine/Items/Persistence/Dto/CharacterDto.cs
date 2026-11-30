using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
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
        public double? Essence {get;set;}
        public CharacterDeathDto? Death {get;set;}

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

        // Dungeon completion records
        public List<DungeonCompletionRecordDto> CompletedDungeons { get; set; } = new();
    }

    public sealed class AttributesDto
    {
        public double Strength { get; set; }
        public double MagicalAttribute { get; set; }
    }

    public sealed class CraftingDto
    {
        public Dictionary<string, double> Skills { get; set; } = new();
        public AptitudesDto Aptitudes { get; set; } = new();
    }

    public sealed class AptitudesDto
    {
        public double Physical { get; set; }
        public double Precision { get; set; }
        public double Arcane { get; set; }
    }

    public sealed class LifeforceDto
    {
        public double Current { get; set; }
        public double Max { get; set; }
        public double RegenPerSecond { get; set; }
        public bool IsExhausted { get; set; }
        public double ExhaustionCooldownSecondsRemaining { get; set; }
    }

    public sealed class StaminaDto
    {
        public double Current { get; set; } = 100;
        public double Max { get; set; } = 100;
        public double RegenPerSecond {get;set;}=5;
    }

    public sealed class CharacterDeathDto
    {
        public bool IsDead {get;set;}
        public double DeathGameTime {get;set;}
        public int Stage {get;set;}
        public float FacingAngleAtDeath {get;set;}
        public uint BloodColorPacked {get;set;}
        public string? CauseOfDeath {get;set;}
        public int StackHeight {get;set;}=1;
        public int HitCount {get;set;}
        public double CorpseIntegrity {get;set;}=50;
        public List<DeathTimerDto> ActiveTimers {get;set;}=new();
    }

    public sealed class InventoryDto
    {
        public List<string> ItemIds { get; set; } = new();
        public List<MaterialStackDto> Materials { get; set; } = new();
        public List<ResourceChunkEntityDto> ResourceChunks { get; set; } = new();
        public List<PlacedObjectDto> HeldBodyParts { get; set; } = new();
    }

    public sealed class MaterialStackDto
    {
        public string MaterialId { get; set; } = string.Empty;
        public int MQ { get; set; }
        public double Quantity { get; set; }
        public int Yield { get; set; } = 100;
    }

    public sealed class EquipmentDto
    {
        public Dictionary<string, string> Slots { get; set; } = new();
    }

    public sealed class DungeonCompletionRecordDto
    {
        public string DungeonName { get; set; } = "";
        public string CompletedAtUtc { get; set; } = "";
        public int Difficulty { get; set; }
        public string BossName { get; set; } = "";
        public double BossStrength { get; set; }
    }
}
