using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Dto;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Arena-specific partial — adds <see cref="IsArenaMode"/> flag,
/// combat logging, temp character management, fight-again overlay,
/// and death interception.
/// </summary>
public sealed partial class DungeonGameScene
{
    // ── Arena state ──────────────────────────────────────────────────
    /// <summary>True when the scene is running in arena test mode.</summary>
    internal bool IsArenaMode { get; private set; }

    /// <summary>Arena configuration (null outside arena mode).</summary>
    private ArenaConfig? _arenaConfig;

    /// <summary>Combat logger capturing every hit for JSON export.</summary>
    private CombatLogger? _combatLogger;

    /// <summary>Temp character created for the arena (not persisted).</summary>
    private Character? _arenaCharacter;

    /// <summary>Monsters created for the arena fight.</summary>
    private List<MonsterInstance>? _arenaMonsters;

    /// <summary>Character that was current before this arena session (restored when leaving to main menu).</summary>
    private Character? _characterBeforeArenaSession;

    /// <summary>True when the fight uses a roster character instead of a temporary arena fighter.</summary>
    private bool _arenaUsesRosterCharacter;

    /// <summary>Pre-arena <see cref="CharacterDto"/> when using a roster (for persistence without saving test loadout items).</summary>
    private CharacterDto? _arenaRosterPreLoadoutDto;

    /// <summary>Action to return to the arena setup scene for reconfiguration.</summary>
    private Action? _onReturnToArenaSetup;

    /// <summary>True when the fight-again overlay is visible (player died or all monsters dead).</summary>
    private bool _arenaOverlayVisible;

    /// <summary>The fight outcome string for the log.</summary>
    private string _arenaOutcome = string.Empty;

    // ── Arena factory ───────────────────────────────────────────────

    /// <summary>
    /// Creates a <see cref="DungeonGameScene"/> configured for arena mode.
    /// Builds the session, temp character, and monsters from the <paramref name="config"/>,
    /// then sets everything up so the standard DungeonGameScene code runs without changes.
    /// </summary>
    public static DungeonGameScene CreateForArena(
        ArenaConfig config,
        CharacterService characterService,
        IDefinitionStore definitionStore,
        IDerivedStatsService? derivedStatsService,
        GameSettings? audioSettings,
        Action onReturnToSetup,
        Action onBackToMenu,
        Character? characterBeforeArenaSession)
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var equipService = new CoreGameEngine.Physical.Equipment.EquipService();
        var factory = new ArenaCharacterFactory(speciesStore, definitionStore, characterService.ItemStorage, equipService);

        Character arenaChar;
        EntityId sessionCharacterId;
        CharacterDto? rosterPreLoadoutDto = null;

        if (config.PlayerRosterCharacterId is { } rosterId)
        {
            var current = characterService.GetCurrentCharacter();
            if (current is null || current.Id != rosterId)
                throw new InvalidOperationException("Roster arena requires current character to match PlayerRosterCharacterId before CreateForArena.");

            sessionCharacterId = rosterId;
            ArenaSessionBuilder.Build(config, sessionCharacterId);
            arenaChar = current;
            rosterPreLoadoutDto = arenaChar.ToDto();
            factory.ApplyRosterPlayerArenaLoadout(arenaChar, config);
        }
        else
        {
            sessionCharacterId = EntityId.New();
            ArenaSessionBuilder.Build(config, sessionCharacterId);
            arenaChar = factory.CreatePlayer(config, sessionCharacterId);
            characterService.SetCurrentCharacterLocal(arenaChar);
        }

        var (centerX, centerY) = ArenaSessionBuilder.GetRoomCenter(config.RoomSize);
        var roomRadius = ArenaSessionBuilder.GetRoomRadius(config.RoomSize);
        var monsters = factory.CreateMonsters(config, centerX, centerY, roomRadius);

        var usesRoster = config.PlayerRosterCharacterId.HasValue;

        var wrappedBack = () =>
        {
            characterService.SetCurrentCharacterLocal(characterBeforeArenaSession);
            onBackToMenu();
        };
        var wrappedSetup = () =>
        {
            if (!usesRoster)
                characterService.SetCurrentCharacterLocal(characterBeforeArenaSession);
            onReturnToSetup();
        };

