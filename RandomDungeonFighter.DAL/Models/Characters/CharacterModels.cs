namespace RandomDungeonFighter.DAL.Models.Characters;

public sealed class CharactersDocument
{
    public List<Character> Characters { get; set; } = [];
}

public sealed class Character
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
}
