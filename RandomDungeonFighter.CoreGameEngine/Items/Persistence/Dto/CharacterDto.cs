using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class CharacterDto
    {
        public int SchemaVersion { get; set; }
        public string DefinitionVersion { get; set; } = string.Empty;

        public string CharacterId { get; set; } = string.Empty;

        public AttributesDto Attributes { get; set; } = new();
        public CraftingDto Crafting { get; set; } = new();
        public LifeforceDto Lifeforce { get; set; } = new();
        public StaminaDto Stamina { get; set; } = new();
        public InventoryDto Inventory { get; set; } = new();
        public EquipmentDto Equipped { get; set; } = new();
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
        public bool IsExhausted { get; set; }
        public double ExhaustionCooldownSecondsRemaining { get; set; }
    }

    public sealed class StaminaDto
    {
        public double Current { get; set; }
        public double Max { get; set; }
    }

    public sealed class InventoryDto
    {
        public List<string> ItemIds { get; set; } = new();
        public List<MaterialStackDto> Materials { get; set; } = new();
    }

    public sealed class MaterialStackDto
    {
        public string MaterialId { get; set; } = string.Empty;
        public int MQ { get; set; }
        public double Quantity { get; set; }
    }

    public sealed class EquipmentDto
    {
        public string? MainHandItemId { get; set; }
        public string? OffHandItemId { get; set; }
        public List<string> ArmorItemIds { get; set; } = new();
    }
}
