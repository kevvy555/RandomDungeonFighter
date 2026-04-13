using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Builds a minimal <see cref="GameSession"/> for the arena — a single flat room
/// surrounded by walls. No dungeon layout, no spatial engine, no multi-layer support.
/// The session is stored in <see cref="GameSessionStore.Current"/> so
/// <c>DungeonGameScene</c> can consume it unchanged.
/// </summary>
public static class ArenaSessionBuilder
{
    /// <summary>
    /// Creates and stores a minimal arena session.
    /// </summary>
    /// <param name="config">Arena configuration (uses Seed and RoomSize).</param>
    /// <param name="characterId">Entity ID of the temporary player character.</param>
    /// <returns>The created game session (also stored in <see cref="GameSessionStore.Current"/>).</returns>
    public static GameSession Build(ArenaConfig config, EntityId characterId)
    {
        var size = config.RoomSize;
        var seed = config.Seed;

        // ── Density map: walls around the edges, floor in the centre ──
        var map = new DensityMap(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool isWall = x == 0 || y == 0 || x == size - 1 || y == size - 1;
            map.At(x, y) = isWall ? 1f : -1f;
        }

        // ── Tile map ──
        var tileMap = new TileMap(size, size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            tileMap.Tiles[y][x] = (x == 0 || y == 0 || x == size - 1 || y == size - 1)
                ? TileType.Wall
                : TileType.Floor;
        }

        // ── Tile layer (wall + floor tiles) ──
        var tileLayer = new TileLayer();
        const float wallDurability = 100f;
        const float floorDurability = 50f;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool isWall = x == 0 || y == 0 || x == size - 1 || y == size - 1;
            var tile = new Tile
            {
                GridX = x,
                GridY = y,
                LayerDepth = 0,
                TileVariant = 0,
                TileType = isWall ? TileType.Wall : TileType.Floor,
                IsWalkable = !isWall,
                IsDestructible = false,
                Durability = isWall ? wallDurability : floorDurability,
                MaxDurability = isWall ? wallDurability : floorDurability,
                ObjectType = isWall ? "Wall" : "Floor"
            };
            tileLayer.ApplyTile(tile, tileMap, map);
        }

        // ── Exposed layer depth (single layer) ──
        var exposedLayerDepth = new int[size][];
        for (int y = 0; y < size; y++)
        {
            exposedLayerDepth[y] = new int[size];
        }

        // ── Player spawn at room centre ──
        float spawnX = size / 2f;
        float spawnY = size / 2f;
        var player = WorldAdapter.CreateEntity(characterId, spawnX, spawnY);
        var world = new SegmentWorld(map, player);

        // ── Single-layer arrays ──
        var levelMaps = new DensityMap[] { map };
        var levelTileMaps = new TileMap[] { tileMap };
        var generatedLayers = new bool[] { true };
        var layerTileVariants = new int[] { 0 };
        var layerHasMap = new bool[] { true };

        // ── Minimal session config ──
        var sessionConfig = new SessionConfig(
            SegmentSizeTiles: size,
            Seed: seed,
            PlayerSpeedTilesPerSecond: 5f,
            RoomCount: 1,
            MinLevelCount: 1,
            MaxLevelCount: 1);

        var session = new GameSession(
            characterId,
            sessionConfig,
            map,
            tileMap,
            tileLayer,
            world,
            levelMaps,
            levelTileMaps,
            generatedLayers,
            totalLayers: 1,
            exposedLayerDepth,
            baseSeed: seed,
            layerTileVariants,
            layerHasMap);

        GameSessionStore.Current = session;
        return session;
    }

    /// <summary>
    /// Returns the room centre coordinates for a given arena size.
    /// </summary>
    public static (float X, float Y) GetRoomCenter(int roomSize)
        => (roomSize / 2f, roomSize / 2f);

    /// <summary>
    /// Returns a usable radius (in tiles) for the inner area of the arena room.
    /// </summary>
    public static int GetRoomRadius(int roomSize)
        => Math.Max(1, (roomSize / 2) - 2);
}
