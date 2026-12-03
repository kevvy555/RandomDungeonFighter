using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>One shared surface shader. UV/UV2 carry the baked, pre-displacement
/// rest coordinates and crack mask; these attributes remain fixed under skinning.
/// No geometric displacement or world-space sampling in the shader.</summary>
public sealed class CreatureSurfaceMaterialAdapter
{
    private readonly Shader _shader=new(){Code=Source};
    private readonly Dictionary<(SurfaceMaterialStyle,int),ShaderMaterial> _materials=new();

    public Material Get(SurfaceMaterialStyle style,int seed,Material clay)
    {
        style.Validate();if(style==SurfaceMaterialStyle.Clay)return clay;
        var key=(style,seed);
        if(_materials.TryGetValue(key,out var existing))return existing;
        var material=new ShaderMaterial{Shader=_shader};
        material.SetShaderParameter("surface_kind",(int)style.Kind);
        material.SetShaderParameter("base_colour",C(style.Colour));
        material.SetShaderParameter("roughness_value",style.Roughness);
        material.SetShaderParameter("metallic_value",style.Metallic);
        material.SetShaderParameter("frequency",style.DetailFrequency);
        material.SetShaderParameter("emission_colour",C(style.EmissionColour));
        material.SetShaderParameter("emission_strength",style.EmissionStrength);
        material.SetShaderParameter("crack_width",style.CrackWidth);
        material.SetShaderParameter("seed_offset",(float)(unchecked((uint)seed)%65521)/65521f*97f);
        // Bounded owner-local native material cache; instances retain their
        // resource references after eviction. No manual resource disposal.
        if(_materials.Count>=64)_materials.Remove(_materials.Keys.First());
        _materials.Add(key,material);return material;
    }

    private static Color C(N c)=>new(c.X,c.Y,c.Z);

    private const string Source="""
        shader_type spatial;
        render_mode cull_back;
        uniform int surface_kind = 1;
        uniform vec4 base_colour : source_color = vec4(0.65,0.69,0.73,1.0);
        uniform vec4 emission_colour : source_color = vec4(1.0,0.2,0.01,1.0);
        uniform float roughness_value = 0.8;
        uniform float metallic_value = 0.0;
        uniform float frequency = 12.0;
        uniform float seed_offset = 0.0;
        uniform float emission_strength = 0.0;
        uniform float crack_width = 0.18;
        varying vec3 rest_position;
        varying float crack_mask;
        float hash3(vec3 p) {
            return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453);
        }
        float value_noise(vec3 p) {
            vec3 i=floor(p);
            vec3 f=fract(p);
            f=f*f*(3.0-2.0*f);
            return mix(mix(mix(hash3(i),hash3(i+vec3(1,0,0)),f.x),
                           mix(hash3(i+vec3(0,1,0)),hash3(i+vec3(1,1,0)),f.x),f.y),
                       mix(mix(hash3(i+vec3(0,0,1)),hash3(i+vec3(1,0,1)),f.x),
                           mix(hash3(i+vec3(0,1,1)),hash3(i+vec3(1,1,1)),f.x),f.y),f.z);
        }
        void vertex() {
            rest_position=vec3(UV,UV2.x);
            crack_mask=UV2.y;
        }
        void fragment() {
            vec3 p=rest_position*frequency+vec3(seed_offset);
            float coarse=value_noise(p);
            float fine=value_noise(p*6.0);
            float grain=mix(coarse,fine,0.45);
            vec3 col=base_colour.rgb;
            float detail=grain;
            float emit=0.0;
            if (surface_kind==1) {
                col*=0.76+0.38*grain;
            } else if (surface_kind==2 || surface_kind==7) {
                vec3 cell=abs(fract(p+vec3(0.5*mod(floor(p.y),2.0),0.0,0.0))-0.5);
                float edges=smoothstep(0.31,0.48,max(cell.x,max(cell.y,cell.z)));
                detail=1.0-edges;
                col*=mix(0.44,1.15,detail)*(0.8+0.25*grain);
            } else if (surface_kind==3) {
                col*=0.54+0.75*grain;
            } else if (surface_kind==4) {
                float crack=smoothstep(max(0.02,1.0-crack_width*3.0),1.0,crack_mask);
                col=mix(col*(0.52+0.9*grain),emission_colour.rgb,crack);
                emit=crack*emission_strength;
                detail=(1.0-crack)*grain;
            } else if (surface_kind==5) {
                col*=0.55+0.85*coarse;
                emit=emission_strength*(0.2+0.8*fine);
            } else if (surface_kind==6) {
                col*=0.72+0.42*grain;
            }
            ALBEDO=col;
            ROUGHNESS=clamp(roughness_value+(detail-0.5)*0.13,0.05,1.0);
            METALLIC=metallic_value;
            EMISSION=emission_colour.rgb*emit;
        }
        """;
}
