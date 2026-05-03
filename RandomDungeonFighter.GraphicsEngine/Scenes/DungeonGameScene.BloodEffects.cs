using Microsoft.Xna.Framework;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Blood, wounds, particles, and visual feedback
    // -----------------------------------------------------------------------

    /// <summary>
    /// Ticks severed limb blood drain, updates pool sizes, and adjusts particle emitter rates.
    /// </summary>
    private void TickLimbBloodDrain(float deltaTime)
    {
        var drainResults = _limbDrainService.Update(deltaTime);
        _bloodPoolMgr.Update(drainResults);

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
    /// Updates wound-based drip emitters for all bleeding creatures (monsters + player).
    /// Combines <see cref="MonsterService.BleedSnapshots"/> with the player snapshot
    /// built during <see cref="TickPlayerBleed"/>. Called from <see cref="RenderDungeon"/>
    /// after the follow camera and draw origin are computed so screen positions match the frame draw.
    /// </summary>
    private void TickCreatureDrips(float deltaTime, Vector2 renderOrigin)
    {
        if (_monsterService is null) return;

        var snapshots = new List<CreatureBleedSnapshot>(_monsterService.BleedSnapshots);
        if (_playerBleedSnapshot.HasValue)
            snapshots.Add(_playerBleedSnapshot.Value);

        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        Func<float, float, Vector2> worldToScreen = (wx, wy) =>
            DungeonTileScreenMath.WorldTileToScreenPixel(
                wx, wy, seg.SegX, seg.SegY, segSize, _tileSize, renderOrigin);

        _creatureDripMgr.Update(
            snapshots, deltaTime,
            worldToScreen,
            (creatureId, partType, sideIndex, anchorPoint) =>
            {
                if (_tileRenderer is null)
                    return null;
                return _tileRenderer.TryGetCreaturePartScreenAnchor(
                    creatureId, partType, sideIndex, anchorPoint, worldToScreen, out var screenPos)
                    ? screenPos
                    : null;
            },
            name => CreateEntity(name),
            _bloodPoolMgr);
    }

    /// <summary>
    /// Consumes pending hit burst requests from <see cref="MonsterService"/> and spawns
    /// one-shot particle burst emitter entities for each. Entities self-destroy on completion.
    /// </summary>
    private void ConsumeHitBursts(Vector2 renderOrigin)
    {
        if (_monsterService is null) return;

        var bursts = _monsterService.PendingHitBursts;
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        for (var i = 0; i < bursts.Count; i++)
        {
            var burst = bursts[i];
            var (emitter, _) = BloodHitBurstFactory.Create(
                burst.BloodColorPacked, burst.DamageRatio, burst.WoundType);

            var screen = DungeonTileScreenMath.WorldTileToScreenPixel(
                burst.WorldX, burst.WorldY, seg.SegX, seg.SegY, segSize, _tileSize, renderOrigin);

            var entity = CreateEntity($"blood-burst-{i}");
            entity.Position = screen;
            entity.AddComponent(emitter);
            emitter.RenderLayer = ParticleRenderLayer;
            emitter.Play();

            emitter.OnAllParticlesExpired += e => e.Entity?.Destroy();
        }

        _monsterService.ClearPendingHitBursts();
    }

    /// <summary>
    /// Arena-only particle pipeline probe. Spawns a short wound-drip emitter at the mouse
    /// cursor so blood drip rendering can be verified independently from combat/wound state.
    /// </summary>
    private void SpawnArenaParticleProbe(int mouseX, int mouseY)
    {
        const uint testBloodPacked = 0xA81818FF;
        var (emitter, config) = BloodDripEmitterFactory.CreateForWounds(
            testBloodPacked,
            flowDirX: 0f,
            flowDirY: 1f,
            bleedRateLitresPerSec: 0.12,
            cutCount: 4,
            deepWoundCount: 3);
        // Make the probe finite so repeated clicks don't leave always-on emitters.
        config.Duration = 0.45f;
        var entity = CreateEntity($"arena-particle-probe-{Guid.NewGuid():N}");
        entity.Position = new Vector2(mouseX, mouseY);
        entity.AddComponent(emitter);
        emitter.RenderLayer = ParticleRenderLayer;
        emitter.Play();
        emitter.OnAllParticlesExpired += e => e.Entity?.Destroy();
    }

    /// <summary>
    /// Per-frame wound bleed drain and optional blood trail (shared by dungeon and arena combat).
    /// </summary>
    /// <returns><see langword="true"/> when death was handled and the caller should stop its monster update path.</returns>
    private bool TickPlayerBleed(float deltaTime, float playerAbsX, float playerAbsY, int depthLevel, int currentDungeonIndex)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.IsDead || !character.IsActive || character.BodyParts.Count == 0)
            return false;

        var bleedResult = _playerBleedService.Update(character, deltaTime);
        if (bleedResult.DeathOccurred)
        {
            if (ArenaInterceptDeath())
                return true;

            _ = _characterService.SaveCurrentCharacterAsync();
            _characterService.SetCurrentCharacterLocal(null);
            Core.Scene = new GameOverScene(_backToDungeonGen);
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
