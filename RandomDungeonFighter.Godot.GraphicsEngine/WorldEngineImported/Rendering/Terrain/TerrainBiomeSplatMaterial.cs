using Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

public static class TerrainBiomeSplatMaterial
{
    public static ShaderMaterial Create(SurfaceClimateBiomeGroundTextures climate,
        SurfaceGroundOverlayTextures overlays, Color fogColor, float fogStartDistance, float fogEndDistance)
    {
        ArgumentNullException.ThrowIfNull(climate);
        ArgumentNullException.ThrowIfNull(overlays);
        var code = """
            shader_type spatial;
            render_mode cull_disabled, diffuse_lambert, specular_disabled, fog_disabled;
            uniform sampler2D barren_rock_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D forest_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D wetland_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D desert_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D ice_field_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D cryogenic_field_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D volcanic_rock_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D lava_plain_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D ash_plain_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D toxic_wasteland_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D snow_plain_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D tundra_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D grassland_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D rocky_outcrop_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D beach_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            uniform sampler2D mountain_top_snow_map : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
            varying vec4 w0;
            varying vec4 w1;
            varying vec4 w2;
            varying vec4 w3;
            varying vec2 masks;
            """ + "\n" + TerrainShaderMaterialFactory.FogUniforms + "\n" + """
            void vertex() {
                w0 = CUSTOM0;
                w1 = CUSTOM1;
                w2 = CUSTOM2;
                w3 = CUSTOM3;
                masks = UV2;
                world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            }
            void fragment() {
                float weight_sum = w0.x + w0.y + w0.z + w0.w + w1.x + w1.y + w1.z + w1.w + w2.x + w2.y + w2.z + w2.w + w3.x + w3.y + clamp(w3.w, 0.0, 1.0);
                vec3 color;
                if (weight_sum < 0.0001) {
                    color = texture(grassland_map, UV).rgb;
                } else {
                    color = (w0.x * texture(barren_rock_map, UV).rgb
                        + w0.y * texture(forest_map, UV).rgb
                        + w0.z * texture(wetland_map, UV).rgb
                        + w0.w * texture(desert_map, UV).rgb
                        + w1.x * texture(ice_field_map, UV).rgb
                        + w1.y * texture(cryogenic_field_map, UV).rgb
                        + w1.z * texture(volcanic_rock_map, UV).rgb
                        + w1.w * texture(lava_plain_map, UV).rgb
                        + w2.x * texture(ash_plain_map, UV).rgb
                        + w2.y * texture(toxic_wasteland_map, UV).rgb
                        + w2.z * texture(snow_plain_map, UV).rgb
                        + w2.w * texture(tundra_map, UV).rgb
                        + w3.x * texture(grassland_map, UV).rgb
                        + w3.y * texture(rocky_outcrop_map, UV).rgb
                        + clamp(w3.w, 0.0, 1.0) * texture(beach_map, UV).rgb) / weight_sum;
                }
                color = mix(color, texture(beach_map, UV).rgb, clamp(w3.z, 0.0, 1.0));
                color = mix(color, texture(barren_rock_map, UV).rgb, clamp(masks.x, 0.0, 1.0));
                color = mix(color, texture(mountain_top_snow_map, UV).rgb, clamp(masks.y, 0.0, 1.0));
                ALBEDO = apply_horizontal_fog(color, world_position, CAMERA_POSITION_WORLD);
            }
            """;
        var material = TerrainShaderMaterialFactory.Create(code, fogColor, fogStartDistance, fogEndDistance);
        material.SetShaderParameter("barren_rock_map", climate.BarrenRock);
        material.SetShaderParameter("forest_map", climate.Forest);
        material.SetShaderParameter("wetland_map", climate.Wetland);
        material.SetShaderParameter("desert_map", climate.Desert);
        material.SetShaderParameter("ice_field_map", climate.IceField);
        material.SetShaderParameter("cryogenic_field_map", climate.CryogenicField);
        material.SetShaderParameter("volcanic_rock_map", climate.VolcanicRock);
        material.SetShaderParameter("lava_plain_map", climate.LavaPlain);
        material.SetShaderParameter("ash_plain_map", climate.AshPlain);
        material.SetShaderParameter("toxic_wasteland_map", climate.ToxicWasteland);
        material.SetShaderParameter("snow_plain_map", climate.SnowPlain);
        material.SetShaderParameter("tundra_map", climate.Tundra);
        material.SetShaderParameter("grassland_map", climate.Grassland);
        material.SetShaderParameter("rocky_outcrop_map", climate.RockyOutcrop);
        material.SetShaderParameter("beach_map", climate.Beach);
        material.SetShaderParameter("mountain_top_snow_map", overlays.MountainTopSnow);
        return material;
    }
}
