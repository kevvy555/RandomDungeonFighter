using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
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
        IReadOnlyList<DroppedPart> droppedParts,
        IReadOnlyList<DroppedLimb> droppedLimbs,
        float tileSize,
        float creatureSpriteScale)
    {
        if (!TryResolveDepth(session, out var depthLevel, out var dungeonIndex))
            return null;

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
                if (!obj.IsActive || obj.DepthLevel != depthLevel || obj.DungeonIndex != dungeonIndex)
                    continue;
                if (!obj.Category.HasFlag(PlacedObjectCategory.Item))
                    continue;

                var localX = obj.Position.X - seg.SegX * segSize;
                var localY = obj.Position.Y - seg.SegY * segSize;
                var bounds = FloorDropPickupBounds.ForPlacedItem(localX, localY, tileSize);
                if (bounds.Contains(clickX, clickY))
                    return new PickupClickTarget(PickupClickTargetKind.PlacedItem, i, PlacedObjectId: obj.ObjectId);
            }
        }

        for (var i = droppedLimbs.Count - 1; i >= 0; i--)
        {
            var limb = droppedLimbs[i];
            if (limb.DepthLevel != depthLevel)
                continue;

            var localX = limb.WorldX - seg.SegX * segSize;
            var localY = limb.WorldY - seg.SegY * segSize;
            var drawPx = FloorDropPickupBounds.LimbDrawSizePx(limb.PartType, limb.DrawSize);
            var bounds = FloorDropPickupBounds.ForLimb(localX, localY, drawPx, tileSize);
            if (bounds.Contains(clickX, clickY))
                return new PickupClickTarget(PickupClickTargetKind.SceneDroppedLimb, i);
        }

        if (digState is not null)
        {
            var placed = digState.PlacedObjects;
            for (var i = placed.Count - 1; i >= 0; i--)
            {
                var limb = placed[i];
                if (!limb.IsActive || limb.DepthLevel != depthLevel)
                    continue;
                if (!limb.Category.HasFlag(PlacedObjectCategory.BodyPart))
                    continue;

                var localX = limb.Position.X - seg.SegX * segSize;
                var localY = limb.Position.Y - seg.SegY * segSize;
                var partType = Enum.TryParse<BodyPartType>(limb.PartType, out var parsed)
                    ? parsed
                    : BodyPartType.Head;
                var drawPx = SeveredLimbManager.PartTypeToSize(partType);
                var bounds = FloorDropPickupBounds.ForLimb(localX, localY, drawPx, tileSize);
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
            var weapons = monsterService.DroppedItems;
            for (var i = weapons.Count - 1; i >= 0; i--)
            {
                var drop = weapons[i];
                if (!drop.IsActive || drop.DepthLevel != depthLevel)
                    continue;

                var localX = (float)(drop.X - seg.SegX * segSize);
                var localY = (float)(drop.Y - seg.SegY * segSize);
                var item = monsterService.ItemStorage?.GetItem(drop.ItemId);
                var bounds = FloorDropPickupBounds.ForDroppedWeapon(localX, localY, definitionStore, item);
                if (bounds.Contains(clickX, clickY))
                    return new PickupClickTarget(PickupClickTargetKind.DroppedWeapon, i, EntityId: drop.ItemId);
            }
        }

        for (var i = droppedParts.Count - 1; i >= 0; i--)
        {
            var drop = droppedParts[i];
            if (!drop.IsActive || drop.DepthLevel != depthLevel || drop.DungeonIndex != dungeonIndex)
                continue;

            var localX = drop.WorldX - seg.SegX * segSize;
            var localY = drop.WorldY - seg.SegY * segSize;
            var bounds = FloorDropPickupBounds.StandardDropAt(localX, localY);
            if (bounds.Contains(clickX, clickY))
                return new PickupClickTarget(PickupClickTargetKind.DroppedPart, i);
        }

        if (monsterService is not null)
        {
            var corpses = monsterService.DeadMonsters;
            for (var i = corpses.Count - 1; i >= 0; i--)
            {
                var corpse = corpses[i];
                if (!corpse.IsActive || corpse.DepthLevel != depthLevel)
                    continue;
                if (!corpse.CarriedKeyId.HasValue && corpse.ResourceChunks.Count == 0)
                    continue;

                var localX = (float)(corpse.X - seg.SegX * segSize);
                var localY = (float)(corpse.Y - seg.SegY * segSize);
                var bounds = FloorDropPickupBounds.ForCorpse(localX, localY, tileSize, creatureSpriteScale);
                if (bounds.Contains(clickX, clickY))
                    return new PickupClickTarget(PickupClickTargetKind.Corpse, i, EntityId: corpse.Id);
            }
        }

        return null;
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
