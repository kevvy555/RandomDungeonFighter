using global::Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

public sealed class SurfaceLiquidTextureSet
{
    public SurfaceLiquidTextureSet(Texture2D waterLake, Texture2D methaneLake, Texture2D lavaLake, Texture2D toxicLake)
    {
        ArgumentNullException.ThrowIfNull(waterLake);
        ArgumentNullException.ThrowIfNull(methaneLake);
        ArgumentNullException.ThrowIfNull(lavaLake);
        ArgumentNullException.ThrowIfNull(toxicLake);

        WaterLake = waterLake;
        MethaneLake = methaneLake;
        LavaLake = lavaLake;
        ToxicLake = toxicLake;
    }

    public Texture2D WaterLake { get; }

    public Texture2D MethaneLake { get; }

    public Texture2D LavaLake { get; }

    public Texture2D ToxicLake { get; }
}
