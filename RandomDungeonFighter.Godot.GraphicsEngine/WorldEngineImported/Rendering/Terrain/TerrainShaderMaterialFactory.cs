using Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

internal static class TerrainShaderMaterialFactory
{
    public const string FogUniforms = """
        // Legacy FogColorSource is a raw float4, not an sRGB colour.
        uniform vec4 fog_color;
        uniform float fog_start;
        uniform float fog_end;
        uniform bool fog_enabled = true;
        varying vec3 world_position;
        // Read stage-specific built-ins at the fragment entry point and pass them explicitly.
        vec3 apply_horizontal_fog(vec3 color, vec3 surface_world_position, vec3 camera_world_position) {
            if (!fog_enabled) return color;
            float distance_xz = length(surface_world_position.xz - camera_world_position.xz);
            float factor = clamp((distance_xz - fog_start) / max(fog_end - fog_start, 1.0), 0.0, 1.0);
            return mix(color, fog_color.rgb, factor);
        }
        """;

    public static ShaderMaterial Create(string code, Color fogColor, float fogStart, float fogEnd)
    {
        var shader = new Shader { Code = code };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("fog_color", fogColor);
        material.SetShaderParameter("fog_start", fogStart);
        material.SetShaderParameter("fog_end", fogEnd);
        return material;
    }
}
