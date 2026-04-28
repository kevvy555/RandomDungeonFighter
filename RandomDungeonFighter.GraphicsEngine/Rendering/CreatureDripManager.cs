using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez;
using Nez.Particles;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Manages wound-based drip particle emitters for actively bleeding creatures (player and monsters).
/// Each bleeding creature gets a single emitter whose intensity scales with total bleed rate.
/// Dripped blood accumulates into floor pools via <see cref="BloodPoolManager"/>.
/// </summary>
internal sealed class CreatureDripManager
{
    private readonly struct EmitterEntry
    {
        public ParticleEmitter Emitter { get; init; }
        public ParticleEmitterConfig Config { get; init; }
        public Guid PoolId { get; init; }
    }

    private readonly Dictionary<EntityId, EmitterEntry> _emitters = new();
    private readonly HashSet<EntityId> _seenThisFrame = new();

    /// <summary>Render layer assigned to particle emitter components so they are picked up by the scene's renderer.</summary>
    public int RenderLayer { get; set; }

    /// <summary>Volume of blood dripped per creature per second, accumulated for pool feeding.</summary>
    private const float PoolFeedIntervalSec = 0.25f;
    private float _poolFeedAccumulator;

    /// <summary>
    /// Updates all creature drip emitters from the latest bleed snapshots.
    /// Creates new emitters for newly bleeding creatures, removes emitters for creatures that
    /// stopped bleeding, and repositions / rescales active emitters.
    /// </summary>
    /// <param name="snapshots">Per-frame bleed state for every bleeding creature.</param>
    /// <param name="deltaTime">Frame delta in seconds.</param>
    /// <param name="worldToScreen">Converts world tile coords to screen pixel position.</param>
    /// <param name="createEntity">Factory delegate to create a Nez <see cref="Entity"/> (from the Scene).</param>
    /// <param name="bloodPoolMgr">Pool manager to feed drip volume into floor pools.</param>
    public void Update(
        IReadOnlyList<CreatureBleedSnapshot> snapshots,
        float deltaTime,
        Func<float, float, Vector2> worldToScreen,
        Func<string, Entity> createEntity,
        BloodPoolManager bloodPoolMgr)
    {
        _seenThisFrame.Clear();
        _poolFeedAccumulator += deltaTime;
        var feedPools = _poolFeedAccumulator >= PoolFeedIntervalSec;
        if (feedPools) _poolFeedAccumulator = 0f;

        for (var i = 0; i < snapshots.Count; i++)
        {
            var snap = snapshots[i];
            _seenThisFrame.Add(snap.CreatureId);

            if (!_emitters.TryGetValue(snap.CreatureId, out var entry))
            {
                entry = SpawnEmitter(snap, createEntity, bloodPoolMgr);
                _emitters[snap.CreatureId] = entry;
            }

            var screenPos = worldToScreen(snap.WorldX, snap.WorldY);
            entry.Emitter.Entity.Position = screenPos;

            BloodDripEmitterFactory.UpdateForWounds(
                entry.Config, snap.TotalBleedRateLitresPerSec, snap.TotalCutCount, snap.TotalDeepWoundCount);

            if (feedPools)
            {
                var litresThisPeriod = snap.TotalBleedRateLitresPerSec * PoolFeedIntervalSec;
                if (litresThisPeriod > 0.0)
                    FeedPool(bloodPoolMgr, entry.PoolId, snap, litresThisPeriod);
            }
        }

        RemoveStaleEmitters();
    }

    private EmitterEntry SpawnEmitter(
        CreatureBleedSnapshot snap,
        Func<string, Entity> createEntity,
        BloodPoolManager bloodPoolMgr)
    {
        var (flowDirX, flowDirY) = RoomFlowDirection.GetFlowVector(snap.WorldX, snap.WorldY, snap.DungeonIndex);
        var (emitter, config) = BloodDripEmitterFactory.CreateForWounds(
            snap.BloodColorPacked, flowDirX, flowDirY,
            snap.TotalBleedRateLitresPerSec, snap.TotalCutCount, snap.TotalDeepWoundCount);

        var entity = createEntity($"creature-drip-{snap.CreatureId.Value:N}");
        entity.AddComponent(emitter);
        emitter.RenderLayer = RenderLayer;
        emitter.Play();

        var poolId = Guid.NewGuid();
        bloodPoolMgr.SpawnPool(poolId, snap.WorldX, snap.WorldY,
            snap.DepthLevel, snap.DungeonIndex,
            snap.TotalBleedRateLitresPerSec * 10.0,
            snap.BloodColorPacked, flowDirX, flowDirY);

        return new EmitterEntry { Emitter = emitter, Config = config, PoolId = poolId };
    }

    private static void FeedPool(BloodPoolManager mgr, Guid poolId, CreatureBleedSnapshot snap, double litres)
    {
        var result = new DrainTickResult(
            poolId, snap.WorldX, snap.WorldY,
            snap.DepthLevel, snap.DungeonIndex,
            litres, litres, 1.0, snap.BloodColorPacked);
        mgr.Update(new[] { result });
    }

    private void RemoveStaleEmitters()
    {
        List<EntityId>? toRemove = null;
        foreach (var kvp in _emitters)
        {
            if (_seenThisFrame.Contains(kvp.Key)) continue;
            toRemove ??= new List<EntityId>();
            toRemove.Add(kvp.Key);
        }

        if (toRemove is null) return;
        foreach (var id in toRemove)
        {
            var entry = _emitters[id];
            entry.Emitter.PauseEmission();
            entry.Emitter.OnAllParticlesExpired += e => e.Entity?.Destroy();
            _emitters.Remove(id);
        }
    }

    /// <summary>Removes all emitters (e.g. on room/level transition).</summary>
    public void Clear()
    {
        foreach (var entry in _emitters.Values)
        {
            entry.Emitter.PauseEmission();
            entry.Emitter.Entity?.Destroy();
        }
        _emitters.Clear();
    }
}
