namespace RandomDungeonFighter.Application.Characters;

public sealed class CharacterService
{
    private readonly ICharacterStore _store;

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
}
