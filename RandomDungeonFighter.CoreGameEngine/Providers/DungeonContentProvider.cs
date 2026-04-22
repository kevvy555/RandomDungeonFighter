using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Providers;

/// <summary>
/// Generates dungeon content for a segment (v4 req 6.5).
/// Implements <see cref="ISegmentContentProvider"/> and wraps the existing
/// <see cref="DungeonDensityGenerator"/> without modifying it.
/// </summary>
public sealed class DungeonContentProvider : ISegmentContentProvider
{
    private readonly SessionConfig _config;
    private readonly EntityId _characterId;
    private readonly DungeonLayout? _layout;

    public DungeonContentProvider(SessionConfig config, EntityId characterId, DungeonLayout? layout = null)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _characterId = characterId;
        _layout = layout;
    }

    public SegmentTileKind BaseTileKind => SegmentTileKind.Open;

    public ISegmentContent Generate(SegmentGenerationContext context)
    {
        var segment = context.Segment;

        // If a layout is set and this segment is not part of the dungeon, return solid rock
        if (_layout is not null && !_layout.Contains(segment.Address))
        {
            var rockSize = _config.SegmentSizeTiles;
            var rockMap = new DensityMap(rockSize, rockSize);
            for (var i = 0; i < rockMap.Density.Length; i++)
                rockMap.Density[i] = 1f;
            var rockTileMap = new TileMap(rockSize, rockSize);
            for (var ry = 0; ry < rockSize; ry++)
            for (var rx = 0; rx < rockSize; rx++)
                rockTileMap.Tiles[ry][rx] = TileType.Wall;
            var rockPlayer = new PlaceholderEntity(_characterId, 0f, 0f);
            var rockWorld = new SegmentWorld(rockMap, rockPlayer);
            return SegmentContent.CreateSimple(rockMap, rockTileMap, rockWorld, segment.DerivedSeed);
        }

        var seed = segment.DerivedSeed;
        var config = _config;

        var rng = new Random(seed);
        var totalLevels = rng.Next(config.MinLevelCount, config.MaxLevelCount + 1);
        var totalLayers = totalLevels;

        DebugLog.Log("=== DUNGEON SEGMENT GENERATED ===");
        DebugLog.Log($"Segment: {segment.Address}, Total levels: {totalLevels}, Total layers: {totalLayers}");
        DebugLog.Log($"Seed: {seed}");
        DebugLog.Log("=================================");

        // Pre-allocate arrays for all layers, generate only Layer 0 upfront
        var levelMaps = new DensityMap[totalLayers];
        var levelTileMaps = new TileMap[totalLayers];
        var generatedLayers = new bool[totalLayers];
        var layerTileVariants = new int[totalLayers];
        var layerHasMap = new bool[totalLayers];
        for (var i = 0; i < totalLayers; i++)
            layerTileVariants[i] = -1;

        var layerIndex = 0;
        for (var level = 0; level < totalLevels; level++)
        {
            layerHasMap[layerIndex] = true;
            layerIndex++;
        }

        var gen = new DungeonDensityGenerator();

        // Generate Layer 0
        {
            var layerSeed = seed;
            var map = gen.Generate(
                config.SegmentSizeTiles,
                config.SegmentSizeTiles,
                layerSeed,
                config.RoomCount,
                config.MinRoomSize / 2,
                config.MaxRoomSize / 2,
                config.EnableCircles,
                config.EnableSquares,
                config.EnableRectangles,
                config.EnablePolygons,
                config.MinPassageWidth,
                config.MaxPassageWidth);

            levelMaps[0] = map;
            levelTileMaps[0] = new TileMap(config.SegmentSizeTiles, config.SegmentSizeTiles);
            generatedLayers[0] = true;

            var variantRandom = new Random(seed + 7919);
            layerTileVariants[0] = variantRandom.Next(6);

            // Carve edge passages where this segment connects to dungeon neighbors
            if (_layout is not null)
                CarveEdgePassages(map, segment.Address, config.SegmentSizeTiles);
        }

        for (var i = 1; i < totalLayers; i++)
            generatedLayers[i] = false;

        var baseLayerMap = levelMaps[0];
        var baseLayerTileMap = levelTileMaps[0];

        var tileLayer = new TileLayer();

        const float defaultWallDurability = 100f;
        const float defaultFloorDurability = 50f;
        const float defaultDoorDurability = 60f;

        // Initialize ExposedLayerDepth
        var exposedLayerDepth = new int[config.SegmentSizeTiles][];
        for (var y = 0; y < config.SegmentSizeTiles; y++)
        {
            exposedLayerDepth[y] = new int[config.SegmentSizeTiles];
            for (var x = 0; x < config.SegmentSizeTiles; x++)
                exposedLayerDepth[y][x] = 0;
        }

        // Instantiate tiles for layer 0
        var layer0Variant = layerTileVariants[0];

        for (var y = 0; y < config.SegmentSizeTiles; y++)
        for (var x = 0; x < config.SegmentSizeTiles; x++)
        {
            var isWall = baseLayerMap.Sample(x, y) > 0f;
            baseLayerTileMap.Tiles[y][x] = isWall ? TileType.Wall : TileType.Floor;

            if (isWall)
            {
                var tile = new Tile
                {
                    GridX = x,
                    GridY = y,
                    LayerDepth = 0,
                    TileVariant = layer0Variant,
                    TileType = TileType.Wall,
                    IsWalkable = false,
                    IsDestructible = true,
                    Durability = defaultWallDurability,
                    MaxDurability = defaultWallDurability,
                    ObjectType = "Wall"
                };
                tileLayer.ApplyTile(tile, baseLayerTileMap, baseLayerMap);
            }
            else
            {
                var tile = new Tile
                {
                    GridX = x,
                    GridY = y,
                    LayerDepth = 0,
                    TileVariant = layer0Variant,
                    TileType = TileType.Floor,
                    IsWalkable = true,
                    IsDestructible = true,
                    Durability = defaultFloorDurability,
                    MaxDurability = defaultFloorDurability,
                    ObjectType = "Floor"
                };
                tileLayer.ApplyTile(tile, baseLayerTileMap, baseLayerMap);
            }
        }

        PlaceDoors(baseLayerTileMap, tileLayer, baseLayerMap, defaultDoorDurability, layerDepth: 0);

        // Build primary maps (copies for active-layer collision)
        var primaryMap = new DensityMap(config.SegmentSizeTiles, config.SegmentSizeTiles);
        Array.Copy(baseLayerMap.Density, primaryMap.Density, baseLayerMap.Density.Length);
        var primaryTileMap = new TileMap(config.SegmentSizeTiles, config.SegmentSizeTiles);
        for (var y = 0; y < baseLayerTileMap.Height; y++)
        for (var x = 0; x < baseLayerTileMap.Width; x++)
            primaryTileMap.Tiles[y][x] = baseLayerTileMap.Tiles[y][x];

        // Spawn player
        var start = SpawnFinder.FindFirstFloor(baseLayerMap);
        var player = WorldAdapter.CreateEntity(_characterId, start.X + 0.5f, start.Y + 0.5f);
        var world = new SegmentWorld(primaryMap, player);

        return new SegmentContent(
            primaryMap,
            primaryTileMap,
            tileLayer,
            world,
            levelMaps,
            levelTileMaps,
            generatedLayers,
            totalLayers,
            exposedLayerDepth,
            layerTileVariants,
            layerHasMap,
            seed,
            config);
    }

    /// <summary>
    /// Carves floor openings at the edges of the density map where this segment
    /// connects to a neighbor dungeon segment, then extends a connecting corridor
    /// inward until it reaches existing dungeon floor, linking the edge passage
    /// into the main corridor network.
    /// </summary>
    private void CarveEdgePassages(DensityMap map, SegmentAddress address, int size)
    {
        if (_layout is null) return;

        const int passageWidth = 4;
        const int passageDepth = 3;
        var center = size / 2;
        var halfWidth = passageWidth / 2;

        // Right edge: neighbor at (+1, 0, 0)
        if (_layout.Contains(address.Offset(1, 0, 0)))
        {
            for (var d = 0; d < passageDepth; d++)
            for (var i = -halfWidth; i < halfWidth; i++)
            {
                var x = size - 1 - d;
                var y = center + i;
                if (x >= 0 && x < size && y >= 0 && y < size)
                    map.At(x, y) = -1f;
            }

            ConnectEdgeToFloor(map, size, center, halfWidth, size - passageDepth - 1, -1, horizontal: true);
        }

        // Left edge: neighbor at (-1, 0, 0)
        if (_layout.Contains(address.Offset(-1, 0, 0)))
        {
            for (var d = 0; d < passageDepth; d++)
            for (var i = -halfWidth; i < halfWidth; i++)
            {
                var x = d;
                var y = center + i;
                if (x >= 0 && x < size && y >= 0 && y < size)
                    map.At(x, y) = -1f;
            }

            ConnectEdgeToFloor(map, size, center, halfWidth, passageDepth, 1, horizontal: true);
        }

        // Bottom edge: neighbor at (0, +1, 0)
        if (_layout.Contains(address.Offset(0, 1, 0)))
        {
            for (var d = 0; d < passageDepth; d++)
            for (var i = -halfWidth; i < halfWidth; i++)
            {
                var x = center + i;
                var y = size - 1 - d;
                if (x >= 0 && x < size && y >= 0 && y < size)
                    map.At(x, y) = -1f;
            }

            ConnectEdgeToFloor(map, size, center, halfWidth, size - passageDepth - 1, -1, horizontal: false);
        }

        // Top edge: neighbor at (0, -1, 0)
        if (_layout.Contains(address.Offset(0, -1, 0)))
        {
            for (var d = 0; d < passageDepth; d++)
            for (var i = -halfWidth; i < halfWidth; i++)
            {
                var x = center + i;
                var y = d;
                if (x >= 0 && x < size && y >= 0 && y < size)
                    map.At(x, y) = -1f;
            }

            ConnectEdgeToFloor(map, size, center, halfWidth, passageDepth, 1, horizontal: false);
        }
    }

    /// <summary>
    /// Scans inward from an edge passage opening until it reaches existing dungeon floor,
    /// then carves a connecting corridor between the two, ensuring the edge passage is
    /// linked to the main dungeon corridor network with proper floor tiles.
    /// </summary>
    /// <param name="map">The density map to carve into.</param>
    /// <param name="size">Segment size in tiles.</param>
    /// <param name="center">Center coordinate (size / 2) for the cross-axis.</param>
    /// <param name="halfWidth">Half of the passage width.</param>
    /// <param name="scanStart">First position along the primary axis to begin scanning.</param>
    /// <param name="scanStep">Direction to scan: -1 toward 0, +1 toward size-1.</param>
    /// <param name="horizontal">True for left/right edges (scan along X); false for top/bottom (scan along Y).</param>
    private static void ConnectEdgeToFloor(DensityMap map, int size, int center, int halfWidth, int scanStart, int scanStep, bool horizontal)
    {
        var endPos = scanStart;
        var foundFloor = false;

        for (var pos = scanStart; pos >= 0 && pos < size; pos += scanStep)
        {
            for (var i = -halfWidth; i < halfWidth; i++)
            {
                int x, y;
                if (horizontal)
                {
                    x = pos;
                    y = center + i;
                }
                else
                {
                    x = center + i;
                    y = pos;
                }

                if (x >= 0 && x < size && y >= 0 && y < size && map.Sample(x, y) <= 0f)
                {
                    foundFloor = true;
                    endPos = pos;
                    break;
                }
            }

            if (foundFloor)
                break;
        }

        if (!foundFloor)
            endPos = size / 2;

        var minPos = Math.Min(scanStart, endPos);
        var maxPos = Math.Max(scanStart, endPos);

        for (var pos = minPos; pos <= maxPos; pos++)
        {
            for (var i = -halfWidth; i < halfWidth; i++)
            {
                int x, y;
                if (horizontal)
                {
                    x = pos;
                    y = center + i;
                }
                else
                {
                    x = center + i;
                    y = pos;
                }

                if (x >= 0 && x < size && y >= 0 && y < size)
                    map.At(x, y) = -1f;
            }
        }
    }

    private static void PlaceDoors(TileMap tileMap, TileLayer tileLayer, DensityMap densityMap, float doorDurability, int layerDepth)
    {
        for (var y = 1; y < tileMap.Height - 1; y++)
        {
            for (var x = 1; x < tileMap.Width - 1; x++)
            {
                if (tileMap.Tiles[y][x] != TileType.Floor)
                    continue;

                var up = tileMap.Tiles[y - 1][x];
                var down = tileMap.Tiles[y + 1][x];
                var left = tileMap.Tiles[y][x - 1];
                var right = tileMap.Tiles[y][x + 1];

                var verticalDoor = up == TileType.Wall && down == TileType.Wall && left == TileType.Floor && right == TileType.Floor;
                var horizontalDoor = left == TileType.Wall && right == TileType.Wall && up == TileType.Floor && down == TileType.Floor;

                if ((verticalDoor || horizontalDoor) && (x + y) % 7 == 0)
                {
                    tileMap.Doors.Add((x, y));
                    var tile = new Tile
                    {
                        GridX = x,
                        GridY = y,
                        LayerDepth = layerDepth,
                        TileVariant = 0,
                        TileType = TileType.Door,
                        IsWalkable = false,
                        IsOpen = false,
                        IsDestructible = true,
                        Durability = doorDurability,
                        MaxDurability = doorDurability,
                        ObjectType = "Door"
                    };
                    tileLayer.ApplyTile(tile, tileMap, densityMap);
                }
            }
        }
    }
}
