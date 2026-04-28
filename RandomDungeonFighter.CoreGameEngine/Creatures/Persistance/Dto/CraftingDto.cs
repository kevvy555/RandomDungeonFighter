namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Dto
{
    public sealed class CraftingDto
    {
        public Dictionary<string, double> Skills { get; set; } = new();
        public AptitudesDto Aptitudes { get; set; } = new();
    }
}
