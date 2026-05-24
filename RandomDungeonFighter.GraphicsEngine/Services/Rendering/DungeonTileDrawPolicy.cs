using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Tile and creature draw visibility decisions extracted from <see cref="DungeonTileRenderer"/>.
/// </summary>
public static class DungeonTileDrawPolicy
{
    public readonly record struct MonsterDrawDepthFilter(int DepthLevel, int DungeonIndex);

    public static bool TryResolveMonsterDrawDepth(
        bool hasDungeonLayout,
        bool isUndergroundMode,
        int? levelIndex,
        int? dungeonIndex,
        out MonsterDrawDepthFilter filter)
    {
        if (hasDungeonLayout && levelIndex is int depth && dungeonIndex is int dungeon)
        {
            filter = new MonsterDrawDepthFilter(depth, dungeon);
            return true;
        }

        if (!isUndergroundMode)
        {
            filter = new MonsterDrawDepthFilter(0, 0);
            return true;
        }

        filter = default;
        return false;
    }

    public static bool ShouldDrawEntityAtDepth(
        int entityDepthLevel,
        int entityDungeonIndex,
        int renderDepthLevel,
        int renderDungeonIndex,
        bool isActive) =>
        isActive
        && entityDepthLevel == renderDepthLevel
        && entityDungeonIndex == renderDungeonIndex;

    public static bool ShouldDrawAliveMonster(
        MonsterState state,
        int monsterDepthLevel,
        int monsterDungeonIndex,
        int renderDepthLevel,
        int renderDungeonIndex) =>
        state == MonsterState.Alive
        && ShouldDrawEntityAtDepth(
            monsterDepthLevel,
            monsterDungeonIndex,
            renderDepthLevel,
            renderDungeonIndex,
            isActive: true);

    public static bool ShouldDrawCorpse(
        bool showCorpses,
        int corpseDepthLevel,
        int corpseDungeonIndex,
        int renderDepthLevel,
        int renderDungeonIndex,
        bool isActive) =>
        showCorpses
        && ShouldDrawEntityAtDepth(
            corpseDepthLevel,
            corpseDungeonIndex,
            renderDepthLevel,
            renderDungeonIndex,
            isActive);

    public static float AdvanceSmoothCorpseScale(
        float current,
        float target,
        float deltaTime,
        float lerpSpeed) =>
        current + (target - current) * Math.Clamp(lerpSpeed * deltaTime, 0f, 1f);

    public static int JunctionConnectedSides(VoxelTileType tileType, byte incomingDir)
    {
        if (incomingDir > 3) return 0;
        var inc = 1 << incomingDir;
        var fwd = 1 << ((incomingDir + 2) % 4);
        var rgt = 1 << ((incomingDir + 1) % 4);
        var lft = 1 << ((incomingDir + 3) % 4);
        return tileType switch
        {
            VoxelTileType.JunctionCross => inc | fwd | rgt | lft,
            VoxelTileType.JunctionT => inc | rgt | lft,
            VoxelTileType.JunctionRight => inc | rgt,
            VoxelTileType.JunctionLeft => inc | lft,
            VoxelTileType.JunctionDeadEnd => inc,
            VoxelTileType.JunctionEntrance => inc | fwd,
            VoxelTileType.JunctionStairs => inc,
            VoxelTileType.JunctionRoomStairs => inc,
            _ => 0,
        };
    }

    public static int ComputeResourceChunkDropPixels(float tileSize, double volume)
    {
        var sideMetres = Math.Cbrt(Math.Max(0.0, volume));
        var tileFraction = sideMetres / CoreGameEngine.World.Spatial.WorldLayoutConstants.DefinitionMetresPerWorldTile;
        return Math.Max(1, (int)Math.Round(tileSize * tileFraction));
    }

    public static Rectangle ComputeChunkScreenRect(
        Vector2 origin,
        float localX,
        float localY,
        float tileSize,
        int dropSizePixels)
    {
        var halfDrop = dropSizePixels / 2;
        var screenX = origin.X + localX * tileSize - halfDrop;
        var screenY = origin.Y + localY * tileSize - halfDrop;
        return new Rectangle((int)screenX, (int)screenY, dropSizePixels, dropSizePixels);
    }
}
