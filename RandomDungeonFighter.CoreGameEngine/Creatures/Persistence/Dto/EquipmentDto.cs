namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto
{
    public sealed class EquipmentDto
    {
        public Dictionary<string, string> Slots { get; set; } = new();
    }
}
