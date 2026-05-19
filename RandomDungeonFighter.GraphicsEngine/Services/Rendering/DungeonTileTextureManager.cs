using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Manages dungeon tile textures for game-graphics mode (toggled with F11).
/// Handles corridor tile sets, room tiles, and world material textures.
/// Assignments are deterministic (hash-based) so they persist across sessions.
/// </summary>
internal sealed class DungeonTileTextureManager
{
    private readonly IDefinitionStore? _definitionStore;
    private bool _loaded;

    // Corridor tile sets: each set is a list of textures (e.g., CorridoorTileSet1 has 20 tiles)
    private readonly List<List<Texture2D>> _corridorSets = new();

    // Room tiles: repeating textures (one per room)
    private readonly List<Texture2D> _roomTiles = new();

    // World material textures: keyed by material display name (lowercase, normalised)
    private readonly Dictionary<string, Texture2D> _materialTextures = new();

    // Per-dungeon-level corridor set assignment: level hash → set index
    private readonly Dictionary<int, int> _levelCorridorSetIndex = new();

    // Per-room tile assignment: structureId → room tile index
    private readonly Dictionary<int, int> _roomTileAssignment = new();

    // Default fallback texture for rock tiles when no material texture matches
    private Texture2D? _defaultRockTexture;

    // Stair texture from the Dungeon folder
    private Texture2D? _dungeonStairsTex;

    public DungeonTileTextureManager(IDefinitionStore? definitionStore)
    {
        _definitionStore = definitionStore;
    }

    /// <summary>
    /// Whether the manager has loaded textures and is ready to provide them.
    /// </summary>
    public bool IsLoaded => _loaded && (_corridorSets.Count > 0 || _roomTiles.Count > 0 || _materialTextures.Count > 0);

    /// <summary>
    /// Loads all dungeon textures. Call once during content loading.
    /// </summary>
    public void Load(Func<string, Texture2D?> tryLoadTexture)
    {
        if (_loaded) return;
        _loaded = true;

        LoadCorridorSets(tryLoadTexture);
        LoadRoomTiles(tryLoadTexture);
        LoadMaterialTextures(tryLoadTexture);

        _dungeonStairsTex = tryLoadTexture("Images/Dungeon/Stairs/Stairs");
        _defaultRockTexture = tryLoadTexture("Images/Tiles/Rock");

        DebugLog.Log($"[DUNGEON TEX] Loaded {_corridorSets.Count} corridor sets, {_roomTiles.Count} room tiles, {_materialTextures.Count} material textures");
    }

