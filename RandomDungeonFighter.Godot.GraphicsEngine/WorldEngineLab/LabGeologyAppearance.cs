using Godot;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public static class LabGeologyAppearance
{
    public static readonly IReadOnlyDictionary<string,string> Palette=new Dictionary<string,string>(StringComparer.Ordinal)
    {
        ["Sandstone"]="#d2a36b",["Limestone"]="#c8c7ae",["Shale"]="#596f86",["Mudstone"]="#a16e61",
        ["Basalt"]="#4b5362",["Andesite"]="#9e8587",["Tuff"]="#c58f75",["Granite"]="#d4a1a9",
        ["Gneiss"]="#8b96ae",["Schist"]="#6a8b76",["Evaporite"]="#e1d5b5",["Breccia"]="#ac7651",
        ["Peridotite"]="#7d9852",["litter"]="#75512d",["topsoil"]="#65503b",["subsoil"]="#b0814f",
        ["loose_sand"]="#edcf8a",["compacted_sand"]="#ba8c50",["snow_ice"]="#dfedf6",["firn"]="#a8c4db",
        ["regolith"]="#a88b6d",["fractured_rock"]="#8d8792",["soil"]="#80583a",["weathered_rock"]="#a09880"
    };
    public static Color Colour(string name)=>new(Palette.GetValueOrDefault(name,"#b3a595"));
    private static int Pattern(string name)=>name switch
    {
        "soil" or "topsoil" or "subsoil" or "litter" or "loose_sand" or "compacted_sand"=>0,
        "Sandstone" or "Limestone" or "Shale" or "Mudstone"=>1,
        "Granite" or "Peridotite"=>2,
        "Basalt" or "Andesite" or "Tuff"=>3,
        "regolith" or "weathered_rock" or "fractured_rock"=>4,
        "snow_ice" or "firn" or "Evaporite"=>5,
        "Gneiss" or "Schist"=>6,
        _=>7
    };

    // Tileable multi-frequency texture: deterministic, no resource imports or
    // runtime-dependent hash. Fallback is not a replacement for source assets.
    public static Texture2D GroundTexture(Color colour)
    {
        const int size=128;
        using var image=Image.CreateEmpty(size,size,false,Image.Format.Rgba8);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            double a=x*Math.Tau/size,b=y*Math.Tau/size;
            uint h=unchecked((uint)x*0x9e3779b9u^(uint)y*0x85ebca6bu);
            h=unchecked((h^(h>>16))*0x7feb352du);h^=h>>15;
            var grain=(h&255)/255d-.5;
            float tone=(float)(.82+.12*Math.Sin(a*7+Math.Sin(b*5))+.10*Math.Cos(b*11+a*3)+.24*grain);
            image.SetPixel(x,y,new Color(Math.Clamp(colour.R*tone,0,1),Math.Clamp(colour.G*tone,0,1),Math.Clamp(colour.B*tone,0,1),1));
        }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    public static ShaderMaterial CreateMaterial()
    {
        var shader=new Shader {Code="""
            shader_type spatial;
            render_mode cull_disabled;
            uniform bool geological_colours=false;
            varying vec3 local_point;
            void vertex() { local_point=VERTEX; }
            float grain(vec3 p) {
                vec3 q=fract(p*0.1031);
                q+=dot(q,q.yzx+33.33);
                return fract((q.x+q.y)*q.z);
            }
            void fragment() {
                vec3 p=local_point;
                float speckle=grain(floor(p*35.0));
                float rough=grain(floor(p*5.0));
                float bands=sin(p.y*25.0+sin(p.x*5.0)+cos(p.z*4.0));
                // Alpha carries a pattern family, not transparency.
                int style=int(round(COLOR.a*7.0));
                float tone=0.74+0.24*speckle+0.22*rough+0.10*bands;
                if(style==0) tone=0.58+0.55*speckle+0.20*rough;
                else if(style==1) tone=0.80+0.22*bands+0.12*speckle;
                else if(style==2) tone=0.55+0.55*rough+0.25*step(0.7,speckle);
                else if(style==3) tone=0.72+0.38*rough-0.14*step(0.87,speckle);
                else if(style==4) tone=0.57+0.48*rough+0.22*speckle;
                else if(style==5) tone=0.85+0.23*speckle-0.17*step(0.9,rough);
                else if(style==6) tone=0.76+0.27*sin(p.y*12.0+p.x*6.0+sin(p.z*3.0))+0.14*rough;
                else tone=0.56+0.62*rough+0.14*speckle;
                vec3 base=COLOR.rgb;
                ALBEDO=geological_colours?base:base*tone;
                ROUGHNESS=0.94;
                EMISSION=base*(geological_colours?0.32:0.09);
            }
            """};
        return new ShaderMaterial {Shader=shader};
    }

    public static MeshInstance3D MeshFor(WorldEngine.Terrain.DensityMesh density,string[] names,Material material)
    {
        var vertices=new List<Vector3>();var normals=new List<Vector3>();var colours=new List<Color>();
        for(int t=0;t<names.Length;t++)
        {
            if(names[t]=="surface")continue;
            var c=Colour(names[t]);
            var colour=new Color(c.R,c.G,c.B,Pattern(names[t])/7f);
            foreach(int corner in new[]{0,2,1})
            {
                int index=density.Indices[t*3+corner];
                vertices.Add(WorldLabMesh.Render(density.Vertices[index]));
                normals.Add(WorldLabMesh.Render(density.Normals[index]));
                colours.Add(colour);
            }
        }
        var mesh=new ArrayMesh();
        if(vertices.Count>0)
        {
            var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color]=colours.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        }
        return new MeshInstance3D {Mesh=mesh,MaterialOverride=material};
    }
}
