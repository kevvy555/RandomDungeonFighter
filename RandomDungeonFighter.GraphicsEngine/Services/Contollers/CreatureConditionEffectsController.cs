using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns player bleeding visual updates, limb blood drain, creature wound drip particles,
/// hit burst consumption, blood pool management, and particle probe debug spawning.
/// </summary>
internal sealed class CreatureConditionEffectsController
{
    // ── Services ────────────────────────────────────────────────────────────

    private readonly CharacterService _characterService;
    private readonly MonsterService? _monsterService;
    private readonly GameSessionController _sessionController;
    private readonly SegmentWorld _world;
    private readonly BleedService _playerBleedService = new();
    private readonly Func<float> _getTileSize;
    private readonly Func<string, Entity> _createEntity;
    private readonly Func<bool> _arenaInterceptDeath;
    private readonly Action _navigateToGameOver;
    private readonly int _particleRenderLayer;

    // ── Owned blood effect state ────────────────────────────────────────────

    /// <summary>Render layer for wound drip particles drawn in the dungeon sprite batch (under the player).</summary>
    internal const int CreatureBleedFloorParticleRenderLayer = -100;

    private readonly SeveredLimbBloodDrainService _limbDrainService = new();
    private readonly Dictionary<Guid, LimbBloodDripEmitterState> _bloodDripEmitters = new();

    private sealed class LimbBloodDripEmitterState
    {
        public required Nez.Particles.ParticleEmitter Emitter { get; init; }
        public required Nez.Particles.ParticleEmitterConfig Config { get; init; }
        public required double InitialBlood { get; init; }
        public required float WorldX { get; init; }
        public required float WorldY { get; init; }
    }
    private CreatureBleedSnapshot? _playerBleedSnapshot;

    // ── Settable resources (populated by Bootstrap/EnsureLoadedContent) ────

    internal BloodPoolManager BloodPoolManager { get; } = new();
    internal CreatureDripManager CreatureDripManager { get; } = new() { RenderLayer = CreatureBleedFloorParticleRenderLayer };

    internal bool HasLimbDripEmitters => _bloodDripEmitters.Count > 0;
    internal DungeonTileRenderer? TileRenderer { get; set; }

    // ── Constructor ─────────────────────────────────────────────────────────

    internal CreatureConditionEffectsController(
        CharacterService characterService,
        MonsterService? monsterService,
        GameSessionController sessionController,
        SegmentWorld world,
        Func<float> getTileSize,
        Func<string, Entity> createEntity,
        Func<bool> arenaInterceptDeath,
        Action navigateToGameOver,
        int particleRenderLayer)
    {
        _characterService = characterService;
        _monsterService = monsterService;
        _sessionController = sessionController;
        _world = world;
        _getTileSize = getTileSize;
        _createEntity = createEntity;
        _arenaInterceptDeath = arenaInterceptDeath;
        _navigateToGameOver = navigateToGameOver;
        _particleRenderLayer = particleRenderLayer;
    }

    // ── Initialisation ───────────────────────────────────────────────────────

    /// <summary>Initialises the blood pool manager with the 1x1 pixel texture.</summary>
    internal void Init(Texture2D px)
    {
        BloodPoolManager.Init(px);
    }

