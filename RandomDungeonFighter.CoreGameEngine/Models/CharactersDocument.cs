using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class CharactersDocument
{
    public Guid? CurrentCharacterId { get; set; }
    public List<CharacterDto> Characters { get; set; } = [];
}
