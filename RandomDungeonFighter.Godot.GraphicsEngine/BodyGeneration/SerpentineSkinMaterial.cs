using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>One tiled UV material for dorsal scales, belly plates and
/// pigmentation. No mesh/node per scale; rest UVs remain fixed under skinning.</summary>
public sealed class SerpentineSkinMaterial
{
    private readonly Shader _shader=new(){Code=Source};
    private readonly Dictionary<string,Material> _materials=new(StringComparer.Ordinal);

    public Material Body(SerpentineParameters p)
    {
        var s=p.Skin;var phase=(unchecked((uint)p.Identity.Seed(CreatureSeedStream.Material))%10000)/10000f;
        var around=Math.Clamp((int)MathF.Round(MathF.PI*p.Width/s.ScaleSize),4,512);
        var along=Math.Clamp((int)MathF.Round(p.Length/s.ScaleSize),4,4096);
        var key=System.Text.Json.JsonSerializer.Serialize(new{s,phase,around,along},new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
        if(_materials.TryGetValue(key,out var existing))return existing;
        if(_materials.Count>=64)_materials.Clear();
        var m=new ShaderMaterial{Shader=_shader};
        m.SetShaderParameter("primary_colour",C(s.Primary));m.SetShaderParameter("secondary_colour",C(s.Secondary));
        m.SetShaderParameter("belly_colour",C(s.Belly));m.SetShaderParameter("scale_shape",(int)s.ScaleShape);
        m.SetShaderParameter("pattern_kind",(int)s.Pattern);m.SetShaderParameter("depth",s.ScaleDepth);
        m.SetShaderParameter("overlap",s.ScaleOverlap);m.SetShaderParameter("belly_plates",s.BellyPlates);
        m.SetShaderParameter("around",around);m.SetShaderParameter("along",along);m.SetShaderParameter("phase",phase);
        m.SetShaderParameter("roughness_value",s.Roughness);m.SetShaderParameter("emission_value",s.Emission);
        _materials[key]=m;return m;
    }

    public static Color C(N c)=>new(c.X,c.Y,c.Z);

    private const string Source="""
shader_type spatial;
render_mode cull_back;
uniform vec4 primary_colour : source_color = vec4(0.28,0.35,0.13,1.0);
uniform vec4 secondary_colour : source_color = vec4(0.10,0.14,0.055,1.0);
uniform vec4 belly_colour : source_color = vec4(0.66,0.57,0.32,1.0);
uniform int scale_shape = 2;
uniform int pattern_kind = 2;
uniform float depth = 0.4;
uniform float overlap = 0.25;
uniform bool belly_plates = true;
uniform int around = 16;
uniform int along = 64;
uniform float phase = 0.0;
uniform float roughness_value = 0.53;
uniform float emission_value = 0.0;
float hash2(vec2 p) { return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
void fragment() {
    float row = UV.y*float(along);
    vec2 cell = vec2(UV.x*float(around)+0.5*mod(floor(row),2.0), row);
    vec2 f = fract(cell)-0.5;
    f.y *= 1.0-overlap*0.4;
    float dist = length(f*vec2(1.0,0.85));
    if (scale_shape==2) { dist=abs(f.x)+abs(f.y)*0.7; }
    if (scale_shape==3) { dist=max(abs(f.x),abs(f.x)*0.55+abs(f.y)*0.9); }
    float edge = scale_shape==0 ? 0.0 : smoothstep(0.32,0.48,dist);
    float ventral = 1.0-smoothstep(0.12,0.18,abs(UV.x-0.5));
    float band = smoothstep(0.2,0.45,sin((UV.y*12.0+phase)*6.283185));
    float marking = 0.0;
    if (pattern_kind==1) { marking=smoothstep(0.3,0.7,cos(UV.x*25.13274+phase*6.283185)); }
    if (pattern_kind==2) { marking=band; }
    if (pattern_kind==3) { marking=step(0.57,hash2(vec2(mod(floor(UV.x*12.0),12.0),floor(UV.y*24.0)+phase))); }
    if (pattern_kind==4) { marking=smoothstep(0.1,0.7,sin(UV.y*70.0+cos(UV.x*18.84956)*2.0+phase*6.283185)); }
    vec3 colour=mix(primary_colour.rgb,secondary_colour.rgb,marking*0.8);
    colour*=1.0-edge*depth*0.45;
    float plate=belly_plates ? smoothstep(0.40,0.49,abs(fract(row*0.65)-0.5)) : 0.0;
    colour=mix(colour,belly_colour.rgb*(1.0-plate*depth*0.45),ventral);
    float relief=scale_shape==0 ? 0.0 : depth*(1.0-ventral);
    vec2 gradient=vec2(f.x,f.y)*relief;
    if (belly_plates) { gradient.y+=ventral*depth*(fract(row*0.65)-0.5); }
    NORMAL_MAP=normalize(vec3(-gradient,1.0))*0.5+0.5;
    ALBEDO=colour;
    ROUGHNESS=clamp(roughness_value+edge*0.16*depth,0.0,1.0);
    EMISSION=colour*emission_value*(1.0-edge)*0.4;
}
""";
}
