using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.Services;

public sealed class CharacterService
{
    private readonly ICharacterStore _store;
    private Character? _currentCharacter;

    public Character? CurrentCharacter => _currentCharacter;

    public CharacterService(ICharacterStore store)
    {
        _store = store;
    }

    public async Task<bool> AnyCharactersAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        return doc.Characters.Count > 0;
    }

    public async Task<List<Character>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);
        return doc.Characters.ToList();
    }

    public async Task<Character> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var doc = await _store.GetAsync(cancellationToken);

        var created = new Character
        {
            Id = Guid.NewGuid(),
            Name = name
        };

        doc.Characters.Add(created);
        await _store.SaveAsync(doc, cancellationToken);
        return created;
    }

    public void SetCurrentCharacter(Character? character)
    {
        _currentCharacter = character;
    }

    public Character? GetCurrentCharacter()
    {
        return _currentCharacter;
    }
}
