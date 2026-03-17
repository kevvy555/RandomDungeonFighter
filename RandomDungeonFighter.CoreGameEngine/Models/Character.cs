using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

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

public sealed class Character : GameEntity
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

    // Items system integration - Inventory & Equipment
    public Inventory Inventory { get; } = new();
    public Equipment Equipment { get; } = new();

    // Raw material storage (mined resources before processing)
    private readonly List<MaterialStack> _materialBag = new();
    public IReadOnlyList<MaterialStack> MaterialBag => _materialBag;

    /// <summary>
    /// Adds a raw material to the bag. If the same <see cref="MaterialStack.MaterialId"/>
    /// and <see cref="MaterialStack.MQ"/> already exist, quantities are merged.
    /// </summary>
    public void AddMaterial(MaterialStack stack)
    {
        for (var i = 0; i < _materialBag.Count; i++)
        {
            var existing = _materialBag[i];
            // Only stack materials with identical MaterialId, MQ AND Yield.
            // Different yields must stay separate so each deposit retains its exact yield.
            if (existing.MaterialId == stack.MaterialId && existing.MQ == stack.MQ && existing.Yield == stack.Yield)
            {
                _materialBag[i] = existing with { Quantity = existing.Quantity + stack.Quantity };
                return;
            }
        }
        _materialBag.Add(stack);
    }

    /// <summary>
    /// Converts this gameplay character to the minimal CharacterInstance used by items validation.
    /// </summary>
    public CharacterInstance ToItemsCharacter()
    {
        var itemsChar = new CharacterInstance(this.Id)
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
