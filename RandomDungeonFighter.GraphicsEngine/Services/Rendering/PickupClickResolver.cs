using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Models;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Resolves the topmost floor pickup target at a segment-local click (reverse draw order).
/// </summary>
internal static class PickupClickResolver
{
    public static PickupClickTarget? Resolve(
        float clickX,
        float clickY,
        GameSessionController session,
        MonsterService? monsterService,
        IDefinitionStore? definitionStore,
        float tileSize,
        float creatureSpriteScale,
        Func<EntityId, ItemInstance?>? resolveItem = null)
    {
        if (!TryResolveDepth(session, out var depthLevel, out var dungeonIndex))
            return null;

        var activeLocation = session.IsSurfaceMode
            ? PlacedLocationContext.Surface
            : PlacedLocationContext.Dungeon;

        var world = session.World;
        var seg = world.Player.Position.Segment;
        var segSize = session.Session.Config.SegmentSizeTiles;
        var digState = session.CurrentDigState;

        if (digState is not null)
        {
            var placed = digState.PlacedObjects;
            for (var i = placed.Count - 1; i >= 0; i--)
            {
                var obj = placed[i];
                if (!obj.IsActive || obj.Location != activeLocation)
                    continue;
                if (obj.Location == PlacedLocationContext.Dungeon
                    && (obj.DepthLevel != depthLevel || obj.DungeonIndex != dungeonIndex))
                    continue;
                if (!obj.Category.HasFlag(PlacedObjectCategory.Item)
                    && !obj.Category.HasFlag(PlacedObjectCategory.Debris))
                    continue;

                var localX = obj.Position.X - seg.SegX * segSize;
                var localY = obj.Position.Y - seg.SegY * segSize;
                var item = obj.LinkedItemId is { } linkedId ? resolveItem?.Invoke(linkedId) : null;
                if (FloorDropItemPartHitTest.ContainsPickupTarget(clickX, clickY, localX, localY, item, definitionStore))
                    return new PickupClickTarget(PickupClickTargetKind.PlacedItem, i, PlacedObjectId: obj.ObjectId);
            }
        }

        if (digState is not null)
        {
            var placed = digState.PlacedObjects;
            for (var i = placed.Count - 1; i >= 0; i--)
            {
                var limb = placed[i];
                if (!limb.IsActive || limb.Location != activeLocation)
                    continue;
                if (limb.Location == PlacedLocationContext.Dungeon
                    && limb.DepthLevel != depthLevel)
                    continue;
                if (!limb.Category.HasFlag(PlacedObjectCategory.BodyPart))
                    continue;

                var localX = limb.Position.X - seg.SegX * segSize;
                var localY = limb.Position.Y - seg.SegY * segSize;
                var partType = Enum.TryParse<BodyPartType>(limb.PartType, out var parsed)
                    ? parsed
                    : BodyPartType.Head;
                var bounds = FloorDropPickupBounds.ForBodyPart(localX, localY, partType, tileSize, creatureSpriteScale);
                if (bounds.Contains(clickX, clickY))
                    return new PickupClickTarget(PickupClickTargetKind.PlacedBodyPart, i, PlacedObjectId: limb.ObjectId);
            }

            var layout = digState.DungeonLayout;
            if (layout is not null)
            {
                var chunks = digState.ResourceChunks;
                for (var i = chunks.Count - 1; i >= 0; i--)
                {
                    var chunk = chunks[i];
                    if (!chunk.IsActive)
                        continue;

                    var chunkLevel = layout.ResolveLevelIndex((long)Math.Round(chunk.Z));
                    if (chunkLevel != depthLevel)
                        continue;

                    var localX = (float)(chunk.X - seg.SegX * segSize);
                    var localY = (float)(chunk.Y - seg.SegY * segSize);
                    var bounds = FloorDropPickupBounds.ForResourceChunk(localX, localY, chunk.Volume);
                    if (bounds.Contains(clickX, clickY))
                        return new PickupClickTarget(PickupClickTargetKind.ResourceChunk, i);
                }
            }
        }

        if (monsterService is not null)
        {
            var player = world.Player;
            var playerLocalX = player.X;
            var playerLocalY = player.Y;
            var corpses = monsterService.DeadMonsters;
            for (var i = corpses.Count - 1; i >= 0; i--)
            {
                var corpse = corpses[i];
                if (!corpse.IsActive || corpse.DepthLevel != depthLevel)
                    continue;
                if (corpse.DungeonIndex != dungeonIndex)
                    continue;
                if (!CorpseHasPickupEntries(corpse))
                    continue;

                var (viewLocalX, viewLocalY) = PickupTileBounds.CorpseViewLocalPosition(
                    corpse.X, corpse.Y, seg.SegX, seg.SegY, segSize);
                var bounds = FloorDropPickupBounds.ForCorpse(viewLocalX, viewLocalY, tileSize, creatureSpriteScale);
                if (!bounds.Contains(clickX, clickY))
                    continue;

                if (!PickupTileBounds.IsPlayerWithinCorpseLootRange(
                        playerLocalX,
                        playerLocalY,
                        corpse.X,
                        corpse.Y,
                        seg.SegX,
                        seg.SegY,
                        segSize))
                    continue;

                return new PickupClickTarget(PickupClickTargetKind.Corpse, i, EntityId: corpse.Id);
            }
        }

        return null;
    }

