using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public enum CharacterRace
{
    Elf,
    Human,
    Dwarf
}

public enum CharacterClass
{
    Wizard,
    Warrior
}

public sealed class Character : WorldObjectBase
{
    // Existing gameplay properties
    public CharacterRace Race { get; set; } = CharacterRace.Human;
    public CharacterClass Class { get; set; } = CharacterClass.Warrior;
    public float BaseDamage { get; set; } = 25f;

    // Items system integration - Lifeforce
    public double LifeforceCurrent { get; set; } = 100.0;
    public double LifeforceMax { get; set; } = 100.0;
    public double LifeforceRegenPerSecond { get; set; } = 1.0;

    // Items system integration - Encumbrance
    public double CurrentCarryMass { get; set; } = 0.0;
    public double MaxCarryMass { get; set; } = 100.0;

    // Items system integration - Stats (strength, crafting aptitude, etc.)
    public Dictionary<string, double> Stats { get; } = new()
    {
        ["Strength"] = 10.0,
        ["Dexterity"] = 10.0,
        ["Intelligence"] = 10.0,
        ["CraftingSkill"] = 5.0
    };

    // Items system integration - Inventory (simple for now)
    public List<EntityId> EquippedItemIds { get; } = new();
    public List<EntityId> InventoryItemIds { get; } = new();

    /// <summary>
    /// Converts this gameplay character to the minimal CharacterInstance used by items validation.
    /// </summary>
    public CharacterInstance ToItemsCharacter()
    {
        // Use existing Guid ID
        var entityId = new EntityId(this.Id);

        var itemsChar = new CharacterInstance(entityId)
        {
            LifeforceCurrent = this.LifeforceCurrent,
            LifeforceMax = this.LifeforceMax,
            LifeforceRegenPerSecond = this.LifeforceRegenPerSecond,
            CurrentCarryMass = this.CurrentCarryMass,
            MaxCarryMass = this.MaxCarryMass
        };

        // Copy stats
        foreach (var stat in this.Stats)
        {
            itemsChar.Stats[stat.Key] = stat.Value;
        }

        return itemsChar;
    }

    /// <summary>
    /// Updates this character from an items CharacterInstance (e.g., after crafting).
    /// </summary>
    public void UpdateFromItemsCharacter(CharacterInstance itemsChar)
    {
        this.LifeforceCurrent = itemsChar.LifeforceCurrent;
        this.LifeforceMax = itemsChar.LifeforceMax;
        this.LifeforceRegenPerSecond = itemsChar.LifeforceRegenPerSecond;
        this.CurrentCarryMass = itemsChar.CurrentCarryMass;
        this.MaxCarryMass = itemsChar.MaxCarryMass;

        // Update stats
        foreach (var stat in itemsChar.Stats)
        {
            this.Stats[stat.Key] = stat.Value;
        }
    }
}