    /// <summary>
    /// Discovers and loads corridor tile sets from Content/Images/Dungeon/CorridoorTiles/.
    /// Each subfolder (CorridoorTileSet1, CorridoorTileSet2, ...) is a set.
    /// Scans the built content output directory for XNB files to discover assets.
    /// </summary>
    private void LoadCorridorSets(Func<string, Texture2D?> tryLoadTexture)
    {
        // Scan the content output directory to discover corridor set folders and files.
        // The MGCB pipeline compiles PNGs to XNBs in Content/bin/{Platform}/Images/Dungeon/...
        // At runtime, Core.Content.RootDirectory points to "Content" and XNBs live
        // alongside the executable under Content/Images/Dungeon/CorridoorTiles/.
        var setIndex = 1;
        while (true)
        {
            var setFolder = $"CorridoorTileSet{setIndex}";
            var tiles = new List<Texture2D>();

            // Try to discover files by scanning the output directory
            var contentDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                Core.Content.RootDirectory, "Images", "Dungeon", "CorridoorTiles", setFolder);

            if (Directory.Exists(contentDir))
            {
                // Load all XNB files in this set folder, sorted for deterministic ordering
                var xnbFiles = Directory.GetFiles(contentDir, "*.xnb")
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(n => n is not null)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (var fileName in xnbFiles)
                {
                    var assetPath = $"Images/Dungeon/CorridoorTiles/{setFolder}/{fileName}";
                    var tex = tryLoadTexture(assetPath);
                    if (tex is not null)
                        tiles.Add(tex);
                }
            }

            if (tiles.Count == 0)
                break;

            _corridorSets.Add(tiles);
            DebugLog.Log($"[DUNGEON TEX] Corridor set {setIndex}: {tiles.Count} tiles");
            setIndex++;
        }
    }

    /// <summary>
    /// Discovers and loads room tiles from Content/Images/Dungeon/RoomTiles/.
    /// Scans the built content output directory for all available room tile XNBs.
    /// </summary>
    private void LoadRoomTiles(Func<string, Texture2D?> tryLoadTexture)
    {
        var contentDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            Core.Content.RootDirectory, "Images", "Dungeon", "RoomTiles");

        if (!Directory.Exists(contentDir))
            return;

        var xnbFiles = Directory.GetFiles(contentDir, "*.xnb")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => n is not null)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var fileName in xnbFiles)
        {
            var tex = tryLoadTexture($"Images/Dungeon/RoomTiles/{fileName}");
            if (tex is not null)
                _roomTiles.Add(tex);
        }
    }

    /// <summary>
    /// Loads world material textures from Content/Images/Dungeon/WorldMaterials/.
    /// Maps material definition IDs to textures using naming conventions.
    /// </summary>
    private void LoadMaterialTextures(Func<string, Texture2D?> tryLoadTexture)
    {
        if (_definitionStore is null) return;

        // Build mapping from material DefinitionId → texture asset name
        // Texture files follow the pattern: tile_{normalised_name}.png
        // Material IDs follow the pattern: mat_{name} or mat_{name}_ore
        var materialMappings = new Dictionary<string, string>
        {
            // Direct mappings: mat_id → texture asset name (without extension)
            ["mat_granite"] = "tile_granite",
            ["mat_sandstone"] = "tile_sandstone",
            ["mat_limestone"] = "tile_limestone",
            ["mat_basalt"] = "tile_basalt",
            ["mat_obsidian_ore"] = "tile_ore_obsidian",
            ["mat_obsidian"] = "tile_obsidian",
            ["mat_coal"] = "tile_ore_coal",
            ["mat_copper_ore"] = "tile_ore_copper",
            ["mat_gold_ore"] = "tile_ore_gold",
            ["mat_iron_ore"] = "tile_ore_iron",
            ["mat_dirt"] = "tile_dirt",
            ["mat_clay"] = "tile_clay",
            ["mat_gravel"] = "tile_gravel",
            ["mat_sand"] = "tile_sand",
        };

        foreach (var (matId, texName) in materialMappings)
        {
            RegisterWorldMaterialTextures(
                matId,
                texName,
                assetName => tryLoadTexture($"Images/Dungeon/WorldMaterials/{assetName}"));
        }

        // Refined metals / structural parts — solid sprites only (no _mined variants).
        var refinedMappings = new Dictionary<string, string>
        {
            ["mat_iron"] = "Iron",
            ["mat_iron_ingot"] = "Iron",
            ["mat_refined_iron_ingot"] = "Iron",
            ["mat_pure_iron"] = "Iron",
            ["mat_steel"] = "Steel",
            ["mat_blacksteel"] = "Blacksteel",
            ["mat_gold_ingot"] = "Gold1",
            ["mat_mithril"] = "Mithril",
            ["mat_orichalcum"] = "Orichalcum",
            ["mat_bronze"] = "Bronze",
            ["mat_silver"] = "Silver",
            ["mat_platinum"] = "Platinum",
            ["mat_tin"] = "Tin",
            ["mat_copper"] = "Copper",
        };

        foreach (var (matId, texName) in refinedMappings)
        {
            if (_materialTextures.ContainsKey(matId)) continue;
            var solid = tryLoadTexture($"Images/Items/Parts/Structural/{texName}");
            if (solid is not null)
                _materialTextures[matId] = solid;
        }
    }

    /// <summary>
    /// Registers solid and optional <c>{assetBaseName}_mined</c> dungeon world-material textures.
    /// </summary>
    private void RegisterWorldMaterialTextures(string matId, string assetBaseName, Func<string, Texture2D?> tryLoad)
    {
        var solid = tryLoad(assetBaseName);
        if (solid is not null)
            _materialTextures[matId] = solid;

        var mined = tryLoad($"{assetBaseName}_mined");
        if (mined is not null)
            _materialTextures[MinedTextureKey(matId)] = mined;
    }

    private static string MinedTextureKey(string materialId) => $"{materialId}_mined";

    /// <summary>
    /// Gets the corridor tile set index for a given dungeon depth level.
    /// The assignment is deterministic (hash-based) and persists for the level.
    /// </summary>
    public int GetCorridorSetForLevel(int depthLevel)
    {
        if (_corridorSets.Count == 0) return -1;

        if (!_levelCorridorSetIndex.TryGetValue(depthLevel, out var setIndex))
        {
            // Deterministic hash so the same level always gets the same set
            setIndex = Math.Abs(HashPosition(depthLevel, 0x7A3B9C1D)) % _corridorSets.Count;
            _levelCorridorSetIndex[depthLevel] = setIndex;
        }

        return setIndex;
    }

    /// <summary>
    /// Gets the corridor tile texture for a specific tile at absolute (x, y) on a given depth level.
    /// Returns null if no corridor sets are loaded.
    /// </summary>
    public Texture2D? GetCorridorTile(int depthLevel, long absX, long absY)
    {
        var setIdx = GetCorridorSetForLevel(depthLevel);
        if (setIdx < 0 || setIdx >= _corridorSets.Count) return null;

        var set = _corridorSets[setIdx];
        if (set.Count == 0) return null;

        // Deterministic per-tile assignment within the set
        var tileIdx = Math.Abs(HashPosition(absX, absY)) % set.Count;
        return set[tileIdx];
    }

    /// <summary>
    /// Gets the room tile texture for a specific structure (room).
    /// The assignment is deterministic per structureId and persists.
    /// Returns null if no room tiles are loaded.
    /// </summary>
    public Texture2D? GetRoomTile(int structureId)
    {
        if (_roomTiles.Count == 0) return null;

        if (!_roomTileAssignment.TryGetValue(structureId, out var tileIdx))
        {
            tileIdx = Math.Abs(HashPosition(structureId, 0x5E4D3C2B)) % _roomTiles.Count;
            _roomTileAssignment[structureId] = tileIdx;
        }

        return _roomTiles[tileIdx];
    }

    /// <summary>
    /// Gets the world material texture for a given material DefinitionId.
    /// Returns null if no matching texture is found.
    /// </summary>
    public Texture2D? GetMaterialTexture(DefinitionId materialId) =>
        GetMaterialTexture(materialId, mined: false);

    /// <summary>
    /// Gets the solid or excavated (<c>tile_*_mined</c> world-material) texture.
    /// Mined is only defined for dungeon world materials; other ids fall back to solid.
    /// </summary>
    public Texture2D? GetMaterialTexture(DefinitionId materialId, bool mined)
    {
        if (materialId == default) return null;
        if (mined
            && _materialTextures.TryGetValue(MinedTextureKey(materialId.Value), out var minedTex))
            return minedTex;

        return _materialTextures.TryGetValue(materialId.Value, out var tex) ? tex : null;
    }

    /// <summary>
    /// Gets the dungeon-specific stair texture, or null if not loaded.
    /// </summary>
    public Texture2D? DungeonStairsTexture => _dungeonStairsTex;

    /// <summary>
    /// Gets the default rock texture fallback.
    /// </summary>
    public Texture2D? DefaultRockTexture => _defaultRockTexture;

    /// <summary>
    /// Deterministic hash for tile assignment. Same inputs always produce the same output.
    /// </summary>
    private static int HashPosition(long a, long b)
    {
        unchecked
        {
            var h = (int)(a * 374761393L + b * 668265263L + 17);
            h = (h ^ (h >> 13)) * 1103515245;
            h ^= h >> 16;
            return h & 0x7FFFFFFF;
        }
    }
}
