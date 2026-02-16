using System;
using RandomDungeonFighter.Core.WorldObjects;

namespace RandomDungeonFighter.Core.Models;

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
    public CharacterRace Race { get; set; } = CharacterRace.Human;
    public CharacterClass Class { get; set; } = CharacterClass.Warrior;
    public float BaseDamage { get; set; } = 25f;
}
