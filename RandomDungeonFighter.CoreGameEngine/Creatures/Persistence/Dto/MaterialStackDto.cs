namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto
{
    public sealed class MaterialStackDto
    {
        public string MaterialId { get; set; } = string.Empty;
        public int MQ { get; set; }
        public double Quantity { get; set; }
        public int Yield { get; set; } = 100;
    }
}
