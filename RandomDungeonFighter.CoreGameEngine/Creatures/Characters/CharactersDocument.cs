using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

public sealed class CharactersDocument
{
    public Guid? CurrentCharacterId { get; set; }
    public List<CharacterDto> Characters { get; set; } = [];
}
