using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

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

public enum CharacterKind
{
    Player,
    Monster
}

/// <summary>
/// Player/monster character. Extends <see cref="CreatureEntity"/> which provides
/// body parts, stats, inventory, equipment, spatial presence, and combat support.
/// This class adds only character-specific properties not covered by the unified hierarchy.
/// </summary>
public class Character : CreatureEntity
{
    // Character-specific properties not in CreatureEntity
    public float HealthRegenPerSecond { get; set; } = 1f;
}
