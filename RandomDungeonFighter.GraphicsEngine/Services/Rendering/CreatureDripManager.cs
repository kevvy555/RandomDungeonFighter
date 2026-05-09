using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez;
using Nez.Particles;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Manages wound-based drip particle emitters for actively bleeding creatures (player and monsters).
/// Each bleeding body part gets its own emitter keyed by creature + body-part identity.
/// Dripped blood accumulates into floor pools via <see cref="BloodPoolManager"/>.
/// </summary>
internal sealed class CreatureDripManager
{
    private readonly record struct CreaturePartEmitterKey(EntityId CreatureId, EntityId BodyPartId);

    private sealed class EmitterEntry
    {
        public required ParticleEmitter Emitter { get; init; }
        public required ParticleEmitterConfig Config { get; init; }
        public required Guid PoolId { get; init; }

        /// <summary>
        /// Running total fed into <see cref="BloodPoolManager"/> for this drip source.
        /// Must match <see cref="DrainTickResult.TotalDrainedLitres"/> semantics (cumulative).
        /// </summary>
        public double CumulativeLitresFed;
    }

    private readonly Dictionary<CreaturePartEmitterKey, EmitterEntry> _emitters = new();
    private readonly HashSet<CreaturePartEmitterKey> _seenThisFrame = new();

    /// <summary>Render layer assigned to particle emitter components so they are picked up by the scene's renderer.</summary>
    public int RenderLayer { get; set; }

    /// <summary>Volume of blood dripped per creature per second, accumulated for pool feeding.</summary>
    private const float PoolFeedIntervalSec = 0.25f;
    private float _poolFeedAccumulator;

    /// <summary>
    /// Max litres used for pool radius cap (<see cref="BloodPoolManager.SpawnPool"/> initial blood).
    /// Severed-limb pools use actual part blood volume (often under ~1 L). Stump bleed rates can be
    /// very high L/s; <c>bleedRate * 10</c> made wound pools enormous. Keep wound puddles limb-like.
    /// </summary>
    private const double PoolInitialBloodLitresMax = 0.75;

    /// <summary>Seconds of bleed at current rate used to budget default pool capacity (before max clamp).</summary>
    private const double PoolInitialBloodBleedWindowSec = 2.5;

    /// <summary>Floor so tiny bleed rates still produce a visible speck.</summary>
    private const double PoolInitialBloodLitresMin = 0.04;

