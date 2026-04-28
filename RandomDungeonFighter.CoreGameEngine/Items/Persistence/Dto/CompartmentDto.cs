namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class CompartmentDto
    {
        public double MaxVolume { get; set; }
        public double MaxWeight { get; set; }
        public double CurrentVolume { get; set; }
        public double CurrentWeight { get; set; }
        public float AccessSpeed { get; set; } = 1.0f;
        public bool IsDetachable { get; set; }
        public List<string> ContentIds { get; set; } = new();
    }
}
