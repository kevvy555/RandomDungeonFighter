using System.Collections.Generic;

namespace RandomDungeonFighter.Core.Models;

public sealed class CharactersDocument
{
    public List<Character> Characters { get; set; } = [];
}