    internal static bool CorpseHasPickupEntries(RandomDungeonFighter.CoreGameEngine.Creatures.Monsters.MonsterInstance corpse)
    {
        if (corpse.CarriedKeyId.HasValue || corpse.ResourceChunks.Count > 0)
            return true;

        foreach (var bodyPart in corpse.BodyParts)
        {
            if (bodyPart.WornItems.Count > 0)
                return true;
        }

        return false;
    }

    /// <summary>
    /// True when a corpse is under the click but the player is not within loot range.
    /// </summary>
    internal static bool IsCorpseClickOutOfLootRange(
        float clickX,
        float clickY,
        GameSessionController session,
        MonsterService? monsterService,
        float tileSize,
        float creatureSpriteScale)
    {
        if (monsterService is null || !TryResolveDepth(session, out var depthLevel, out var dungeonIndex))
            return false;

        var world = session.World;
        var seg = world.Player.Position.Segment;
        var segSize = session.Session.Config.SegmentSizeTiles;
        var player = world.Player;

        foreach (var corpse in monsterService.DeadMonsters)
        {
            if (!corpse.IsActive || corpse.DepthLevel != depthLevel)
                continue;
            if (corpse.DungeonIndex != dungeonIndex)
                continue;
            if (!CorpseHasPickupEntries(corpse))
                continue;

            var (viewLocalX, viewLocalY) = PickupTileBounds.CorpseViewLocalPosition(
                corpse.X, corpse.Y, seg.SegX, seg.SegY, segSize);
            var bounds = FloorDropPickupBounds.ForCorpse(viewLocalX, viewLocalY, tileSize, creatureSpriteScale);
            if (!bounds.Contains(clickX, clickY))
                continue;

            return !PickupTileBounds.IsPlayerWithinCorpseLootRange(
                player.X,
                player.Y,
                corpse.X,
                corpse.Y,
                seg.SegX,
                seg.SegY,
                segSize);
        }

        return false;
    }

    internal static bool TryResolveDepth(
        GameSessionController session,
        out int depthLevel,
        out int dungeonIndex)
    {
        depthLevel = 0;
        dungeonIndex = 0;

        var digState = session.CurrentDigState;
        if (digState?.DungeonLayout is not null)
        {
            var segSize = session.Session.Config.SegmentSizeTiles;
            var playerAbsZ = (long)Math.Round(session.ZSlice * segSize);
            var levelInfo = digState.DungeonLayout.ResolveLevelInfo(playerAbsZ);
            if (levelInfo is null)
                return false;

            depthLevel = levelInfo.Value.Index;
            dungeonIndex = levelInfo.Value.DungeonIndex;
            return true;
        }

        if (!session.IsUndergroundMode)
            return true;

        return false;
    }
}