        var scene = new DungeonGameScene(
            characterService,
            new CoreGameEngine.Networking.MultiplayerManager(),
            wrappedBack,
            definitionStore,
            derivedStatsService,
            audioSettings: audioSettings);

        scene.IsArenaMode = true;
        scene._arenaConfig = config;
        scene._arenaCharacter = arenaChar;
        scene._arenaMonsters = monsters;
        scene._characterBeforeArenaSession = characterBeforeArenaSession;
        scene._arenaUsesRosterCharacter = usesRoster;
        scene._arenaRosterPreLoadoutDto = rosterPreLoadoutDto;
        scene._onReturnToArenaSetup = wrappedSetup;

        return scene;
    }

    // ── Arena lifecycle helpers ──────────────────────────────────────

    /// <summary>
    /// Called from <c>OnStart</c> after standard HUD setup to inject arena monsters
    /// and start the combat logger.
    /// </summary>
    private void ArenaOnStart()
    {
        if (!IsArenaMode || _arenaConfig is null)
            return;

        // Inject pre-built monsters into the monster service
        if (_monsterService is not null && _arenaMonsters is not null)
        {
            foreach (var monster in _arenaMonsters)
            {
                monster.EverActivated = true;
                monster.Tier = SimulationTier.Full;
            }
            _monsterService.LoadMonsters(_arenaMonsters);
        }

        // Start combat logger
        if (_combatService is not null)
        {
            _combatLogger = new CombatLogger(_combatService);
            _combatLogger.Start();
        }

        // Disable debug overlays for clean arena view
        _showCellDebug = false;

        // Override the back button for arena mode
        if (_backButton is not null)
        {
            _backButton.SetText("Back to Setup");
        }

        // Add "Quit Fight" on the bottom-right HUD row, to the left of Back to Setup.
        if (_hudStage is not null && !_arenaQuitFightButtonAdded && _bottomRightHud is not null && _backButton is not null)
        {
            _arenaQuitFightButtonAdded = true;
            _backButton.Remove();

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            if (_forgeAtlas is not null)
                CustomSkinHelper.ConfigureDefaultAtlasButtonStyle(skin, _forgeAtlas);
            var btnStyle = skin.Get<TextButtonStyle>().Clone();
            btnStyle.Font = GetDefaultFont(1);

            var quitBtn = new AtlasTextButton("Quit Fight", btnStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            quitBtn.SetTextPadding(12f, 4f);
            quitBtn.OnClicked += _ =>
            {
                if (!_arenaOverlayVisible)
                {
                    _arenaOutcome = "ABANDONED";
                    ShowArenaOverlay();
                }
            };

            _bottomRightHud.Add(quitBtn).SetMinWidth(180).SetMinHeight(40);
            _bottomRightHud.Add(_backButton).SetMinWidth(180).SetMinHeight(40).SetPadLeft(12);
        }
    }

    /// <summary>
    /// Called each frame from <c>Update</c> to check for arena fight end conditions.
    /// </summary>
    private void ArenaCheckFightEnd()
    {
        if (!IsArenaMode || _arenaOverlayVisible)
            return;

        // Check if player died
        var character = _characterService.GetCurrentCharacter();
        if (character is not null && (character.IsDead || character.Health <= 0f))
        {
            _arenaOutcome = "DEFEAT";
            ShowArenaOverlay();
            return;
        }

        // Check if all monsters are dead (0 monsters = solo test; no auto-victory)
        if (_monsterService is not null && _arenaMonsters is not null && _arenaMonsters.Count > 0)
        {
            bool allDead = true;
            foreach (var monster in _arenaMonsters)
            {
                if (monster.State != MonsterState.Dead && !monster.IsDead)
                {
                    allDead = false;
                    break;
                }
            }

            if (allDead)
            {
                _arenaOutcome = "VICTORY";
                ShowArenaOverlay();
            }
        }
    }

    /// <summary>
    /// Returns true if the arena intercepted the player death (preventing GameOverScene).
    /// </summary>
    private bool ArenaInterceptDeath()
    {
        if (!IsArenaMode) return false;

        _arenaOutcome = "DEFEAT";
        ShowArenaOverlay();
        return true;
    }

    /// <summary>
    /// Shows the fight result overlay with Fight Again / Back buttons.
    /// </summary>
    private void ShowArenaOverlay()
    {
        if (_arenaOverlayVisible) return;
        _arenaOverlayVisible = true;

        // Stop combat logger
        _combatLogger?.Stop();

        // Export combat log
        if (_combatLogger is not null && _arenaConfig is not null)
        {
            try
            {
                var dir = CombatLogger.DefaultOutputDirectory;
                var fileName = CombatLogger.GenerateFileName(_arenaConfig.Seed);
                var path = System.IO.Path.Combine(dir, fileName);
                _combatLogger.ExportJson(_arenaConfig, _arenaOutcome, path);
                CoreGameEngine.Debugging.DebugLog.Log($"[Arena] Combat log exported: {path}");
            }
            catch (Exception ex)
            {
                CoreGameEngine.Debugging.DebugLog.Log($"[Arena] Failed to export log: {ex.Message}",
                    CoreGameEngine.Debugging.DebugLogSeverity.Warning);
            }
        }

        if (_arenaUsesRosterCharacter && (_arenaOutcome == "VICTORY" || _arenaOutcome == "DEFEAT"))
            Core.StartCoroutine(PersistRosterCharacterAfterArenaFightCoroutine());

        // Build overlay UI
        if (_hudStage is null) return;

        var overlay = new Table();
        overlay.SetFillParent(true);
        overlay.Center();
        overlay.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));

        var resultLabel = new Label(_arenaOutcome, _fontMedStyle);
        var resultColor = _arenaOutcome switch
        {
            "VICTORY" => Color.Gold,
            "ABANDONED" => Color.LightGray,
            _ => Color.OrangeRed
        };
        resultLabel.SetColor(resultColor);
        resultLabel.SetFontScale(2f);
        overlay.Add(resultLabel).Center();
        overlay.Row().SetPadTop(8);

        // Stats line
        var statsText = $"Hits: {_combatLogger?.EntryCount ?? 0}  |  Duration: {_combatLogger?.ElapsedSeconds ?? 0:F1}s";
        var statsLabel = new Label(statsText, _fontSmallStyle);
        statsLabel.SetColor(Color.LightGray);
        overlay.Add(statsLabel).Center();
        overlay.Row().SetPadTop(20);

        // Buttons
        var buttonRow = new Table();

        if (_forgeAtlas is not null)
        {
            var skin = CustomSkinHelper.CreateGameSkin(Content);
            CustomSkinHelper.ConfigureDefaultAtlasButtonStyle(skin, _forgeAtlas);
            var btnStyle = skin.Get<TextButtonStyle>().Clone();
            btnStyle.Font = GetDefaultFont(1);

            var fightAgainBtn = new AtlasTextButton("Fight Again", btnStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            fightAgainBtn.SetTextPadding(12f, 4f);
            fightAgainBtn.OnClicked += _ =>
            {
                // Advance seed if Increment mode
                if (_arenaConfig is not null && _arenaConfig.SeedMode == ArenaSeedMode.Increment)
                    _arenaConfig = _arenaConfig with { Seed = _arenaConfig.Seed + 1 };

                // Relaunch — the wrapped callback restores character
                _onReturnToArenaSetup?.Invoke();
            };
            buttonRow.Add(fightAgainBtn).SetMinWidth(250).SetPadRight(20);

            var backBtn = new AtlasTextButton("Back to Setup", btnStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            backBtn.SetTextPadding(12f, 4f);
            backBtn.OnClicked += _ =>
            {
                _onReturnToArenaSetup?.Invoke();
            };
            buttonRow.Add(backBtn).SetMinWidth(250).SetPadRight(20);

            var menuBtn = new AtlasTextButton("Main Menu", btnStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            menuBtn.SetTextPadding(12f, 4f);
            menuBtn.OnClicked += _ =>
            {
                _backToDungeonGen();
            };
            buttonRow.Add(menuBtn).SetMinWidth(200);
        }

        overlay.Add(buttonRow).Center();
        _hudStage.AddElement(overlay);
    }

    /// <summary>
    /// Restores the original character and cleans up arena state.
    /// </summary>
    private void RestoreCharacterAndExit()
    {
        if (_characterBeforeArenaSession is not null)
            _characterService.SetCurrentCharacterLocal(_characterBeforeArenaSession);

        _combatLogger?.Stop();
        _arenaOverlayVisible = false;
    }

    private IEnumerator PersistRosterCharacterAfterArenaFightCoroutine()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            yield break;

        if (_arenaRosterPreLoadoutDto is { } preDto)
        {
            character = ArenaRosterPostFightMerge.RestoreSnapshotThenMergeCombatState(
                preDto,
                character,
                _characterService.ItemStorage,
                _definitionStore);
            _characterService.SetCurrentCharacterLocal(character);
        }

        PostCombatRosterNormalization.Apply(character);

        var saveTask = _characterService.SaveCurrentCharacterAsync();
        while (!saveTask.IsCompleted)
            yield return null;

        if (saveTask.IsFaulted)
        {
            CoreGameEngine.Debugging.DebugLog.Log(
                $"[Arena] Failed to save roster character: {saveTask.Exception?.GetBaseException().Message}",
                CoreGameEngine.Debugging.DebugLogSeverity.Warning);
            yield break;
        }

        _characterService.ItemStorage.FlushToDisk();
        _characterService.SetCurrentCharacter(character);
    }

    // ── Arena monster update (simplified, no dig state) ─────────────

    /// <summary>Lazily created geometry for the arena room — floor tiles are marked as dug.</summary>
    private CoreGameEngine.Spatial.VoxelGeometryState? _arenaGeometry;

    /// <summary>
    /// Simplified monster update for arena mode.
    /// Uses a flat VoxelGeometryState matching the arena room and no dungeon features.
    /// </summary>
    private void UpdateMonstersArena(float deltaTime)
    {
        if (_monsterService is null || _arenaConfig is null) return;

        // Lazily build a VoxelGeometryState for the arena room
        if (_arenaGeometry is null)
        {
            _arenaGeometry = new CoreGameEngine.Spatial.VoxelGeometryState();
            var size = _arenaConfig.RoomSize;
            for (int y = 1; y < size - 1; y++)
            for (int x = 1; x < size - 1; x++)
                _arenaGeometry.SetDug(x, y, 0);
        }

        var playerAbsX = _world.Player.X;
        var playerAbsY = _world.Player.Y;
        const int depthLevel = 0;
        const long absZ = 0;

        // Ensure monster sprites are loaded
        if (_monsterRenderer is not null)
        {
            foreach (var m in _monsterService.Monsters)
            {
                _monsterRenderer.EnsureSpeciesLoaded(m.SpeciesId, m.SpritePrefix, m.DeadSpritePath, TryLoadTexture);
            }
        }

        // Wire entity collision callback
        var playerStrength = _characterService.GetCurrentCharacter()?.Strength ?? 10.0;
        _world.EntityCollisionCallback = _monsterService.CreatePlayerCollisionResolver(
            playerStrength, depthLevel, 0f, 0f,
            getPlayerTileHalfExtents: () => TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player),
            getPlayerAngleRad: () => _sessionController.FacingAngle,
            playerDungeonIndex: 0);

        // Tick monster AI using the arena geometry
        var playerDex = _characterService.GetCurrentCharacter()?.Dexterity ?? 10.0;
        var (playerHw, playerHd) = TorsoCollisionBounds.GetHalfExtentsOrFallback(_world.Player);
        var attackers = _monsterService.Update(
            (float)playerAbsX, (float)playerAbsY, depthLevel,
            deltaTime,
            _arenaGeometry,
            absZ,
            playerHw, playerHd, _sessionController.FacingAngle, playerStrength: playerStrength,
            playerDexterity: playerDex);

        // Apply attack damage to player via shared logic; intercept death for arena overlay
        ApplyMonsterAttacksToPlayer(attackers, GetArenaContext());
        ProcessMonsterMeleeRunners(GetArenaContext(), ArenaInterceptDeath);

        if (TickPlayerBleed(deltaTime, (float)playerAbsX, (float)playerAbsY, depthLevel, currentDungeonIndex: 0))
            return;

        // Update monster renderer animations
        _monsterRenderer?.Update(deltaTime, _monsterService.Monsters);

        // Tick down per-monster swing timers (mirrors DungeonGameScene main update)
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
    }

    // ── Arena player attacks ────────────────────────────────────────
    // TryPlayerAttackMonster and TryPlayerAttackCorpse are handled by the shared
    // TryPlayerAttackMonsterCore / TryPlayerAttackCorpseCore methods in DungeonGameScene.cs
    // via GetArenaContext(). No arena-specific overrides needed.
}
