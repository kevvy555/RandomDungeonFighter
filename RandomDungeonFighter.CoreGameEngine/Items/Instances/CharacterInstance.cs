using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    /// <summary>
    /// Minimal character representation used by Items library validation and crafting.
    /// Used by the core items facade for stat computation and validation only.
    /// For full character state with inventory/equipment, use CharacterInstanceState.
    /// </summary>
    public sealed class CharacterInstance
    {
        public EntityId CharacterId { get; init; }

        // Core: inventory/encumbrance integration points
        public double CurrentCarryMass { get; set; }
        public double MaxCarryMass { get; set; }

        // Core: magical lifeforce integration points
        public double LifeforceCurrent { get; set; }
        public double LifeforceMax { get; set; }
        public double LifeforceRegenPerSecond { get; set; }

        // Core: stamina integration points
        public double StaminaCurrent { get; set; }
        public double StaminaMax { get; set; }
        public double StaminaRegenPerSecond { get; set; }

        // Core: essence (extracted from materials)
        public double Essence { get; set; }

        // Character stats
        public double Strength { get; set; } = 10.0;
        public double Dexterity { get; set; } = 10.0;
        public double Intelligence { get; set; } = 10.0;
        public double CraftingSkill { get; set; } = 5.0;

        /// <summary>
        /// Computed bridge dictionary for legacy/serialization consumers.
        /// Reads reflect the current field values; writes are not supported.
        /// </summary>
        public Dictionary<string, double> Stats => new()
        {
            ["Strength"] = Strength,
            ["Dexterity"] = Dexterity,
            ["Intelligence"] = Intelligence,
            ["CraftingSkill"] = CraftingSkill
        };

        public CharacterInstance(EntityId characterId)
        {
            CharacterId = characterId;
        }
    }
}