    /// <summary>
    /// Wires the <see cref="SeveredLimbManager.OnLanded"/> callback so that limb-landing events
    /// trigger blood drain, pool spawning, and drip emitter creation.
    /// </summary>
    internal void RegisterLimbDrainOnLanded(
        SeveredLimbManager severedLimbMgr,
        int particleRenderLayer,
        Func<BodyPartType, double, float, float, int, int, string, string, PlacedObject?> onLimbLandedDropPart,
        Func<Vector2> getRenderOrigin)
    {
        if (severedLimbMgr.OnLanded is not null)
            return;

        severedLimbMgr.OnLanded = (worldX, worldY, depthLevel, dungeonIndex, partType, mass, speciesId, primaryMaterialId, bloodVolumeLitres, bloodColorPacked) =>
        {
            var placed = onLimbLandedDropPart(partType, mass, worldX, worldY, depthLevel, dungeonIndex, speciesId, primaryMaterialId);

            if (bloodVolumeLitres <= 0.0 || placed is null)
                return;

            var drainWorldX = placed.Position.X;
            var drainWorldY = placed.Position.Y;
            var limbId = placed.ObjectId;

            var (flowDirX, flowDirY) = RoomFlowDirection.GetFlowVector(drainWorldX, drainWorldY, dungeonIndex);

            var limbDrain = new SeveredLimbBloodDrain
            {
                LimbObjectId = limbId,
                InitialBloodLitres = bloodVolumeLitres,
                RemainingBloodLitres = bloodVolumeLitres,
                WorldX = drainWorldX,
                WorldY = drainWorldY,
                DepthLevel = depthLevel,
                DungeonIndex = dungeonIndex,
                BloodColorPacked = bloodColorPacked
            };
            _limbDrainService.AddDrain(limbDrain);

            BloodPoolManager.SpawnPool(limbId, drainWorldX, drainWorldY, depthLevel, dungeonIndex,
                bloodVolumeLitres, bloodColorPacked, flowDirX, flowDirY);

            var initialFlowRate = limbDrain.DecayConstant * limbDrain.InitialBloodLitres;
            var (emitter, config) = BloodDripEmitterFactory.Create(bloodColorPacked, flowDirX, flowDirY, initialFlowRate);
            var emitterEntity = _createEntity($"blood-drip-{limbId:N}");
            var tileSize = _getTileSize();
            var seg = _world.Player.Position.Segment;
            var segSize = _sessionController.Session.Config.SegmentSizeTiles;
            var renderOrigin = getRenderOrigin();
            emitterEntity.Position = DungeonTileScreenMath.WorldTileToScreenPixel(
                drainWorldX, drainWorldY, seg.SegX, seg.SegY, segSize, tileSize, renderOrigin);
            emitterEntity.AddComponent(emitter);
            emitter.RenderLayer = CreatureBleedFloorParticleRenderLayer;
            emitter.Play();
            _bloodDripEmitters[limbId] = new LimbBloodDripEmitterState
            {
                Emitter = emitter,
                Config = config,
                InitialBlood = bloodVolumeLitres,
                WorldX = drainWorldX,
                WorldY = drainWorldY
            };
        };
    }

    // ── Per-frame updates ────────────────────────────────────────────────────

    /// <summary>
    /// Ticks severed limb blood drain, updates pool sizes, and adjusts particle emitter rates.
    /// </summary>
    internal void TickLimbBloodDrain(float deltaTime, Vector2 renderOrigin)
    {
        var drainResults = _limbDrainService.Update(deltaTime);
        BloodPoolManager.Update(drainResults);

        var tileSize = _getTileSize();
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;

        foreach (var kv in _bloodDripEmitters)
        {
            var entry = kv.Value;
            if (entry.Emitter.Entity is not null)
            {
                entry.Emitter.Entity.Position = DungeonTileScreenMath.WorldTileToScreenPixel(
                    entry.WorldX, entry.WorldY, seg.SegX, seg.SegY, segSize, tileSize, renderOrigin);
            }
        }

        foreach (var result in drainResults)
        {
            if (!_bloodDripEmitters.TryGetValue(result.LimbObjectId, out var entry))
                continue;

            var currentFlowRate = result.LitresLostThisTick / Math.Max(deltaTime, 0.0001f);
            BloodDripEmitterFactory.UpdateDrainRate(entry.Config, currentFlowRate);

            if (result.RemainingRatio <= 0.0)
            {
                entry.Emitter.PauseEmission();
                entry.Emitter.OnAllParticlesExpired += e =>
                {
                    e.Entity?.Destroy();
                };
                _bloodDripEmitters.Remove(result.LimbObjectId);
            }
        }
    }

    /// <summary>
    /// Renders severed-limb floor drips in the dungeon pass (same camera as wound drips).
    /// </summary>
    internal void RenderLimbDripsBelowSpritePass(Nez.Batcher batcher, Nez.Camera camera)
    {
        if (_bloodDripEmitters.Count == 0)
            return;

        var emitters = new List<Nez.Particles.ParticleEmitter>(_bloodDripEmitters.Count);
        foreach (var kv in _bloodDripEmitters)
            emitters.Add(kv.Value.Emitter);

        BloodDripParticlePass.Render(emitters, batcher, camera);
    }

    /// <summary>
    /// Updates wound-based drip emitters for all bleeding creatures (monsters + player).
    /// </summary>
    internal void TickCreatureDrips(float deltaTime, Vector2 renderOrigin)
    {
        if (_monsterService is null) return;

        var tileSize = _getTileSize();
        var snapshots = new List<CreatureBleedSnapshot>(_monsterService.BleedSnapshots);
        if (_playerBleedSnapshot.HasValue)
            snapshots.Add(_playerBleedSnapshot.Value);

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        Func<float, float, Vector2> worldToScreen = (wx, wy) =>
            DungeonTileScreenMath.WorldTileToScreenPixel(
                wx, wy, seg.SegX, seg.SegY, segSize, tileSize, renderOrigin);

        CreatureDripManager.Update(
            snapshots, deltaTime,
            worldToScreen,
            (creatureId, partType, sideIndex, anchorPoint) =>
            {
                if (TileRenderer is null)
                    return null;
                return TileRenderer.TryGetCreaturePartScreenAnchor(
                    creatureId, partType, sideIndex, anchorPoint, worldToScreen, out var screenPos)
                    ? screenPos
                    : null;
            },
            name => _createEntity(name),
            BloodPoolManager);
    }

