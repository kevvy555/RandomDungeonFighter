using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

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

    /// <summary>Action to return to the arena setup scene for reconfiguration.</summary>
    private Action? _onReturnToArenaSetup;

    /// <summary>True when the fight-again overlay is visible (player died or all monsters dead).</summary>
    private bool _arenaOverlayVisible;

    /// <summary>The fight outcome string for the log.</summary>
    private string _arenaOutcome = string.Empty;
    private bool _persistArenaCharacterAfterResolution;

    // ── Arena lifecycle helpers ──────────────────────────────────────

    /// <summary>
    /// Called from <c>OnStart</c> after standard HUD setup to inject arena monsters
    /// and start the combat logger.
    /// </summary>
    private void ArenaOnStart()
    {
        if (!IsArenaMode || _arenaConfig is null)
            return;

        // Start combat logger
        if (_combatPipeline is not null)
        {
            _combatLogger = new CombatLogger(_combatPipeline.CombatService);
            _combatLogger.Start();
        }

        // Disable debug overlays for clean arena view
        _hud.ShowCellDebug = false;

        // Override the back button for arena mode
        if (_hud.BackButton is not null)
        {
            _hud.BackButton.SetText("Back to Setup");
        }

        // Add "Quit Fight" on the bottom-right HUD row, to the left of Back to Setup.
        if (_hud.HudStage is not null && !_hud.ArenaQuitFightButtonAdded && _hud.BottomRightHud is not null && _hud.BackButton is not null)
        {
            _hud.ArenaQuitFightButtonAdded = true;
            _hud.BackButton.Remove();

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            if (_hud.ForgeAtlas is not null)
                CustomSkinHelper.ConfigureDefaultAtlasButtonStyle(skin, _hud.ForgeAtlas);
            var btnStyle = skin.Get<TextButtonStyle>().Clone();
            btnStyle.Font = GetDefaultFont(1);

            var quitBtn = new AtlasTextButton("Quit Fight", btnStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            quitBtn.SetTextPadding(12f, 4f);
            quitBtn.OnClicked += _ =>
            {
                if (!_arenaOverlayVisible)
                {
                    HandleRunEnd(RunEndTrigger.FightAbandoned);
                }
            };

            _hud.BottomRightHud.Add(quitBtn).SetMinWidth(180).SetMinHeight(40);
            _hud.BottomRightHud.Add(_hud.BackButton).SetMinWidth(180).SetMinHeight(40).SetPadLeft(12);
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
            HandleRunEnd(RunEndTrigger.PlayerDefeated);
            return;
        }

        // Check if all monsters are dead (0 monsters = solo test; no auto-victory)
        if (_monsterService is not null && _monsterService.Monsters.Count > 0)
        {
            bool allDead = true;
            foreach (var monster in _monsterService.Monsters)
            {
                if (monster.State != MonsterState.Dead && !monster.IsDead)
                {
                    allDead = false;
                    break;
                }
            }

            if (allDead)
            {
                HandleRunEnd(RunEndTrigger.AllMonstersDefeated);
            }
        }
    }

    /// <summary>
    /// Returns true if the arena intercepted the player death (preventing GameOverScene).
    /// </summary>
    private bool ArenaInterceptDeath()
    {
        return HandleRunEnd(RunEndTrigger.PlayerDefeated);
    }

    private bool HandleRunEnd(RunEndTrigger trigger)
    {
        var decision = _runEndPolicy.Resolve(trigger);
        if (!decision.InterceptDefaultFlow)
            return false;

        if (!string.IsNullOrWhiteSpace(decision.OutcomeCode))
            _arenaOutcome = decision.OutcomeCode;

        if (decision.ShowArenaOverlay)
        {
            _persistArenaCharacterAfterResolution = decision.PersistCurrentCharacter;
            ShowArenaOverlay();
        }

        if (decision.NavigateToGameOver)
        {
            if (decision.PersistCurrentCharacter)
                _ = _characterService.SaveCurrentCharacterAsync();
            _characterService.SetCurrentCharacterLocal(null);
            Core.Scene = new GameOverScene(_backToDungeonGen);
        }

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

        if (_persistArenaCharacterAfterResolution)
            Core.StartCoroutine(PersistArenaCharacterAfterFightCoroutine());

        // Build overlay UI
        if (_hud.HudStage is null) return;

        var overlay = new Table();
        overlay.SetFillParent(true);
        overlay.Center();
        overlay.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));

        var resultLabel = new Label(_arenaOutcome, _hud.FontMedStyle);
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
        var statsLabel = new Label(statsText, _hud.FontSmallStyle);
        statsLabel.SetColor(Color.LightGray);
        overlay.Add(statsLabel).Center();
        overlay.Row().SetPadTop(20);

        // Buttons
        var buttonRow = new Table();

        if (_hud.ForgeAtlas is not null)
        {
            var skin = CustomSkinHelper.CreateGameSkin(Content);
            CustomSkinHelper.ConfigureDefaultAtlasButtonStyle(skin, _hud.ForgeAtlas);
            var btnStyle = skin.Get<TextButtonStyle>().Clone();
            btnStyle.Font = GetDefaultFont(1);

            var fightAgainBtn = new AtlasTextButton("Fight Again", btnStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            fightAgainBtn.SetTextPadding(12f, 4f);
            fightAgainBtn.OnClicked += _ =>
            {
                // Advance seed if Increment mode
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
        _hud.HudStage.AddElement(overlay);
    }

    private IEnumerator PersistArenaCharacterAfterFightCoroutine()
    {
        _persistArenaCharacterAfterResolution = false;
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            yield break;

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

        var flushTask = _characterService.ItemStorage.FlushToDiskAsync();
        while (!flushTask.IsCompleted)
            yield return null;
        if (flushTask.IsFaulted)
        {
            CoreGameEngine.Debugging.DebugLog.Log(
                $"[Arena] Failed to flush items: {flushTask.Exception?.GetBaseException().Message}",
                CoreGameEngine.Debugging.DebugLogSeverity.Warning);
        }
        _characterService.SetCurrentCharacter(character);
    }

    // ── Arena player attacks ────────────────────────────────────────
    // TryPlayerAttackMonster and TryPlayerAttackCorpse are handled by the shared
    // TryPlayerAttackMonsterCore / TryPlayerAttackCorpseCore methods in DungeonGameScene.cs
    // via GetArenaContext(). No arena-specific overrides needed.
}
