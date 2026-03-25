using System.Collections.Generic;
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

    // Items system integration - Essence (extracted from materials)
    public double Essence { get; set; } = 0.0;

    // Items system integration - Encumbrance
    public double CurrentCarryMass { get; set; } = 0.0;
    public double MaxCarryMass { get; set; } = 100.0;

    // Items system integration - Stats
    public double Strength { get; set; } = 10.0;
    public double Dexterity { get; set; } = 10.0;
    public double Intelligence { get; set; } = 10.0;
    public double CraftingSkill { get; set; } = 5.0;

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
    /// Removes a material stack at the given index from the bag.
    /// Returns <c>true</c> if the index was valid and the stack was removed.
    /// </summary>
    public bool RemoveMaterial(int index)
    {
        if (index < 0 || index >= _materialBag.Count)
            return false;

        _materialBag.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Clears all material stacks from the bag.
    /// </summary>
    public void ClearMaterialBag() => _materialBag.Clear();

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
            MaxCarryMass = this.MaxCarryMass,
            Essence = this.Essence,
            Strength = this.Strength,
            Dexterity = this.Dexterity,
            Intelligence = this.Intelligence,
            CraftingSkill = this.CraftingSkill
        };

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
        this.Essence = itemsChar.Essence;
        this.Strength = itemsChar.Strength;
        this.Dexterity = itemsChar.Dexterity;
        this.Intelligence = itemsChar.Intelligence;
        this.CraftingSkill = itemsChar.CraftingSkill;
    }
}
