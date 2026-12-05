using global::Godot;
using MineIT.Godot.GraphicsEngine.Rendering.Primitives;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

public static class SurfaceWaterMaterialFactory
{
    public static Texture2D CreateFreshWaterTexture() =>
        ProceduralTextureFactory.CreateSolidColorTexture(new Color(.12f, .38f, .72f, 1));

    public static ShaderMaterial Create(Color fogColor, float fogStart, float fogEnd,
        Texture2D waterTexture, float alpha)
    {
        ArgumentNullException.ThrowIfNull(waterTexture);
        var code = """
            shader_type spatial;
            render_mode blend_mix, cull_back, diffuse_lambert, specular_disabled, fog_disabled;
            uniform sampler2D water_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform float water_alpha;
            varying float shore_fade;
            """ + "\n" + TerrainShaderMaterialFactory.FogUniforms + "\n" + """
            void vertex() {
                shore_fade = UV2.x;
                world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            }
            void fragment() {
                ALBEDO = apply_horizontal_fog(texture(water_map, UV).rgb, world_position, CAMERA_POSITION_WORLD);
                ALPHA = clamp(shore_fade, 0.0, 1.0) * water_alpha;
            }
            """;
        var material = TerrainShaderMaterialFactory.Create(code, fogColor, fogStart, fogEnd);
        material.SetShaderParameter("water_map", waterTexture);
        material.SetShaderParameter("water_alpha", alpha);
        return material;
    }

    public static Texture2D ResolveTexture(SurfaceWaterMaterialKey key, SurfaceLiquidTextureSet textures,
        Texture2D freshWater) => key.LiquidKind switch
    {
        SurfaceLiquidKind.Methane => textures.MethaneLake,
        SurfaceLiquidKind.Lava => textures.LavaLake,
        SurfaceLiquidKind.Acid or SurfaceLiquidKind.ToxicChemical => textures.ToxicLake,
        SurfaceLiquidKind.FreshWater when key.WaterBodyKind == SurfaceWaterBodyKind.Lake => textures.WaterLake,
        _ => freshWater,
    };
}
