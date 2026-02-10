namespace RandomDungeonFighter.Application.DungeonGen;

public sealed class DungeonDensityMap
{
    public int Width { get; }
    public int Height { get; }

    // Signed density field (row-major):
    //  density < 0 => empty/floor
    //  density > 0 => solid/wall
    //  density == 0 => boundary
    public float[] Density { get; }

    public DungeonDensityMap(int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        Width = width;
        Height = height;
        Density = new float[width * height];
    }

    public ref float At(int x, int y) => ref Density[(y * Width) + x];

    public float Sample(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return 1f;

        return Density[(y * Width) + x];
    }
}