    /// <summary>
    /// Consumes pending hit burst requests and spawns one-shot particle burst emitter entities.
    /// </summary>
    internal void ConsumeHitBursts(Vector2 renderOrigin)
    {
        if (_monsterService is null) return;

        var tileSize = _getTileSize();
        var bursts = _monsterService.PendingHitBursts;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        for (var i = 0; i < bursts.Count; i++)
        {
            var burst = bursts[i];
            var (emitter, _) = BloodHitBurstFactory.Create(
                burst.BloodColorPacked, burst.DamageRatio, burst.WoundType);

            var screen = DungeonTileScreenMath.WorldTileToScreenPixel(
                burst.WorldX, burst.WorldY, seg.SegX, seg.SegY, segSize, tileSize, renderOrigin);

            var entity = _createEntity($"blood-burst-{i}");
            entity.Position = screen;
            entity.AddComponent(emitter);
            emitter.RenderLayer = _particleRenderLayer;
            emitter.Play();

            emitter.OnAllParticlesExpired += e => e.Entity?.Destroy();
        }

        _monsterService.ClearPendingHitBursts();
    }

    /// <summary>
    /// Per-frame wound bleed drain and optional blood trail.
    /// </summary>
    /// <returns><see langword="true"/> when death was handled and the caller should stop its monster update path.</returns>
    internal bool TickPlayerBleed(float deltaTime, float playerAbsX, float playerAbsY, int depthLevel, int currentDungeonIndex)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.IsDead || !character.IsActive || character.BodyParts.Count == 0)
            return false;

        var bleedResult = _playerBleedService.Update(character, deltaTime);
        if (bleedResult.DeathOccurred)
        {
            if (_arenaInterceptDeath())
                return true;

            _ = _characterService.SaveCurrentCharacterAsync();
            _characterService.SetCurrentCharacterLocal(null);
            _navigateToGameOver();
            return true;
        }

        _playerBleedSnapshot = null;
        var playerBleedRate = character.TotalBleedRate;
        if (playerBleedRate > 0.0)
        {
            var totalCuts = 0;
            var totalDeep = 0;
            var hasSeveredStump = false;
            var partBleeds = new List<CreatureBodyPartBleedSnapshot>();
            foreach (var part in character.BodyParts)
            {
                totalCuts += part.CutCount;
                totalDeep += part.DeepWoundCount;
                if (part.IsSevered) hasSeveredStump = true;

                var partBleedRate = part.ActiveBleedRate;
                if (partBleedRate <= 0.0)
                    continue;

                var sourcePart = ResolveBleedSourcePart(character.BodyParts, part);
                partBleeds.Add(new CreatureBodyPartBleedSnapshot(
                    part.ComponentId,
                    part.PartType,
                    part.SideIndex,
                    sourcePart.PartType,
                    sourcePart.SideIndex,
                    playerAbsX,
                    playerAbsY,
                    partBleedRate,
                    part.CutCount,
                    part.DeepWoundCount,
                    part.IsSevered));
            }

            _playerBleedSnapshot = new CreatureBleedSnapshot(
                character.Id, playerAbsX, playerAbsY,
                depthLevel, currentDungeonIndex,
                playerBleedRate, totalCuts, totalDeep, hasSeveredStump,
                character.Blood.BloodColorPacked, partBleeds);
        }

        return false;
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private static BodyPartComponent ResolveBleedSourcePart(
        IReadOnlyList<BodyPartComponent> allParts,
        BodyPartComponent bleedingPart)
    {
        if (!bleedingPart.IsSevered)
            return bleedingPart;

        var parentType = BodyPartHierarchyRules.GetParentType(bleedingPart.PartType);
        while (parentType.HasValue)
        {
            for (var i = 0; i < allParts.Count; i++)
            {
                var candidate = allParts[i];
                if (candidate.IsOrgan)
                    continue;
                if (candidate.SideIndex == bleedingPart.SideIndex
                    && candidate.PartType == parentType.Value
                    && !candidate.IsSevered)
                {
                    return candidate;
                }
            }

            parentType = BodyPartHierarchyRules.GetParentType(parentType.Value);
        }

        return bleedingPart;
    }
}
