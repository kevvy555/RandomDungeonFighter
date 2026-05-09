using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Collision;

/// <summary>
/// Derives axis-aligned half-extents in tile space from a creature torso (widest <see cref="BodyPartType.Torso"/> by width).
/// </summary>
public static class TorsoCollisionBounds
{
    public static (float halfW, float halfD) GetHalfExtentsOrFallback(WorldEntity entity)
    {
        var hw = entity.CollisionHalfWidth;
        var hd = entity.CollisionHalfDepth;
        if (hw > 0f && hd > 0f)
            return (hw, hd);

        var r = entity.CollisionRadius;
        if (r > 0f)
            return (r, r);

        return (0.01f, 0.01f);
    }

    /// <summary>
    /// Sets <see cref="WorldEntity.CollisionHalfWidth"/>, <see cref="WorldEntity.CollisionHalfDepth"/>,
    /// and <see cref="WorldEntity.CollisionRadius"/> to <c>max(halfW, halfD)</c> for world probes.
    /// </summary>
    /// <param name="torsoWidthInTileUnits">Matches <c>bodyPixelWidth / tileSize</c> from
    /// <c>CreatureSpriteSizing.BaseBodyPixelSize</c> (one layout norm width in tile space).</param>
    public static void ApplyToEntityFromBodyParts(
        WorldEntity entity,
        IReadOnlyList<BodyPartComponent> bodyParts,
        float fallbackMaxRadius,
        float torsoWidthInTileUnits = 1f)
    {
        BodyPartComponent? best = null;
        var bestW = 0.0;
        foreach (var p in bodyParts)
        {
            if (p.PartType != BodyPartType.Torso || p.IsSevered)
                continue;
            if (p.Width > bestW)
            {
                bestW = p.Width;
                best = p;
            }
        }

        if (best is not null)
        {
            // Match CreatureBodyLayout: torso norm width = 1, norm height = Depth/Width; tile extent = norm * torsoWidthInTileUnits.
            var w = (float)best.Width;
            if (w < 1e-6f) w = 1f;
            var normH = (float)best.Depth / w;
            var hw = 0.5f * torsoWidthInTileUnits;
            var hd = 0.5f * normH * torsoWidthInTileUnits;
            entity.CollisionHalfWidth = hw;
            entity.CollisionHalfDepth = hd;
            entity.CollisionRadius = System.MathF.Max(hw, hd);
        }
        else
        {
            entity.CollisionHalfWidth = fallbackMaxRadius;
            entity.CollisionHalfDepth = fallbackMaxRadius;
            entity.CollisionRadius = fallbackMaxRadius;
        }
    }
}
