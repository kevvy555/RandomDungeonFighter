using Godot;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Cached original limb artwork projected onto an unchanged unit mesh.
/// Missing artwork falls back to the existing coloured primitives.</summary>
public sealed class LegacyCreatureTextures(string root)
{
    private const int Tile=132;
    private readonly Dictionary<(string,BodyPartType,bool),Texture2D?> _cache=new();
    private ArrayMesh? _box;
    public ArrayMesh Box=>_box??=BuildBox();

    public Texture2D? Get(string species,BodyPartType type,bool rounded)
    {
        var folder=species.ToLowerInvariant() switch
        {
            "human" or "elf" or "dwarf"=>"Human",
            "orc" or "orc_boss"=>"Orc",
            "orc_spider"=>"Orc_Spider",
            _=>null
        };
        if(folder is null)return null;
        var key=(folder,type,rounded);
        if(_cache.TryGetValue(key,out var cached))return cached;
        var dir=Path.Combine(root,"Creatures",folder,"Limbs");
        var suffixes=new[]{"_Front","_Back","_Left","_Right","",""};
        var files=suffixes.Select(s=>Path.Combine(dir,type+s+".png")).ToArray();
        var fallback=files.FirstOrDefault(File.Exists);
        if(fallback is null)return _cache[key]=null;
        if(rounded)
        {
            using var image=LoadOpaque(fallback,256);
            if(image is null)return _cache[key]=null;
            image.GenerateMipmaps();
            return _cache[key]=ImageTexture.CreateFromImage(image);
        }
        using var atlas=Image.CreateEmpty(Tile*3,Tile*2,false,Image.Format.Rgba8);
        atlas.Fill(new Color(.55f,.46f,.39f));
        bool loaded=false;
        for(var i=0;i<6;i++)
        {
            using var face=LoadOpaque(File.Exists(files[i])?files[i]:fallback,Tile);
            if(face is null)continue;
            atlas.BlitRect(face,new Rect2I(0,0,Tile,Tile),new Vector2I((i%3)*Tile,(i/3)*Tile));
            loaded=true;
        }
        if(!loaded)return _cache[key]=null;
        atlas.GenerateMipmaps();
        return _cache[key]=ImageTexture.CreateFromImage(atlas);
    }

    private static Image? LoadOpaque(string file,int size)
    {
        using var original=Image.LoadFromFile(file);
        if(original is null||original.IsEmpty())return null;
        original.Resize(size,size,Image.Interpolation.Lanczos);
        original.Convert(Image.Format.Rgba8);
        float r=0,g=0,b=0,count=0;
        for(var y=0;y<size;y+=8)
        for(var x=0;x<size;x+=8)
        {
            var c=original.GetPixel(x,y);
            if(c.A<.5f)continue;
            r+=c.R;g+=c.G;b+=c.B;count++;
        }
        var result=Image.CreateEmpty(size,size,false,Image.Format.Rgba8);
        result.Fill(count>0?new Color(r/count,g/count,b/count):new Color(.55f,.46f,.39f));
        result.BlendRect(original,new Rect2I(0,0,size,size),Vector2I.Zero);
        return result;
    }

    private static ArrayMesh BuildBox()
    {
        var vertices=new List<Vector3>();var normals=new List<Vector3>();
        var uv=new List<Vector2>();var indices=new List<int>();
        var faces=new (Vector3 Normal,Vector3 U,Vector3 V)[]
        {
            (Vector3.Back,Vector3.Right,Vector3.Up),
            (Vector3.Forward,Vector3.Left,Vector3.Up),
            (Vector3.Right,Vector3.Forward,Vector3.Up),
            (Vector3.Left,Vector3.Back,Vector3.Up),
            (Vector3.Up,Vector3.Right,Vector3.Forward),
            (Vector3.Down,Vector3.Right,Vector3.Back)
        };
        for(var i=0;i<faces.Length;i++)
        {
            var (n,u,v)=faces[i];var p=n*.5f;var start=vertices.Count;
            vertices.AddRange([p+(-u-v)*.5f,p+(u-v)*.5f,p+(u+v)*.5f,p+(-u+v)*.5f]);
            for(var j=0;j<4;j++)normals.Add(n);
            var x=(i%3)*Tile;var y=(i/3)*Tile;
            var l=(x+2f)/(Tile*3);var r=(x+Tile-2f)/(Tile*3);
            var t=(y+2f)/(Tile*2);var b=(y+Tile-2f)/(Tile*2);
            uv.AddRange([new(l,b),new(r,b),new(r,t),new(l,t)]);
            indices.AddRange([start,start+2,start+1,start,start+3,start+2]);
        }
        var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);return mesh;
    }
}
