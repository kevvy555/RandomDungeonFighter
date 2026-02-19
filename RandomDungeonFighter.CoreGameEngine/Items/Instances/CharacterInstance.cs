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

        // Optional: arbitrary numeric stats (strength, crafting aptitude, etc.)
        public Dictionary<string, double> Stats { get; } = new();

        public CharacterInstance(EntityId characterId)
        {
            CharacterId = characterId;
        }
    }
}
