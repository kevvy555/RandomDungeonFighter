using Godot;
using MineIT.Godot.GraphicsEngine.Rendering.PlanetGlobe;
using MineIT.Godot.GraphicsEngine.Rendering.Primitives;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.Godot.GraphicsEngine.Rendering.Water;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Terrain.Hydrology;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Source shader and profile mapping, with explicit diagnostic colours if large source textures are unavailable.</summary>
public sealed class WorldLabMaterials
{
    private readonly Dictionary<string,Texture2D> _textures = new(StringComparer.Ordinal);
    private readonly Dictionary<SurfaceWaterMaterialKey,Material> _water = new();
    private readonly List<string> _missing=new();
    public int MissingTextures=>_missing.Count;
    public IReadOnlyList<string> MissingTextureNames=>_missing;
    public ShaderMaterial Geology {get;}=LabGeologyAppearance.CreateMaterial();
    public bool GeologicalColours {get;private set;}
    public void SetGeologicalColours(bool enabled){GeologicalColours=enabled;Geology.SetShaderParameter("geological_colours",enabled);}
    public Material Surface { get; }
    public Material Rock { get; } = new StandardMaterial3D { AlbedoColor=new Color("#746c60"), Roughness=.95f,
        CullMode=BaseMaterial3D.CullModeEnum.Disabled };

    public WorldLabMaterials(PlanetType type)
    {
        var p=PlanetClimateAppearanceProfile.ForPlanetType(type);
        var climate=new SurfaceClimateBiomeGroundTextures(
            Load(p.BarrenRockTextureUrl,"#77716a"),Load(p.ForestTextureUrl,"#38582e"),
            Load(p.WetlandTextureUrl,"#516a48"),Load(p.DesertTextureUrl,"#bd9b62"),
            Load(p.IceFieldTextureUrl,"#a9cadc"),Load(p.CryogenicFieldTextureUrl,"#b8cad2"),
            Load(p.VolcanicRockTextureUrl,"#4f4e52"),Load(p.LavaPlainTextureUrl,"#73372e"),
            Load(p.AshPlainTextureUrl,"#777674"),Load(p.ToxicWastelandTextureUrl,"#83834a"),
            Load(p.SnowPlainTextureUrl,"#e5e9ec"),Load(p.TundraTextureUrl,"#a7ad95"),
            Load(p.GrasslandTextureUrl,"#66834a"),Load(p.RockyOutcropTextureUrl,"#7c746b"),
            Load(p.BeachTextureUrl,"#c4ad7b"));
        var overlays=new SurfaceGroundOverlayTextures(Load("Textures/Ground/BeachSand","#c4ad7b"),
            Load("Textures/Ground/Snow","#e5e9ec"));
        Surface=TerrainBiomeSplatMaterial.Create(climate,overlays,new Color("#a7c4da"),1800,4500);
    }

    private Color _fogColour=new("#a7c4da");
    private float _fogEnd=4500;
    private bool _fogEnabled=true;
    public void UpdateFog(Color colour,float end,bool enabled)
    {
        _fogColour=colour;_fogEnd=end;_fogEnabled=enabled;
        ApplyFog(Surface);foreach(var material in _water.Values)ApplyFog(material);
    }
    private void ApplyFog(Material material)
    {
        if(material is not ShaderMaterial shader)return;
        shader.SetShaderParameter("fog_color",_fogColour);shader.SetShaderParameter("fog_start",_fogEnd*.82f);
        shader.SetShaderParameter("fog_end",_fogEnd);shader.SetShaderParameter("fog_enabled",_fogEnabled);
    }
    public Material Water(SurfaceWaterMaterialKey key)
    {
        if(_water.TryGetValue(key,out var material))return material;
        var (name,colour)=key.LiquidKind switch
        {
            SurfaceLiquidKind.Methane=>("MethaneLake","#69a4b9"),
            SurfaceLiquidKind.Lava=>("LavaLake","#dc552d"),
            SurfaceLiquidKind.Acid or SurfaceLiquidKind.ToxicChemical=>("ToxicLake","#a5ac4a"),
            _=>("WaterLake","#3675a0")
        };
        material=SurfaceWaterMaterialFactory.Create(new Color("#a7c4da"),1800,4500,
            Load("Textures/Ground/"+name,colour),.82f);
        ApplyFog(material);_water.Add(key,material);
        return material;
    }

    private Texture2D Load(string sourceUrl,string fallback)
    {
        if(_textures.TryGetValue(sourceUrl,out var texture))return texture;
        var name=sourceUrl[(sourceUrl.LastIndexOf('/')+1)..]+".png";
        var resource="res://WorldEngineAssets/Ground/"+name;
        if(ResourceLoader.Exists(resource))texture=ResourceLoader.Load<Texture2D>(resource);
        else
        {
            var path=Path.Combine(AppContext.BaseDirectory,"WorldEngineAssets","Ground",name);
            if(File.Exists(path))
            {
                using var image=Image.LoadFromFile(path);
                if(image is not null&&!image.IsEmpty())texture=ImageTexture.CreateFromImage(image);
            }
        }
        if(texture is null)
        {
            _missing.Add(name);
            texture=LabGeologyAppearance.GroundTexture(new Color(fallback));
        }
        _textures.Add(sourceUrl,texture);
        return texture;
    }
}