    /// <summary>Exposed for tests. Limb-scale cap for wound drip pool <see cref="BloodPoolEffect.InitialBloodLitres"/>.</summary>
    internal static double GetCreatureDripPoolInitialBloodLitres(double bleedRateLitresPerSec)
    {
        var fromBleedWindow = bleedRateLitresPerSec * PoolInitialBloodBleedWindowSec;
        return Math.Clamp(fromBleedWindow, PoolInitialBloodLitresMin, PoolInitialBloodLitresMax);
    }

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
        Func<EntityId, BodyPartType, int, BodyPartAnchorPoint, Vector2?>? getPartScreenAnchor,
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
            for (var p = 0; p < snap.BodyPartBleeds.Count; p++)
            {
                var part = snap.BodyPartBleeds[p];
                var key = new CreaturePartEmitterKey(snap.CreatureId, part.BodyPartId);
                _seenThisFrame.Add(key);

                if (!_emitters.TryGetValue(key, out var entry))
                {
                    entry = SpawnEmitter(snap, part, ResolveAnchorPoint(part), getPartScreenAnchor, createEntity, bloodPoolMgr);
                    _emitters[key] = entry;
                }

                var worldX = part.WorldX + GetPartOffsetX(part.SourcePartType, part.SourceSideIndex);
                var worldY = part.WorldY + GetPartOffsetY(part.SourcePartType);
                var screenPos = getPartScreenAnchor?.Invoke(snap.CreatureId, part.SourcePartType, part.SourceSideIndex, ResolveAnchorPoint(part))
                    ?? worldToScreen(worldX, worldY);
                entry.Emitter.Entity.Position = screenPos;

                BloodDripEmitterFactory.UpdateForWounds(
                    entry.Config,
                    part.BleedRateLitresPerSec,
                    part.CutCount,
                    part.DeepWoundCount);

                if (feedPools)
                {
                    var litresThisPeriod = part.BleedRateLitresPerSec * PoolFeedIntervalSec;
                    if (litresThisPeriod > 0.0)
                    {
                        entry.CumulativeLitresFed += litresThisPeriod;
                        FeedPool(bloodPoolMgr, entry.PoolId, snap, part, litresThisPeriod, entry.CumulativeLitresFed);
                    }
                }
            }
        }

        RemoveStaleEmitters();
    }

    private EmitterEntry SpawnEmitter(
        CreatureBleedSnapshot snap,
        CreatureBodyPartBleedSnapshot part,
        BodyPartAnchorPoint anchorPoint,
        Func<EntityId, BodyPartType, int, BodyPartAnchorPoint, Vector2?>? getPartScreenAnchor,
        Func<string, Entity> createEntity,
        BloodPoolManager bloodPoolMgr)
    {
        var worldX = part.WorldX + GetPartOffsetX(part.SourcePartType, part.SourceSideIndex);
        var worldY = part.WorldY + GetPartOffsetY(part.SourcePartType);
        var (flowDirX, flowDirY) = RoomFlowDirection.GetFlowVector(worldX, worldY, snap.DungeonIndex);
        var (emitter, config) = BloodDripEmitterFactory.CreateForWounds(
            snap.BloodColorPacked, flowDirX, flowDirY,
            part.BleedRateLitresPerSec, part.CutCount, part.DeepWoundCount);

        var entity = createEntity($"creature-drip-{snap.CreatureId.Value:N}-{part.BodyPartId.Value:N}");
        entity.Position = getPartScreenAnchor?.Invoke(snap.CreatureId, part.SourcePartType, part.SourceSideIndex, anchorPoint)
            ?? Vector2.Zero;
        entity.AddComponent(emitter);
        emitter.RenderLayer = RenderLayer;
        emitter.Play();

        var poolId = Guid.NewGuid();
        bloodPoolMgr.SpawnPool(poolId, worldX, worldY,
            snap.DepthLevel, snap.DungeonIndex,
            GetCreatureDripPoolInitialBloodLitres(part.BleedRateLitresPerSec),
            snap.BloodColorPacked, flowDirX, flowDirY);

        return new EmitterEntry { Emitter = emitter, Config = config, PoolId = poolId, CumulativeLitresFed = 0.0 };
    }

    private static void FeedPool(
        BloodPoolManager mgr,
        Guid poolId,
        CreatureBleedSnapshot snap,
        CreatureBodyPartBleedSnapshot part,
        double litresThisTick,
        double cumulativeTotalDrainedLitres)
    {
        var worldX = part.WorldX + GetPartOffsetX(part.SourcePartType, part.SourceSideIndex);
        var worldY = part.WorldY + GetPartOffsetY(part.SourcePartType);
        var result = new DrainTickResult(
            poolId, worldX, worldY,
            snap.DepthLevel, snap.DungeonIndex,
            litresThisTick, cumulativeTotalDrainedLitres, 1.0, snap.BloodColorPacked);
        mgr.Update(new[] { result });
    }

    private void RemoveStaleEmitters()
    {
        List<CreaturePartEmitterKey>? toRemove = null;
        foreach (var kvp in _emitters)
        {
            if (_seenThisFrame.Contains(kvp.Key)) continue;
            toRemove ??= new List<CreaturePartEmitterKey>();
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

    private static float GetPartOffsetX(BodyPartType partType, int sideIndex)
    {
        var sideSign = sideIndex <= 0 ? -1f : 1f;
        var sideScale = 0.14f + 0.04f * Math.Min(sideIndex, 2);
        return partType switch
        {
            BodyPartType.Shoulder => sideSign * (sideScale * 0.85f),
            BodyPartType.UpperArm => sideSign * (sideScale * 1.00f),
            BodyPartType.LowerArm => sideSign * (sideScale * 1.10f),
            BodyPartType.Hand => sideSign * (sideScale * 1.25f),
            BodyPartType.Finger => sideSign * (sideScale * 1.35f),
            BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot or BodyPartType.Toe => sideSign * (sideScale * 0.8f),
            BodyPartType.Wing => sideSign * (sideScale * 1.3f),
            BodyPartType.Ear or BodyPartType.Eye => sideSign * 0.08f,
            _ => 0f
        };
    }

    private static float GetPartOffsetY(BodyPartType partType)
        => partType switch
        {
            BodyPartType.Head or BodyPartType.Ear or BodyPartType.Eye or BodyPartType.Nose or BodyPartType.Antenna => -0.20f,
            BodyPartType.Torso => 0f,
            BodyPartType.Shoulder => -0.04f,
            BodyPartType.UpperArm => 0.06f,
            BodyPartType.LowerArm => 0.12f,
            BodyPartType.Hand => 0.18f,
            BodyPartType.Finger => 0.21f,
            BodyPartType.UpperLeg or BodyPartType.LowerLeg => 0.16f,
            BodyPartType.Foot or BodyPartType.Toe => 0.24f,
            BodyPartType.Tail => 0.18f,
            BodyPartType.Wing => -0.06f,
            _ => 0f
        };

    private static BodyPartAnchorPoint ResolveAnchorPoint(CreatureBodyPartBleedSnapshot part)
    {
        if (!part.IsSevered)
            return BodyPartAnchorPoint.Center;

        // Severed bleed source should come from the cut face, not the center.
        return part.SourcePartType == part.PartType
            ? BodyPartAnchorPoint.ProximalEnd
            : BodyPartAnchorPoint.DistalEnd;
    }

    public bool HasActiveEmitters => _emitters.Count > 0;

    /// <summary>
    /// Renders wound drip particles in the dungeon sprite pass so they draw above floor blood pools
    /// but below the player and monsters. Emitters use screen-pixel positions (see <see cref="Update"/>).
    /// </summary>
    public void RenderBloodDripsBelowSpritePass(Batcher batcher, Camera camera)
    {
        if (_emitters.Count == 0)
            return;

        var matrix = (Matrix)camera.TransformMatrix;
        var currentMaterial = Material.DefaultMaterial;
        var batchBegun = false;

        foreach (var kv in _emitters)
        {
            var emitter = kv.Value.Emitter;
            if (!emitter.Enabled)
                continue;

            var nextMaterial = emitter.Material ?? Material.DefaultMaterial;
            if (!batchBegun)
            {
                batcher.End();
                batcher.Begin(nextMaterial, matrix);
                if (nextMaterial.Effect != null)
                    nextMaterial.OnPreRender(camera);
                currentMaterial = nextMaterial;
                batchBegun = true;
            }
            else if (nextMaterial != currentMaterial)
            {
                currentMaterial = nextMaterial;
                if (currentMaterial.Effect != null)
                    currentMaterial.OnPreRender(camera);
                batcher.End();
                batcher.Begin(currentMaterial, matrix);
            }

            emitter.Render(batcher, camera);
        }

        if (batchBegun)
            batcher.End();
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
