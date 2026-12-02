using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>One shared mipmapped texture array for the terrain window; layer zero preserves material colours.</summary>
public sealed class LegacyWorldTextures
{
    private readonly Dictionary<string,int> _materials=new(StringComparer.OrdinalIgnoreCase);
    private readonly List<int[]> _corridors=new();
    private int[] _rooms=[];
    private int _rock;
    public Texture2DArray? Array {get;private set;}

    public static uint StableHash(VoxelAddress cell)
    {
        unchecked
        {
            static uint Mix(uint hash,long value)
                =>((hash^(uint)value)*16777619^(uint)(value>>32))*16777619;
            var hash=Mix(Mix(Mix(2166136261,cell.Segment.SegX),cell.Segment.SegY),cell.Segment.SegZ);
            return Mix(Mix(Mix(hash,cell.X),cell.Y),cell.Z);
        }
    }

    public LegacyWorldTextures(string root)
    {
        const int resolution=256;
        var images=new global::Godot.Collections.Array<Image>();
        var white=Image.CreateEmpty(resolution,resolution,false,Image.Format.Rgba8);
        white.Fill(Colors.White);white.GenerateMipmaps();images.Add(white);
        int Load(string file)
        {
            if(!File.Exists(file))return 0;
            var image=Image.LoadFromFile(file);
            if(image is null||image.IsEmpty())return 0;
            image.Resize(resolution,resolution,Image.Interpolation.Lanczos);
            image.Convert(Image.Format.Rgba8);
            image.GenerateMipmaps();
            var index=images.Count;images.Add(image);return index;
        }
        int[] LoadFolder(string folder)=>Directory.Exists(folder)
            ?Directory.EnumerateFiles(folder,"*.png").OrderBy(x=>x,StringComparer.Ordinal)
                .Take(64).Select(Load).Where(x=>x!=0).ToArray():[];
        _rock=Load(Path.Combine(root,"Tiles","Rock.png"));
        var world=Path.Combine(root,"Dungeon","WorldMaterials");
        foreach(var (id,file) in new (string,string)[]
        {
            ("mat_granite","tile_granite"),("mat_sandstone","tile_sandstone"),
            ("mat_limestone","tile_limestone"),("mat_basalt","tile_basalt"),
            ("mat_obsidian_ore","tile_ore_obsidian"),("mat_obsidian","tile_obsidian"),
            ("mat_coal","tile_ore_coal"),("mat_copper_ore","tile_ore_copper"),
            ("mat_gold_ore","tile_ore_gold"),("mat_iron_ore","tile_ore_iron"),
            ("mat_dirt","tile_dirt"),("mat_clay","tile_clay"),("mat_gravel","tile_gravel"),("mat_sand","tile_sand")
        })
        {
            var layer=Load(Path.Combine(world,file+".png"));
            if(layer>0)_materials[id]=layer;
        }
        _rooms=LoadFolder(Path.Combine(root,"Dungeon","RoomTiles"));
        var corridorRoot=Path.Combine(root,"Dungeon","CorridoorTiles");
        if(Directory.Exists(corridorRoot))
            foreach(var folder in Directory.EnumerateDirectories(corridorRoot).OrderBy(x=>x,StringComparer.Ordinal).Take(8))
            {
                var set=LoadFolder(folder);if(set.Length>0)_corridors.Add(set);
            }
        if(images.Count>1)
        {
            var array=new Texture2DArray();
            if(array.CreateFromImages(images)==Error.Ok)Array=array;
            else GD.PushWarning("Terrain texture array creation failed; using material colors.");
        }
        else GD.PushWarning("Original terrain textures unavailable; using material colors.");
        foreach(var image in images)image.Dispose();
    }

    /// <summary>One deterministic style per structure, including valid ID zero.
    /// Unknown IDs share a seeded fallback instead of varying every voxel.</summary>
    public static int StructureVariant(int seed,int structure,int count)
    {
        if(count<=0)throw new ArgumentOutOfRangeException(nameof(count));
        unchecked
        {
            uint hash=(uint)seed*2654435761u^(uint)Math.Max(-1,structure)*2246822519u;
            hash^=hash>>16;hash*=0x7feb352du;hash^=hash>>15;
            hash*=0x846ca68bu;hash^=hash>>16;
            return (int)(hash%(uint)count);
        }
    }

    public int Resolve(VoxelAddress cell,DefinitionId? material,VoxelTileType neighbor,bool floor,int structure,int seed=0)
    {
        if(Array is null)return 0;
        var hash=StableHash(cell);
        if(floor&&neighbor==VoxelTileType.Room&&_rooms.Length>0)return _rooms[StructureVariant(seed,structure,_rooms.Length)];
        if(floor&&_corridors.Count>0&&neighbor is VoxelTileType.Corridor or VoxelTileType.JunctionCross or
            VoxelTileType.JunctionT or VoxelTileType.JunctionRight or VoxelTileType.JunctionLeft or
            VoxelTileType.JunctionDeadEnd or VoxelTileType.JunctionEntrance or VoxelTileType.JunctionStairs or VoxelTileType.JunctionRoomStairs)
        {
            var set=_corridors[StructureVariant(seed,structure,_corridors.Count)];
            return set[(int)(hash%(uint)set.Length)];
        }
        if(material is { } id&&_materials.TryGetValue(id.Value,out var layer))return layer;
        return material is null?_rock:0;
    }
}
