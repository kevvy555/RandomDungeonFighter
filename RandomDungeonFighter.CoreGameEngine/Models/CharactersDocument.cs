using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class CharactersDocument
{
    public List<CharacterDto> Characters { get; set; } = [];
}
