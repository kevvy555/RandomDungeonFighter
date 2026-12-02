using Godot;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Cached original limb artwork projected onto an unchanged unit mesh.
/// Missing artwork falls back to the existing coloured primitives.</summary>
public sealed class LegacyCreatureTextures(string root)
{
    private const int Tile=DirectionalCreatureMesh.Tile;
    private readonly Dictionary<(string,BodyPartType,bool),Texture2D?> _cache=new();
    private ArrayMesh? _box;
    private ArrayMesh? _head;
    public ArrayMesh Box=>_box??=DirectionalCreatureMesh.Build(false);
    public ArrayMesh Head=>_head??=DirectionalCreatureMesh.Build(true);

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
        if(rounded&&type!=BodyPartType.Head)
        {
            using var image=LoadOpaque(fallback,256);
            if(image is null)return _cache[key]=null;
            image.GenerateMipmaps();
            return _cache[key]=ImageTexture.CreateFromImage(image);
        }
        using var atlas=Image.CreateEmpty(Tile*3,Tile*2,false,Image.Format.Rgba8);
        // Never copy a face sprite to the rear, sides or scalp. Missing
        // directional head art gets a neutral colour sampled from available art.
        atlas.Fill(type==BodyPartType.Head?HeadFallbackColor(fallback):new Color(.55f,.46f,.39f));
        bool loaded=false;
        for(var i=0;i<6;i++)
        {
            string? source=File.Exists(files[i])?files[i]:fallback;
            if(type==BodyPartType.Head)
            {
                source=i<4&&File.Exists(files[i])?files[i]:
                    i==0&&File.Exists(files[4])?files[4]:null;
            }
            if(source is null)continue;
            using var face=LoadOpaque(source,Tile);
            if(face is null)continue;
            atlas.BlitRect(face,new Rect2I(0,0,Tile,Tile),new Vector2I((i%3)*Tile,(i/3)*Tile));
            loaded=true;
        }
        if(!loaded&&type!=BodyPartType.Head)return _cache[key]=null;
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

    private static Color HeadFallbackColor(string file)
    {
        using var image=LoadOpaque(file,32);
        if(image is null)return new Color(.55f,.46f,.39f);
        float r=0,g=0,b=0;
        for(var y=0;y<32;y++)
        for(var x=0;x<32;x++)
        {
            var c=image.GetPixel(x,y);r+=c.R;g+=c.G;b+=c.B;
        }
        return new Color(r/1024,g/1024,b/1024);
    }
}
