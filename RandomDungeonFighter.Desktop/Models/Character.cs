using System;

namespace RandomDungeonFighter.Desktop.Models;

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

public sealed class Character
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public CharacterRace Race { get; set; } = CharacterRace.Human;
    public CharacterClass Class { get; set; } = CharacterClass.Warrior;
}
