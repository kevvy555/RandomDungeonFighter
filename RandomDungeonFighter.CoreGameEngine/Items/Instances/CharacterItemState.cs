using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    public sealed record MaterialStack(DefinitionId MaterialId, int MQ, double Quantity, int Yield = 100);

    public sealed record CharacterAttributes(double Strength, double MagicalAttribute);

    public sealed record CraftingAptitudes(double Physical, double Precision, double Arcane);

    public sealed record CraftingProfile(
        IReadOnlyDictionary<DefinitionId, double> Skills,
        CraftingAptitudes Aptitudes);

    public sealed record LifeforceState(
        double Current,
        double Max,
        bool IsExhausted,
        double ExhaustionCooldownSecondsRemaining);

    public sealed record StaminaState(double Current, double Max);

    public sealed record InventoryState(IReadOnlyList<EntityId> ItemIds, IReadOnlyList<MaterialStack> Materials);

    public sealed record EquipmentState(EntityId? MainHandItemId, EntityId? OffHandItemId, IReadOnlyList<EntityId> ArmorItemIds);

    /// <summary>
    /// Extended character state combining Items system + gameplay attributes.
    /// Merges the minimal CharacterInstance with full character state for crafting + equipment.
    /// Inherit from CharacterInstance if you need to share both minimal and full state.
    /// </summary>
    public sealed class CharacterInstanceState
    {
        // Schema & versioning
        public SchemaVersion SchemaVersion { get; init; }
        public DefinitionVersion DefinitionVersion { get; init; }

        // Identity
        public EntityId CharacterId { get; init; }

        // Attributes & progression
        public CharacterAttributes Attributes { get; set; }
        public CraftingProfile Crafting { get; set; }

        // Resource states
        public LifeforceState Lifeforce { get; set; }
        public StaminaState Stamina { get; set; }

        // Inventory & equipment
        public InventoryState Inventory { get; set; }
        public EquipmentState Equipped { get; set; }

        // Encumbrance tracking (derived from inventory)
        public double CurrentCarryMass { get; set; }
        public double MaxCarryMass { get; set; }

        // Stats dictionary (for flexibility - mirrors minimal CharacterInstance)
        public Dictionary<string, double> Stats { get; } = new();

        public CharacterInstanceState(
            SchemaVersion schemaVersion,
            DefinitionVersion definitionVersion,
            EntityId characterId,
            CharacterAttributes attributes,
            CraftingProfile crafting,
            LifeforceState lifeforce,
            StaminaState stamina,
            InventoryState inventory,
            EquipmentState equipped)
        {
            SchemaVersion = schemaVersion;
            DefinitionVersion = definitionVersion;
            CharacterId = characterId;
            Attributes = attributes;
            Crafting = crafting;
            Lifeforce = lifeforce;
            Stamina = stamina;
            Inventory = inventory;
            Equipped = equipped;
            CurrentCarryMass = 0.0;
            MaxCarryMass = 100.0;
        }
    }
}
