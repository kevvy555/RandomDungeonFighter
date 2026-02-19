namespace RandomDungeonFighter.CoreGameEngine.Items.Common
{
    public sealed record Transform2D(
        double X,
        double Y,
        double RotationDeg,
        double ScaleX,
        double ScaleY);

    public sealed record DurabilityState(double Current01); // 0..1

    public sealed record InstabilityState(int Current); // 0..Max
}
