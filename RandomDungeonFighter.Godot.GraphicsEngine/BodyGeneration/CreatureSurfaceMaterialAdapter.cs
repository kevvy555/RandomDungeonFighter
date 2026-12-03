using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>One shared surface shader with a dedicated cylindrical scale projection. For other sections UV/UV2 carry the baked, pre-displacement
/// rest coordinates and crack mask; these attributes remain fixed under skinning.
/// No geometric displacement or world-space sampling in the shader.</summary>
public sealed class CreatureSurfaceMaterialAdapter
{
    private readonly Shader _shader=new(){Code=Source};
    private readonly Dictionary<(SurfaceMaterialStyle,int,int,float,float),ShaderMaterial> _materials=new();

    public Material Get(SurfaceMaterialStyle style,int seed,Material clay,int projection=0,float length=1,float width=1)
    {
        style.Validate();if(style==SurfaceMaterialStyle.Clay&&projection==0)return clay;
        var key=(style,seed,projection,length,width);
        if(_materials.TryGetValue(key,out var existing))return existing;
        var material=new ShaderMaterial{Shader=_shader};
        material.SetShaderParameter("surface_kind",(int)style.Kind);
        material.SetShaderParameter("skin_mode",projection);
        material.SetShaderParameter("snake_length",length);material.SetShaderParameter("snake_width",width);
        material.SetShaderParameter("relief_strength",style.ReliefStrength);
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

    private readonly Dictionary<string,Material> _snakeMaterials=new(StringComparer.Ordinal);

    public Material SnakeBody(SerpentineParameters p)
    {
        var s=p.Skin;var phase=(unchecked((uint)p.Identity.Seed(CreatureSeedStream.Material))%10000)/10000f;
        var around=Math.Clamp((int)MathF.Round(MathF.PI*p.Width/s.ScaleSize),4,512);
        var along=Math.Clamp((int)MathF.Round(p.Length/s.ScaleSize),4,4096);
        var key=System.Text.Json.JsonSerializer.Serialize(new{s,phase,around,along},new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
        if(_snakeMaterials.TryGetValue(key,out var existing))return existing;
        if(_snakeMaterials.Count>=64)_snakeMaterials.Clear();
        var m=new ShaderMaterial{Shader=_shader};
        m.SetShaderParameter("skin_mode",1);
        m.SetShaderParameter("primary_colour",C(s.Primary));m.SetShaderParameter("secondary_colour",C(s.Secondary));
        m.SetShaderParameter("belly_colour",C(s.Belly));m.SetShaderParameter("scale_shape",(int)s.ScaleShape);
        m.SetShaderParameter("pattern_kind",(int)s.Pattern);m.SetShaderParameter("depth",s.ScaleDepth);
        m.SetShaderParameter("overlap",s.ScaleOverlap);m.SetShaderParameter("belly_plates",s.BellyPlates);
        m.SetShaderParameter("around",around);m.SetShaderParameter("along",along);m.SetShaderParameter("phase",phase);
        m.SetShaderParameter("roughness_value",s.Roughness);m.SetShaderParameter("emission_value",s.Emission);
        _snakeMaterials[key]=m;return m;
    }

    public static Color C(N c)=>new(c.X,c.Y,c.Z);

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
        uniform int skin_mode=0;
        uniform float snake_length=1.0;
        uniform float snake_width=1.0;
        uniform float relief_strength=0.35;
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
        uniform float emission_value = 0.0;
        float hash2(vec2 p) { return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }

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
            if (skin_mode==1) {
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
            NORMAL_MAP_DEPTH=1.0;
            } else {
            vec3 position=rest_position;
            if (skin_mode==2) {
                float angle=UV.x*6.283185;
                position=vec3(sin(angle)*snake_width*0.5,cos(angle)*snake_width*0.5,UV.y*snake_length);
            }
            vec3 p=position*frequency+vec3(seed_offset);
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
                float mask=crack_mask;
                if (skin_mode>=2) {
                    vec3 c=abs(fract(p+vec3(coarse*0.25))-0.5);
                    mask=smoothstep(0.40,0.5,max(c.x,max(c.y,c.z)));
                }
                float crack=smoothstep(max(0.02,1.0-crack_width*3.0),1.0,mask);
                col=mix(col*(0.52+0.9*grain),emission_colour.rgb,crack);
                emit=crack*emission_strength;
                detail=(1.0-crack)*grain;
            } else if (surface_kind==5) {
                col*=0.55+0.85*coarse;
                emit=emission_strength*(0.2+0.8*fine);
            } else if (surface_kind==6) {
                col*=0.72+0.42*grain;
            }
            // Perturb the view-space normal from the screen derivatives of the
            // rest-space height field. No extra vertices or tangent UVs needed.
            if (surface_kind!=0 && relief_strength>0.0) {
                float height=detail;
                if (surface_kind==1) { height=grain*0.35; }
                vec3 n=normalize(NORMAL);
                vec3 dx=dFdx(VERTEX), dy=dFdy(VERTEX);
                vec3 r1=cross(dy,n), r2=cross(n,dx);
                float det=dot(dx,r1);
                vec3 grad=(r1*dFdx(height)+r2*dFdy(height))*sign(det)/max(abs(det),0.000001);
                NORMAL=normalize(n-grad/max(1.0,length(grad))*relief_strength*0.65);
            }
            NORMAL_MAP_DEPTH=0.0;
            ALBEDO=col;
            ROUGHNESS=surface_kind==0?roughness_value:clamp(roughness_value+(detail-0.5)*0.13,0.05,1.0);
            METALLIC=metallic_value;
            EMISSION=emission_colour.rgb*emit;
            }
        }
        """;
}
