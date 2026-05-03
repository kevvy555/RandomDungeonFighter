using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Monster update and spawning
    // -----------------------------------------------------------------------

    /// <summary>
    /// Spawns monsters for the current depth level (once) and ticks the monster AI.
    /// Applies attack damage from monsters to the player character and checks for death.
    /// </summary>
    private void UpdateMonsters(float deltaTime)
    {
        if (_monsterService is null) return;

        // Arena mode: simplified monster update without dig state / dungeon layout
        if (IsArenaMode)
        {
            UpdateMonstersArena(deltaTime);
            return;
        }

        var digState = _sessionController.CurrentDigState;
        if (digState is null) return;

        var layout = digState.DungeonLayout;
        if (layout is null) return;

        // Compute player's absolute tile position for AI and level resolution
        var seg = _world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = seg.SegX * segSize + _world.Player.X;
        var playerAbsY = seg.SegY * segSize + _world.Player.Y;
        var playerAbsZ = (long)System.Math.Round(_sessionController.ZSlice * segSize);

        // Resolve the player's Z position to the nearest dungeon level info (index + dungeon)
        var levelInfo = layout.ResolveLevelInfo(playerAbsZ);
        if (levelInfo is null) return;
        var depthLevel = levelInfo.Value.Index;
        var currentDungeonIndex = levelInfo.Value.DungeonIndex;

        // Phase 14: Activate the objective for the entered dungeon (per-dungeon)
        var session = _sessionController.Session;
        DungeonScenario? activeScenario = null;
        if (currentDungeonIndex >= 0
            && session.DungeonScenarios.TryGetValue(currentDungeonIndex, out activeScenario))
        {
            if (_activeDungeonIndex != currentDungeonIndex)
            {
                _activeDungeonIndex = currentDungeonIndex;
                activeScenario.Objective.Activate();
                if (!_enteredDungeonIndices.Contains(currentDungeonIndex))
                    _enteredDungeonIndices.Add(currentDungeonIndex);
            }
        }

        // Wire entity collision callback for player–monster, player–corpse, and player–door-panel
        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        var segOffsetX = (float)(seg.SegX * segSize);
        var segOffsetY = (float)(seg.SegY * segSize);
        var doorInstances = digState?.Doors.AllDoors;
        _world.EntityCollisionCallback = _monsterService.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, segOffsetX, segOffsetY,
            doorInstances, playerAbsZ,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: currentDungeonIndex);

        // Spawn monsters for this depth level if we haven't already
        if (!_monstersSpawnedForLevel || depthLevel != _lastSpawnedDepthLevel || currentDungeonIndex != _lastSpawnedDungeonIndex)
        {
            _monstersSpawnedForLevel = true;
            _lastSpawnedDepthLevel = depthLevel;
            _lastSpawnedDungeonIndex = currentDungeonIndex;

            // Try restoring previously saved monsters; only spawn fresh ones
            // if nothing was restored (first visit to this level).
            if (!_monsterService.RestoreFromDigState(digState))
            {
                // Determine boss room exclusion for this level
                int? excludeRoomId = null;
                if (activeScenario is not null)
                {
                    foreach (var kvp in activeScenario.RoomRoles)
                    {
                        if (kvp.Value == RoomType.Boss)
                        {
                            // Only exclude if the boss room is on this level
                            foreach (var room in layout.Rooms)
                            {
                                if (room.Id == kvp.Key && room.LevelIndex == depthLevel)
                                {
                                    excludeRoomId = kvp.Key;
                                    break;
                                }
                            }
                            break;
                        }
                    }
                }

                _monsterService.SpawnForLevel(layout.Rooms, layout.Corridors, depthLevel, excludeRoomId);

                // Create key items for locked doors on this level (spec 1.4).
                if (_definitionStore is not null)
                    _monsterService.SpawnKeysForLevel(digState, layout, depthLevel, _characterService.ItemStorage);
            }

            // Phase 15: Spawn boss if this level contains the boss room for the active scenario
            if (activeScenario is not null && !activeScenario.BossSpawned && !activeScenario.IsCompleted)
            {
                foreach (var kvp in activeScenario.RoomRoles)
                {
                    if (kvp.Value != RoomType.Boss) continue;
                    var bossRoomId = kvp.Key;
                    SphereDungeonLayout.RoomInfo? bossRoom = null;
                    foreach (var room in layout.Rooms)
                    {
                        if (room.Id == bossRoomId && room.LevelIndex == depthLevel)
                        {
                            bossRoom = room;
                            break;
                        }
                    }
                    if (bossRoom is not null)
                    {
                        var boss = _monsterService.SpawnBossForScenario(activeScenario, bossRoom.Value, depthLevel);
                        _monsterRenderer?.EnsureSpeciesLoaded(boss.SpeciesId, boss.SpritePrefix, boss.DeadSpritePath, TryLoadTexture);
                    }
                    break;
                }
            }

            // Ensure all species have their sprites loaded
            if (_monsterRenderer is not null)
            {
                foreach (var m in _monsterService.Monsters)
                {
                    _monsterRenderer.EnsureSpeciesLoaded(m.SpeciesId, m.SpritePrefix, m.DeadSpritePath, TryLoadTexture);
                }
            }
        }

        // Tick monster AI
        var playerDex = _characterService.GetCurrentCharacter()?.Dexterity ?? 10.0;
        var (playerHw, playerHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player);
        var attackers = _monsterService.Update(
            (float)playerAbsX, (float)playerAbsY, depthLevel,
            deltaTime,
            digState.Geometry,
            playerAbsZ,
            playerHw, playerHd, _sessionController.FacingAngle, playerStrength: playerStrength,
            playerDexterity: playerDex,
            doors: digState.Doors,
            digState: digState,
            playerDungeonIndex: currentDungeonIndex);

        // Apply attack damage to player
        var dungeonCtx = new PlayerContext(
            (float)playerAbsX, (float)playerAbsY, playerAbsZ,
            depthLevel, currentDungeonIndex,
            seg.SegX * segSize, seg.SegY * segSize,
            digState.Geometry, digState.Doors, digState);
        ApplyMonsterAttacksToPlayer(attackers, dungeonCtx);
        ProcessMonsterMeleeRunners(dungeonCtx);

        if (TickPlayerBleed(deltaTime, (float)playerAbsX, (float)playerAbsY, depthLevel, currentDungeonIndex))
            return;

        // Update monster renderer animations
        _monsterRenderer?.Update(deltaTime, _monsterService.Monsters);

        // Tick down per-monster swing timers (motion runners sync SwingTimer themselves)
        foreach (var m in _monsterService.Monsters)
        {
            if (m.ActiveMeleeAttack is not null)
                continue;
            if (m.SwingTimer > 0f)
            {
                m.SwingTimer -= deltaTime;
                if (m.SwingTimer < 0f)
                    m.SwingTimer = 0f;
            }
        }

        // Monster footstep sounds
        if (_soundService is not null)
        {
            foreach (var m in _monsterService.Monsters)
            {
                if (m.State != MonsterState.Alive) continue;
                if (m.DepthLevel != depthLevel || m.DungeonIndex != currentDungeonIndex) continue;

                if (m.FootstepAccum >= FootstepDistanceThreshold)
                {
                    m.FootstepAccum -= FootstepDistanceThreshold;
                    _soundService.PlayAt(GameSoundId.MonsterFootstep, m.X, m.Y);
                }
            }
        }
    }
}
