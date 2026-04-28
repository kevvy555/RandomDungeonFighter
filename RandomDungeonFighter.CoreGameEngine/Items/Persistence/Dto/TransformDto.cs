namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class TransformDto
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double RotationDeg { get; set; }
        public double ScaleX { get; set; } = 1.0;
        public double ScaleY { get; set; } = 1.0;
        public double ScaleZ { get; set; } = 1.0;
    }
}
