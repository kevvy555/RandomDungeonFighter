using global::Godot;
using MineIT.WorldGeneration.Planet.Types;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

/// <summary>
/// Geometry-mask overlay ground textures layered on top of the biome blend
/// (beach near shorelines, mountain-top snow at high altitude). Slope-rock reuses
/// the biome BarrenRock texture, so it is not stored here.
/// Temperate-only for now; per-branch overlays are tuned in a later pass.
/// </summary>
public sealed class SurfaceGroundOverlayTextures
{
    private const string BeachTextureUrl = "Textures/Ground/BeachSand";
    private const string MountainTopSnowTextureUrl = "Textures/Ground/Snow";

    public SurfaceGroundOverlayTextures(Texture2D beach, Texture2D mountainTopSnow)
    {
        Beach = RequireTexture(beach, nameof(beach));
        MountainTopSnow = RequireTexture(mountainTopSnow, nameof(mountainTopSnow));
    }

    public Texture2D Beach { get; }

    public Texture2D MountainTopSnow { get; }

    public static string ResolveBeachTextureUrl(PlanetType planetType) => BeachTextureUrl;

    public static string ResolveMountainTopSnowTextureUrl(PlanetType planetType) => MountainTopSnowTextureUrl;

    private static Texture2D RequireTexture(Texture2D? texture, string name) =>
        texture ?? throw new InvalidOperationException($"Overlay ground texture '{name}' is not loaded.");
}
