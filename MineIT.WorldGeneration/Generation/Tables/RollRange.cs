namespace MineIT.WorldGeneration.Generation.Tables;

public readonly record struct RollRange(double Min, double Max)
{
    public double Lerp(double t) => Min + ((Max - Min) * t);
}
