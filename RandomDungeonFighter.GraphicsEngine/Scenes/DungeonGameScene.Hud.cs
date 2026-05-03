using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  HUD setup
    // -----------------------------------------------------------------------

    private void SetupHud()
    {
        var ui = CreateMenuUi(_forgeAtlas!, fontIndex: 0, renderLayer: HudRenderLayer, backgroundTexturePath: "");
        _hudStage = ui.Stage;
        _hudStage.KeyboardEmulatesGamepad = false;
        var skin = ui.Skin;
        var buttonStyle = ui.ButtonStyle;
        var checkBoxStyle = skin.Get<CheckBoxStyle>();
        var tbStyle = skin.Get<TextButtonStyle>();
        _browserButtonStyle = tbStyle;

        var walkTuningPanel = new Table();
        walkTuningPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 140)));
        walkTuningPanel.Pad(8);
        walkTuningPanel.Defaults().Left();
        walkTuningPanel.Add(new Label("Walk Tuning", _fontSmallStyle).SetFontColor(Color.Gold)).Left();
        walkTuningPanel.Row().SetPadTop(4);

        var sliderStyle = skin.Get<SliderStyle>();

        AddWalkTuningSliderRow(
            walkTuningPanel,
            sliderStyle,
            "RefSpeed",
            1f,
            20f,
            0.1f,
            Rendering.Animation.CreatureAnimationController.ReferenceSpeedTilesPerSecond,
            v => v.ToString("0.0"),
            value => Rendering.Animation.CreatureAnimationController.ReferenceSpeedTilesPerSecond = value,
            _ => { });

        AddWalkTuningSliderRow(
            walkTuningPanel,
            sliderStyle,
            "StrideAmp",
            0f,
            1f,
            0.01f,
            Rendering.Animation.CreatureAnimationController.StrideAmplitude,
            v => v.ToString("0.00"),
            value => Rendering.Animation.CreatureAnimationController.StrideAmplitude = value,
            _ => { });

        AddWalkTuningSliderRow(
            walkTuningPanel,
            sliderStyle,
            "BobAmp",
            0f,
            1f,
            0.01f,
            Rendering.Animation.CreatureAnimationController.BobAmplitude,
            v => v.ToString("0.00"),
            value => Rendering.Animation.CreatureAnimationController.BobAmplitude = value,
            _ => { });

        // ===== TOP-CENTRE: Walk tuning (always) =====
        var topCenterWalk = _hudStage.AddElement(new Table());
        topCenterWalk.SetFillParent(true);
        topCenterWalk.Top().Pad(20);
        topCenterWalk.SetTouchable(Touchable.ChildrenOnly);
        topCenterWalk.Add(walkTuningPanel).Center().SetMinWidth(300);

        // ===== TOP-CENTRE: Dungeon Info Panel (Phase 11) =====
        var session = _sessionController.Session;
        if (session.DungeonScenarios.Count > 0)
        {
            var topCentre = _hudStage.AddElement(new Table());
            topCentre.SetFillParent(true);
            // Sit below walk tuning so the two panels do not overlap.
            topCentre.Top().PadTop(175).PadLeft(20).PadRight(20);
            topCentre.SetTouchable(Touchable.ChildrenOnly);

            _dungeonInfoPanel = new Table();
            _dungeonInfoPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 128)));
            _dungeonInfoPanel.Pad(10);
            _dungeonInfoPanel.Defaults().Left();

            _dungeonInfoPanel.Add(new Label("Dungeon Info", _fontMedStyle).SetFontColor(Color.Green)).Center();
            _dungeonInfoPanel.Row().SetPadTop(4);

            _dungeonNameLabel = new Label("Name: -", _fontSmallStyle);
            _dungeonNameLabel.SetFontColor(Color.Gold);
            _dungeonInfoPanel.Add(_dungeonNameLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonThemeLabel = new Label("Theme: -", _fontSmallStyle);
            _dungeonThemeLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonThemeLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonDifficultyLabel = new Label("Difficulty: -", _fontSmallStyle);
            _dungeonDifficultyLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonDifficultyLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonObjectiveLabel = new Label("Objective: -", _fontSmallStyle);
            _dungeonObjectiveLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonObjectiveLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonStatusLabel = new Label("Status: Not Started", _fontSmallStyle);
            _dungeonStatusLabel.SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonStatusLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(6);

            _dungeonEnterButton = new TextButton("Enter Dungeon", tbStyle);
            _dungeonEnterButton.OnClicked += _ =>
            {
                if (_surfaceInfoDungeonIndex >= 0 && _sessionController.IsSurfaceMode)
                {
                    _sessionController.EnterDungeonByIndex(_surfaceInfoDungeonIndex);
                    _surfaceInfoDungeonIndex = -1;
                }
            };
            _dungeonEnterButton.SetVisible(false);
            _dungeonInfoPanel.Add(_dungeonEnterButton).Center();

            topCentre.Add(_dungeonInfoPanel).SetMinWidth(350);

            // ── Objectives panel (underground: all entered dungeons) ──
            // Placed in its own top-centre table so it always appears at the top
            // regardless of whether the dungeon info panel is visible.
            var topCentreObjectives = _hudStage.AddElement(new Table());
            topCentreObjectives.SetFillParent(true);
            topCentreObjectives.Top().PadTop(360).PadLeft(20).PadRight(20);
            topCentreObjectives.SetTouchable(Touchable.ChildrenOnly);

            _objectivesPanel = new Table();
            _objectivesPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 128)));
            _objectivesPanel.Pad(10);
            _objectivesPanel.Defaults().Left();
            _objectivesPanel.Add(new Label("Objectives", _fontMedStyle).SetFontColor(Color.Cyan)).Center();
            _objectivesPanel.Row().SetPadTop(4);

            foreach (var kvp in session.DungeonScenarios)
            {
                var nameLabel = new Label("", _fontSmallStyle);
                nameLabel.SetFontColor(Color.Gold);
                _objectivesPanel.Add(nameLabel).Left();
                _objectivesPanel.Row().SetPadTop(1);

                var detailLabel = new Label("", _fontSmallStyle);
                detailLabel.SetFontColor(Color.White);
                _objectivesPanel.Add(detailLabel).Left();
                _objectivesPanel.Row().SetPadTop(4);

                _objectiveRows.Add((nameLabel, detailLabel));
            }

            _objectivesPanel.SetVisible(false);
            topCentreObjectives.Add(_objectivesPanel).SetMinWidth(350);
        }

        // ===== CENTRE: Leave Dungeon popup (underground entrance) =====
        {
            var centrePopup = _hudStage.AddElement(new Table());
            centrePopup.SetFillParent(true);
            centrePopup.SetTouchable(Touchable.ChildrenOnly);

            _leaveDungeonPopup = new Table();
            _leaveDungeonPopup.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));
            _leaveDungeonPopup.Pad(16);

            _leaveDungeonPopup.Add(new Label("Dungeon Entrance", _fontMedStyle).SetFontColor(Color.Gold)).Center();
            _leaveDungeonPopup.Row().SetPadTop(8);

            var leaveBtnStyle = skin.Get<TextButtonStyle>();
            var leaveBtn = new TextButton("Leave Dungeon", leaveBtnStyle);
            leaveBtn.OnClicked += _ =>
            {
                if (_sessionController.IsUndergroundMode)
                {
                    _sessionController.TrySurfaceExit();
                    _world = _sessionController.World;
                }
            };
            _leaveDungeonPopup.Add(leaveBtn).Center().SetMinWidth(200).SetMinHeight(40);

            _leaveDungeonPopup.SetVisible(false);
            centrePopup.Add(_leaveDungeonPopup);
        }

        // ===== MIDDLE-LEFT: Dungeon Browser Panel (surface mode) =====
        if (session.DungeonScenarios.Count > 0)
        {
            var leftContainer = _hudStage.AddElement(new Table());
            leftContainer.SetFillParent(true);
            leftContainer.Left();
            leftContainer.SetTouchable(Touchable.ChildrenOnly);

            _dungeonBrowserContainer = new Table();
            _dungeonBrowserContainer.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 128)));
            _dungeonBrowserContainer.Pad(6);
            _dungeonBrowserContainer.Top().Left();

            _dungeonBrowserContainer.Add(new Label("Dungeons", _fontMedStyle).SetFontColor(Color.Gold)).Center().SetExpandX();
            _dungeonBrowserContainer.Row().SetPadTop(4);

            _dungeonBrowserContent = new Table();
            _dungeonBrowserContent.Top().Left();

            var scrollStyle = new ScrollPaneStyle
            {
                Background = new PrimitiveDrawable(new Color(0, 0, 0, 0)),
                VScroll = new PrimitiveDrawable(6f, new Color(60, 60, 60, 180)),
                VScrollKnob = new PrimitiveDrawable(6f, new Color(180, 180, 180, 200))
            };
            var browserScroll = new ScrollPane(_dungeonBrowserContent, scrollStyle);
            browserScroll.SetScrollingDisabled(true, false);
            browserScroll.SetFadeScrollBars(false);
            browserScroll.SetOverscroll(false, false);

            var screenW = Screen.Width;
            var screenH = Screen.Height;
            _dungeonBrowserContainer.Add(browserScroll)
                .SetExpandX().SetFillX()
                .SetMinWidth(screenW * 0.2f)
                .SetMinHeight(screenH * 0.5f - 40);

            _dungeonBrowserContainer.SetVisible(false);
            leftContainer.Add(_dungeonBrowserContainer)
                .SetMinWidth(screenW * 0.2f)
                .SetMinHeight(screenH * 0.5f);
        }

        // ===== TOP-RIGHT: Status Panel =====
        var topRight = _hudStage.AddElement(new Table());
        topRight.SetFillParent(true);
        topRight.Top().Right().Pad(20);
        topRight.SetTouchable(Touchable.ChildrenOnly);

        var statusPanel = new Table();
        _statusPanelTable = statusPanel;
        statusPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));
        statusPanel.Pad(12);
        statusPanel.Defaults().Left();

        // --- Gameplay info (always visible) ---
        AddFancyStatusRow(statusPanel, "Mode", out _modeValue);
        AddFancyStatusRow(statusPanel, "Dug", out _digCountValue);

        // --- Resource bars ---
        AddFancyStatusHeader(statusPanel, "Character");

        _staminaBar = new StatusBar(Color.Green, _fontSmallStyle);
        statusPanel.Add(_staminaBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _bloodBar = new StatusBar(new Color(180, 20, 20), _fontSmallStyle);
        statusPanel.Add(_bloodBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _lifeforceBar = new StatusBar(Color.CornflowerBlue, _fontSmallStyle);
        statusPanel.Add(_lifeforceBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _encumbranceBar = new StatusBar(Color.Gray, _fontSmallStyle);
        statusPanel.Add(_encumbranceBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(3);

        _essenceBar = new StatusBar(new Color(160, 90, 220), _fontSmallStyle);
        statusPanel.Add(_essenceBar).SetMinWidth(300).SetMinHeight(30).Left();
        statusPanel.Row().SetPadTop(6);

        // --- Weapon condition bars ---
        AddFancyStatusHeader(statusPanel, "Weapon");

        _weaponNameLabel = CreateFancyLabel("");
        statusPanel.Add(_weaponNameLabel).Left();
        statusPanel.Row().SetPadTop(2);

        _weaponOverallBar = new StatusBar(Color.LightGreen, _fontSmallStyle);
        statusPanel.Add(_weaponOverallBar).SetMinWidth(300).SetMinHeight(15).Left();
        statusPanel.Row().SetPadTop(3);

        _weaponPartsContainer = new Table();
        _weaponPartsContainer.Defaults().Left();
        statusPanel.Add(_weaponPartsContainer).Left();
        statusPanel.Row().SetPadTop(3);

        // --- Character Attributes ---
        AddFancyStatusHeader(statusPanel, "Attributes");
        AddFancyStatusRow(statusPanel, "Strength", out _attrStrength);
        AddFancyStatusRow(statusPanel, "Dexterity", out _attrDexterity);
        AddFancyStatusRow(statusPanel, "Intelligence", out _attrIntelligence);
        AddFancyStatusRow(statusPanel, "Crafting", out _attrCraftingSkill);
        AddFancyStatusRow(statusPanel, "Speed", out _attrSpeed);
        AddFancyStatusRow(statusPanel, "Toughness", out _attrToughness);
        AddFancyStatusRow(statusPanel, "Health", out _attrHealth);

        // --- Debug info (hidden by default, toggled with F12) ---
        _debugStatusPanel = new Table();
        _debugStatusPanel.Defaults().Left();
        // Not added to statusPanel initially — added/removed on F12 toggle
        // to collapse layout space when hidden.

        AddStatusHeader(_debugStatusPanel, "Map / Debug");
        AddStatusRow(_debugStatusPanel, "Map Info", out _mapInfoValue, Color.Yellow);
        AddStatusHeader(_debugStatusPanel, "Rendering");
        AddStatusRow(_debugStatusPanel, "F2 - Contours", out _contoursValue);
        AddStatusRow(_debugStatusPanel, "F3 - Mask", out _maskValue);
        AddStatusRow(_debugStatusPanel, "F4 - DistField", out _distFieldValue);
        AddStatusHeader(_debugStatusPanel, "Layers");
        AddStatusRow(_debugStatusPanel, "F5 - Floor", out _floorValue);
        AddStatusRow(_debugStatusPanel, "F6 - IntWalls", out _intWallsValue);
        AddStatusRow(_debugStatusPanel, "F7 - ExtWalls", out _extWallsValue);
        AddStatusRow(_debugStatusPanel, "F8 - Player", out _playerValue);
        AddStatusRow(_debugStatusPanel, "Debug Layer", out _debugLayerValue, Color.LightGray);
        AddStatusRow(_debugStatusPanel, "R/F - Z Slice", out _zSliceValue, Color.Cyan);
        AddStatusRow(_debugStatusPanel, "Segment", out _segmentValue, Color.LightBlue);
        AddStatusRow(_debugStatusPanel, "Nearest Body", out _nearestBodyValue, Color.LightCoral);
        AddStatusHeader(_debugStatusPanel, "Controls");
        AddStatusInfo(_debugStatusPanel, "Click to dig/attack");
        AddStatusInfo(_debugStatusPanel, "R/F - Move up/down");
        AddStatusInfo(_debugStatusPanel, "F (surface) - Enter hole");
        AddStatusInfo(_debugStatusPanel, "R (underground) - Exit");
        AddStatusInfo(_debugStatusPanel, "F10 - Toggle graphics");
        AddStatusInfo(_debugStatusPanel, "F11 - Collision diag (needs F6 collision on)");
        AddStatusInfo(_debugStatusPanel, "F12 - Toggle debug");
        AddStatusInfo(_debugStatusPanel, "D9 (arena) - Toggle particle probe");
        AddStatusInfo(_debugStatusPanel, "Esc - Back to lobby");

        // Debug panel is NOT added to statusPanel initially — F12 toggle handles add/remove.

        topRight.Add(statusPanel);

        // ===== BOTTOM-RIGHT: Back to Lobby (arena adds Quit Fight beside this row) =====
        _bottomRightHud = _hudStage.AddElement(new Table());
        _bottomRightHud.SetFillParent(true);
        _bottomRightHud.Bottom().Right().Pad(20);
        _bottomRightHud.SetTouchable(Touchable.ChildrenOnly);

        _backButton = new AtlasTextButton("Back to Lobby", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        _backButton.OnClicked += _ => _backToDungeonGen();
        _bottomRightHud.Add(_backButton).SetMinWidth(180).SetMinHeight(40);

        // ===== DEBUG WINDOW (hidden by default) =====
        SetupDebugWindow(skin, tbStyle, checkBoxStyle);

        // ===== LIMB INSPECTOR PANEL (hidden until Delete toggles UI; hotkeys still when creatures drawn) =====
        _limbInspectorPanel = new Rendering.LimbInspectorPanel();
        _limbInspectorPanel.AddToStage(_hudStage!, checkBoxStyle);

        // ===== INVENTORY POPUP (hidden by default, toggled with I key) =====
        _inventoryPopup = new InventoryPopupPanel(
            _characterService,
            _definitionStore,
            _derivedStatsService,
            _fontSmallStyle,
            _fontMedStyle,
            _forgeAtlas,
            (GameSkin)skin,
            getPickedUpLimbs: () => _pickupHandler?.PickedUpLimbs ?? Array.Empty<DroppedLimb>(),
            getWornItems: GetWornInventoryItems,
            dropItemAction: DropInventoryItemAsync,
            dropMaterialAction: DropInventoryMaterialAsync,
            dropBodyPartAction: DropInventoryBodyPartAsync,
            equipItemAction: EquipInventoryItemAsync,
            unequipItemAction: UnequipInventoryItemAsync,
            isItemEquipped: IsInventoryItemEquipped);
        _inventoryPopup.AddToStage(_hudStage!);

        // ===== COMPACT COMBAT CONDITION PANEL =====
        // Use 28pt labels (was 22) for readability; clone TextButtonStyle so silhouette tint drawables are not shared with other HUD buttons.
        var compactCombatTextButtonStyle = tbStyle.Clone();
        if (_fontMedStyle.Font is not null)
            compactCombatTextButtonStyle.Font = _fontMedStyle.Font;

        var detailIconTexture = TryLoadTexture("Images/UI/Icons/detail_icon");
        var bloodIconTexture = TryLoadTexture("Images/UI/Icons/blood_icon");
        var recentHitIconTexture = TryLoadTexture("Images/UI/Icons/recent_hit_icon");
        var warningsIconTexture = TryLoadTexture("Images/UI/Icons/internal_warnings_icon");
        var penaltiesIconTexture = TryLoadTexture("Images/UI/Icons/active_penalties_icon");

        _compactCombatConditionPanel = new Rendering.CompactCombatConditionPanel(
            _fontMedStyle,
            _fontMedStyle,
            compactCombatTextButtonStyle,
            detailIconTexture,
            bloodIconTexture,
            recentHitIconTexture,
            warningsIconTexture,
            penaltiesIconTexture,
            checkBoxStyle,
            TryLoadTexture,
            OnApplyBodyPartWoundAction);
        _compactCombatConditionPanel.AddToStage(_hudStage!);
    }

    private void SetupDebugWindow(Skin skin, TextButtonStyle tbStyle, CheckBoxStyle checkBoxStyle)
    {
        _debugWindowRoot = _hudStage!.AddElement(new Table());
        _debugWindowRoot.SetFillParent(true);
        _debugWindowRoot.Right();
        _debugWindowRoot.SetTouchable(Touchable.ChildrenOnly);
        _debugWindowRoot.SetVisible(false);

        var panel = new Table();
        panel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 200)));
        panel.Pad(8).Top();

        // Button row
        var buttonRow = new Table();
        var copyBtn = new TextButton("Copy", tbStyle);
        copyBtn.OnClicked += _ =>
        {
            try
            {
                System.Windows.Forms.Clipboard.SetText(DebugLog.GetAllText());
                DebugLog.Log("Copied debug log to clipboard.");
            }
            catch (Exception ex)
            {
                DebugLog.Log("Failed to copy debug log to clipboard.", DebugLogSeverity.Error, ex);
            }
        };
        buttonRow.Add(copyBtn).SetPadRight(4);

        _debugInfoCheck = new CheckBox("Info", checkBoxStyle);
        _debugInfoCheck.IsChecked = _showDebugInfo;
        _debugInfoCheck.OnChanged += v => _showDebugInfo = v;
        buttonRow.Add(_debugInfoCheck).SetPadRight(4);

        _debugWarnCheck = new CheckBox("Warn", checkBoxStyle);
        _debugWarnCheck.IsChecked = _showDebugWarnings;
        _debugWarnCheck.OnChanged += v => _showDebugWarnings = v;
        buttonRow.Add(_debugWarnCheck).SetPadRight(4);

        _debugErrorCheck = new CheckBox("Error", checkBoxStyle);
        _debugErrorCheck.IsChecked = _showDebugErrors;
        _debugErrorCheck.OnChanged += v => _showDebugErrors = v;
        buttonRow.Add(_debugErrorCheck).SetPadRight(4);

        var layerUpBtn = new TextButton("Layer Up", tbStyle);
        layerUpBtn.OnClicked += _ =>
        {
            var maxLayer = _sessionController.Session.TotalLayers - 1;
            if (_debugViewLayer < 0)
                _debugViewLayer = GetPlayerLayer();
            _debugViewLayer = Math.Max(0, _debugViewLayer - 1);
            DebugLog.Log($"[DEBUG VIEW] Layer view set to {_debugViewLayer}/{maxLayer}");
        };
        buttonRow.Add(layerUpBtn).SetPadRight(4);

        var layerDownBtn = new TextButton("Layer Down", tbStyle);
        layerDownBtn.OnClicked += _ =>
        {
            var maxLayer = _sessionController.Session.TotalLayers - 1;
            if (_debugViewLayer < 0)
                _debugViewLayer = GetPlayerLayer();
            _debugViewLayer = Math.Min(maxLayer, _debugViewLayer + 1);
            DebugLog.Log($"[DEBUG VIEW] Layer view set to {_debugViewLayer}/{maxLayer}");
        };
        buttonRow.Add(layerDownBtn);

        panel.Add(buttonRow).Left();
        panel.Row().SetPadTop(4);

        _debugCellCheck = new CheckBox("Cell Debug", checkBoxStyle);
        _debugCellCheck.IsChecked = _showCellDebug;
        _debugCellCheck.OnChanged += v => _showCellDebug = v;
        panel.Add(_debugCellCheck).Left();
        panel.Row().SetPadTop(6);

        _debugLayerInfoLabel = new Label("", _fontSmallStyle);
        _debugLayerInfoLabel.SetFontColor(Color.LightGray);
        panel.Add(_debugLayerInfoLabel).Left();
        panel.Row().SetPadTop(6);

        // Debug log labels pool
        var logContainer = new Table();
        logContainer.Top().Left();
        for (var i = 0; i < _debugLogLabels.Length; i++)
        {
            var logLabel = new Label("", _fontSmallStyle);
            logLabel.SetFontScale(0.85f);
            logLabel.SetVisible(false);
            _debugLogLabels[i] = logLabel;
            logContainer.Add(logLabel).Left().SetExpandX().Fill();
            logContainer.Row();
        }

        var scrollPane = new ScrollPane(logContainer, skin);
        panel.Add(scrollPane).Expand().Fill().SetPadTop(4);

        _debugWindowRoot.Add(panel).Width(Screen.Width * 0.2f).SetExpandY().Fill();
    }

    // -----------------------------------------------------------------------
    //  HUD helper builders
    // -----------------------------------------------------------------------

    private void AddStatusRow(Table table, string label, out Label valueLabel, Color? color = null)
    {
        var row = new Table();
        row.Add(new Label(label, _fontSmallStyle).SetFontColor(Color.LightGray)).Left().SetPadRight(10);
        valueLabel = new Label("", _fontSmallStyle);
        valueLabel.SetFontColor(color ?? Color.LightGreen);
        row.Add(valueLabel).Left();
        table.Add(row).Left();
        table.Row().SetPadTop(2);
    }

    private void AddStatusHeader(Table table, string text)
    {
        table.Row().SetPadTop(8);
        table.Add(new Label(text, _fontSmallStyle).SetFontColor(Color.White)).Left();
        table.Row().SetPadTop(2);
    }

    private void AddStatusInfo(Table table, string text)
    {
        table.Add(new Label(text, _fontSmallStyle).SetFontColor(Color.LightGray)).Left();
        table.Row().SetPadTop(2);
    }

    /// <summary>
    /// Creates a FancyLabel using the small bitmap font with white text and black shadow.
    /// </summary>
    private FancyLabel CreateFancyLabel(string text)
    {
        var font = _fontSmallStyle.Font ?? Nez.UI.Skin.CreateDefaultSkin().Get<LabelStyle>().Font;
        return new FancyLabel(text, font, Color.White, new Color(0, 0, 0, 180), new Vector2(1, 1));
    }

    /// <summary>
    /// Adds a key-value row using FancyLabel for consistent white bitmap text with drop shadow.
    /// </summary>
    private void AddFancyStatusRow(Table table, string label, out FancyLabel valueLabel)
    {
        var row = new Table();
        row.Add(CreateFancyLabel(label)).Left().SetPadRight(10);
        valueLabel = CreateFancyLabel("");
        row.Add(valueLabel).Left();
        table.Add(row).Left();
        table.Row().SetPadTop(2);
    }

    /// <summary>
    /// Adds a section header using FancyLabel for consistent white bitmap text with drop shadow.
    /// </summary>
    private void AddFancyStatusHeader(Table table, string text)
    {
        table.Row().SetPadTop(8);
        table.Add(CreateFancyLabel(text)).Left();
        table.Row().SetPadTop(2);
    }

    private void AddWalkTuningSliderRow(
        Table parent,
        SliderStyle sliderStyle,
        string labelText,
        float min,
        float max,
        float step,
        float initialValue,
        Func<float, string> formatter,
        Action<float> onChanged,
        Action<Label> captureValueLabel)
    {
        var row = new Table();
        row.Defaults().Left();

        row.Add(new Label(labelText, _fontSmallStyle).SetFontColor(Color.LightGray))
            .Width(80)
            .Left()
            .SetPadRight(6);

        var slider = new Slider(min, max, step, false, sliderStyle);
        slider.SetValue(initialValue);
        row.Add(slider).Width(180).Left().SetPadRight(6);

        var valueLabel = new Label(formatter(initialValue), _fontSmallStyle);
        valueLabel.SetFontColor(Color.Yellow);
        row.Add(valueLabel).Width(45).Left();
        captureValueLabel(valueLabel);

        slider.OnChanged += value =>
        {
            onChanged(value);
            valueLabel.SetText(formatter(value));
        };

        parent.Add(row).Left();
        parent.Row().SetPadTop(2);
    }

    private static void UpdateToggleLabel(Label? label, bool enabled)
    {
        if (label is null) return;
        label.SetText(enabled ? "ON" : "OFF");
        label.SetFontColor(enabled ? Color.LightGreen : Color.Gray);
    }

    private bool IsMouseOverHud()
    {
        if (_hudStage is null) return false;
        var mousePos = _hudStage.GetMousePosition();
        var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
        return _hudStage.Hit(stageCoords) is not null;
    }

    // -----------------------------------------------------------------------
    //  HUD update — labels, bars, panels
    // -----------------------------------------------------------------------

    private void UpdateHudLabels()
    {
        _mapInfoValue?.SetText($"{_world.Map.Width}x{_world.Map.Height} | {_tileSize:F0}px");
        UpdateToggleLabel(_contoursValue, _renderState.ShowContours);
        UpdateToggleLabel(_maskValue, _renderState.ShowContourMask);
        UpdateToggleLabel(_distFieldValue, _renderState.ShowDistanceField);
        UpdateToggleLabel(_floorValue, _renderState.ShowFloor);
        UpdateToggleLabel(_intWallsValue, _renderState.ShowInteriorWalls);
        UpdateToggleLabel(_extWallsValue, _renderState.ShowExteriorWalls);
        UpdateToggleLabel(_playerValue, _renderState.ShowPlayer);

        var currentLayerDisplay = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
        _debugLayerValue?.SetText($"L{currentLayerDisplay}");

        var zSlice = _sessionController.ZSlice;
        if (_sessionController.IsSpaceMode)
        {
            var (sx, sy, sz) = _sessionController.GetPlayerAbsolutePosition();
            var (vx, vy, vz) = _sessionController.SpaceVelocity;
            var speed = Math.Sqrt(vx * vx + vy * vy + vz * vz);
            _zSliceValue?.SetText($"Space ({sx:F1}, {sy:F1}, {sz:F1}) v={speed:F2}");
        }
        else if (_sessionController.IsSurfaceMode)
        {
            var lat = 90.0 - _sessionController.SphereTheta * (180.0 / Math.PI);
            var lon = _sessionController.SpherePhi * (180.0 / Math.PI);
            var alt = _sessionController.SurfaceAltitude;
            _zSliceValue?.SetText(alt > 0.01 ? $"{lat:F1}N {lon:F1}E Alt:{alt:F1}" : $"{lat:F1}N {lon:F1}E");
        }
        else
        {
            var debugSuffix = _debugZOffset != 0 ? $" [DBG:{_debugZOffset:+0;-0}]" : string.Empty;
            _zSliceValue?.SetText(double.IsNaN(zSlice) ? $"N/A{debugSuffix}" : $"{zSlice:F2}{debugSuffix}");
        }

        var seg = _world.Player.Position.Segment;
        _segmentValue?.SetText($"({seg.SegX}, {seg.SegY}, {seg.SegZ})");

        var nearest = _sessionController.FindNearestSphere();
        if (nearest is { } nb)
            _nearestBodyValue?.SetText($"{nb.Region.Name} ({nb.SurfaceDistance:F1})");
        else
            _nearestBodyValue?.SetText("None");

        // Mode indicator
        var gfxSuffix = _renderState.Environment == ComponentRenderMode.FullGraphics ? " [GFX]" : " [DBG]";
        if (_sessionController.IsSpaceMode)
            _modeValue?.SetText("Space");
        else if (_sessionController.IsSurfaceMode)
            _modeValue?.SetText("Surface");
        else if (_sessionController.IsUndergroundMode)
            _modeValue?.SetText($"Underground{gfxSuffix}");
        else
            _modeValue?.SetText("Cross-Section");

        // Dig count
        var digState = _sessionController.CurrentDigState;
        _digCountValue?.SetText(digState is not null ? $"{digState.DugCount}" : "-");

        // Stamina display
        UpdateStaminaHud();
        UpdateBloodHud();
        UpdateCompactCombatConditionHud();

        // Lifeforce, Encumbrance, Essence display
        UpdateLifeforceHud();
        UpdateEncumbranceHud();
        UpdateEssenceHud();

        // Weapon condition display
        UpdateWeaponConditionHud();

        // Character attributes display
        UpdateCharacterAttributesHud();

        if (_renderState.ShowDebugPanel)
        {
            var layerInfo = GetDebugLayerInfo();
            _debugLayerInfoLabel?.SetText(string.Join("\n", layerInfo));
            RefreshDebugLog();
        }

        UpdateDungeonInfoHud();
    }

    /// <summary>
    /// Updates the dungeon info HUD panel with the current scenario's data.
    /// Underground: shows the objectives panel listing all entered dungeons.
    /// Surface: shows the single dungeon detail panel for the clicked entry.
    /// </summary>
    private void UpdateDungeonInfoHud()
    {
        if (_dungeonInfoPanel is null) return;

        var session = _sessionController.Session;

        if (_sessionController.IsUndergroundMode)
        {
            // Hide the single-dungeon surface panel; show the objectives list
            _dungeonInfoPanel.SetVisible(false);
            _dungeonBrowserContainer?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(_sessionController.IsOnDungeonEntrance);
            if (_objectivesPanel is null) return;

            if (_enteredDungeonIndices.Count == 0)
            {
                _objectivesPanel.SetVisible(false);
                return;
            }

            _objectivesPanel.SetVisible(true);

            // Update each row — one per entered dungeon (ordered by entry time)
            for (var i = 0; i < _objectiveRows.Count && i < _enteredDungeonIndices.Count; i++)
            {
                var dungeonIdx = _enteredDungeonIndices[i];
                var (nameLabel, detailLabel) = _objectiveRows[i];

                if (!session.DungeonScenarios.TryGetValue(dungeonIdx, out var sc))
                    continue;

                nameLabel.SetText($"{sc.DungeonName} - {sc.Objective.DisplayText}");

                var stateText = sc.Objective.State switch
                {
                    ObjectiveState.NotStarted => "Not Started",
                    ObjectiveState.InProgress => "In Progress",
                    ObjectiveState.Completed => "Completed",
                    _ => "Unknown"
                };
                detailLabel.SetText(stateText);
                detailLabel.SetFontColor(
                    sc.Objective.State == ObjectiveState.Completed ? Color.LimeGreen : Color.White);

                nameLabel.SetVisible(true);
                detailLabel.SetVisible(true);
            }

            // Hide unused rows
            for (var i = _enteredDungeonIndices.Count; i < _objectiveRows.Count; i++)
            {
                _objectiveRows[i].Name.SetVisible(false);
                _objectiveRows[i].Detail.SetVisible(false);
            }
        }
        else if (_sessionController.IsSurfaceMode)
        {
            // Hide objectives list; show single dungeon detail for clicked entry
            _objectivesPanel?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(false);

            // Show and refresh dungeon browser panel
            if (_dungeonBrowserContainer is not null)
            {
                _dungeonBrowserContainer.SetVisible(true);
                RefreshDungeonBrowserButtons(session);
            }

            if (_surfaceInfoDungeonIndex < 0 || !session.DungeonScenarios.TryGetValue(_surfaceInfoDungeonIndex, out var scenario))
            {
                _dungeonInfoPanel.SetVisible(false);
                return;
            }

            _dungeonInfoPanel.SetVisible(true);
            _dungeonNameLabel?.SetText(scenario.DungeonName);
            _dungeonThemeLabel?.SetText($"Theme: {scenario.Theme.ToDisplayName()}");
            _dungeonDifficultyLabel?.SetText($"Difficulty: {scenario.Difficulty}");
            _dungeonObjectiveLabel?.SetText($"Objective: {scenario.Objective.DisplayText}");

            var stateText = scenario.Objective.State switch
            {
                ObjectiveState.NotStarted => "Not Started",
                ObjectiveState.InProgress => "In Progress",
                ObjectiveState.Completed => "Completed",
                _ => "Unknown"
            };
            _dungeonStatusLabel?.SetText($"Status: {stateText}");
            _dungeonStatusLabel?.SetFontColor(
                scenario.Objective.State == ObjectiveState.Completed ? Color.LimeGreen : Color.White);

            _dungeonEnterButton?.SetVisible(true);
        }
        else
        {
            _dungeonInfoPanel.SetVisible(false);
            _objectivesPanel?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(false);
            _dungeonBrowserContainer?.SetVisible(false);
        }
    }

    /// <summary>
    /// Rebuilds the dungeon browser button list when the number of dungeons changes.
    /// Each button teleports the player to the corresponding dungeon entrance on the surface.
    /// </summary>
    private void RefreshDungeonBrowserButtons(GameSession session)
    {
        if (_dungeonBrowserContent is null || _browserButtonStyle is null) return;

        var digState = _sessionController.CurrentDigState;
        var entries = digState?.SurfaceEntryPositions;
        var entryCount = entries?.Count ?? 0;

        if (entryCount == _lastBrowserDungeonCount) return;
        _lastBrowserDungeonCount = entryCount;

        _dungeonBrowserContent.ClearChildren();
        _dungeonBrowserButtons.Clear();

        if (entries is null || entries.Count == 0) return;

        var addedIndices = new HashSet<int>();
        foreach (var entry in entries)
        {
            if (!addedIndices.Add(entry.DungeonIndex)) continue;

            var dungeonName = session.DungeonScenarios.TryGetValue(entry.DungeonIndex, out var sc)
                ? sc.DungeonName
                : $"Dungeon {entry.DungeonIndex}";

            var capturedIndex = entry.DungeonIndex;
            var btn = new TextButton(dungeonName, _browserButtonStyle);
            btn.OnClicked += _ =>
            {
                if (_sessionController.IsSurfaceMode)
                {
                    _sessionController.TeleportToDungeonSurface(capturedIndex);
                    _world = _sessionController.World;
                    _surfaceInfoDungeonIndex = capturedIndex;
                }
            };

            _dungeonBrowserContent.Add(btn).SetExpandX().SetFillX().Pad(2);
            _dungeonBrowserContent.Row();
            _dungeonBrowserButtons.Add((btn, capturedIndex));
        }
    }

    /// <summary>
    /// Callback fired when a dungeon objective is completed (boss killed).
    /// Triggers the completion overlay timer and adds a completion record to the character.
    /// </summary>
    private void OnDungeonObjectiveCompleted(DungeonScenario scenario)
    {
        _completionOverlayTimer = CompletionOverlayDuration;

        // Add completion record to the player's character
        var character = _characterService.GetCurrentCharacter();
        if (character is not null)
        {
            character.CompletedDungeons.Add(new DungeonCompletionRecord
            {
                DungeonName = scenario.DungeonName,
                CompletedAtUtc = DateTime.UtcNow,
                Difficulty = scenario.Difficulty,
                BossName = scenario.BossName ?? "",
                BossStrength = scenario.BossStrength
            });
        }
    }

    // -----------------------------------------------------------------------
    //  Combat condition HUD
    // -----------------------------------------------------------------------

    private void UpdateCompactCombatConditionHud()
    {
        if (_compactCombatConditionPanel is null || _compactConditionSnapshotBuilder is null)
            return;

        if (!_compactCombatConditionPanel.IsHudVisible)
            return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return;

        SpeciesDefinition? speciesDefinition = null;
        if (!string.IsNullOrWhiteSpace(character.SpeciesId))
            speciesDefinition = _speciesDefinitionService?.GetDefinition(character.SpeciesId);

        var snapshot = _compactConditionSnapshotBuilder.Build(
            character,
            _lastPlayerCombatOutcome,
            speciesDefinition);
        _compactCombatConditionPanel.UpdateSnapshot(snapshot, Time.DeltaTime);
    }

    private void OnApplyBodyPartWoundAction(EntityId bodyPartId, CompactCombatConditionPanel.WoundAction action)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null || character.IsDead || !character.IsActive || character.BodyParts.Count == 0)
            return;

        var part = character.BodyParts.FirstOrDefault(p => p.ComponentId == bodyPartId);
        if (part is null || _combatService is null)
            return;

        var partMass = Math.Max(part.Mass, 0.01);
        AttackDefinition attack;
        switch (action)
        {
            case CompactCombatConditionPanel.WoundAction.Cut:
                attack = new AttackDefinition
                {
                    RawDamage = partMass * 0.2,
                    StrikeIntensity = partMass * 0.25,
                    WeaponSurfaceHardness = 2.0,
                    WeaponType = WeaponType.Slashing,
                    WeaponMass = 0.9,
                    WeaponContactVolume = 0.00002
                };
                break;
            case CompactCombatConditionPanel.WoundAction.Wound:
                attack = new AttackDefinition
                {
                    RawDamage = partMass * 0.7,
                    StrikeIntensity = partMass * 0.75,
                    WeaponSurfaceHardness = 2.6,
                    WeaponType = WeaponType.Slashing,
                    WeaponMass = 1.2,
                    WeaponContactVolume = 0.00002
                };
                break;
            case CompactCombatConditionPanel.WoundAction.Severe:
                // Uses very high slashing force so this follows normal severance processing
                // while still reliably crossing sever thresholds after armour reduction.
                attack = new AttackDefinition
                {
                    RawDamage = 100,
                    StrikeIntensity = partMass * 20.0,
                    WeaponSurfaceHardness = 4.0,
                    WeaponType = WeaponType.Slashing,
                    WeaponMass = 2.0,
                    WeaponContactVolume = 0.00001
                };
                break;
            default:
                return;
        }

        SpeciesDefinition? speciesDefinition = null;
        if (!string.IsNullOrWhiteSpace(character.SpeciesId))
            speciesDefinition = _speciesDefinitionService?.GetDefinition(character.SpeciesId);

        var target = new CombatTarget
        {
            Target = character,
            Attack = attack,
            ForcedHitLocation = part
        };
        var source = CombatSource.FromCreature(character.Id, "Debug Wound Action");
        _combatService.ResolveCombat(target, source, speciesDefinition);
        UpdateCompactCombatConditionHud();
    }

    // -----------------------------------------------------------------------
    //  Resource bar updates
    // -----------------------------------------------------------------------

    /// <summary>
    /// Updates the stamina bar with current/max values, colour and flash.
    /// </summary>
    private void UpdateStaminaHud()
    {
        if (_staminaBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _staminaBar.SetValue(0f).SetLabel("Stamina: -");
            return;
        }

        var current = character.StaminaCurrent;
        var max = character.StaminaMax;
        var ratio = max > 0 ? (float)(current / max) : 0f;

        _staminaBar.SetValue(ratio);
        _staminaBar.SetLabel($"Stamina: {current:F0}/{max:F0}");

        var lowStamina = ratio < 0.25f;
        _staminaBar.SetFillColor(lowStamina ? Color.Red : Color.Green);
        _staminaBar.SetFlashing(lowStamina, Color.Red);
    }

    private void UpdateBloodHud()
    {
        if (_bloodBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _bloodBar.SetValue(0f).SetLabel("Blood: -");
            return;
        }

        var ratio = (float)character.Blood.BloodRatio;
        var current = character.Blood.CurrentVolume;
        var total = character.Blood.TotalVolume;

        _bloodBar.SetValue(ratio);
        _bloodBar.SetLabel($"Blood: {current:F2}L / {total:F2}L");
        _bloodBar.SetFillColor(new Color(180, 20, 20));
        _bloodBar.SetFlashing(ratio < 0.25f, Color.DarkRed);
    }

    /// <summary>
    /// Updates the lifeforce bar (blue), flashes when below 25%.
    /// </summary>
    private void UpdateLifeforceHud()
    {
        if (_lifeforceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _lifeforceBar.SetValue(0f).SetLabel("Lifeforce: -");
            return;
        }

        var current = character.LifeforceCurrent;
        var max = character.LifeforceMax;
        var ratio = max > 0 ? (float)(current / max) : 0f;

        _lifeforceBar.SetValue(ratio);
        _lifeforceBar.SetLabel($"Lifeforce: {current:F0}/{max:F0}");

        var lowLifeforce = ratio < 0.25f;
        _lifeforceBar.SetFlashing(lowLifeforce);
    }

    /// <summary>
    /// Updates the encumbrance bar (grey). Fills up as carry weight increases.
    /// </summary>
    private void UpdateEncumbranceHud()
    {
        if (_encumbranceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _encumbranceBar.SetValue(0f).SetLabel("Encumbrance: -");
            return;
        }

        // Carry capacity scales with Strength (5 kg per point)
        character.MaxCarryMass = character.Strength * 5.0;

        // Compute carry mass using the DerivedStatsService for accurate item mass
        var totalMass = 0.0;

        // Equipped + inventory items via DerivedStatsService
        if (_derivedStatsService is not null && _definitionStore is not null)
        {
            var wielder = (ICreatureStats)character;
            var allItemIds = new List<EntityId>();
            if (character.MainHandItemId is { } heldId)
                allItemIds.Add(heldId);
            allItemIds.AddRange(character.OwnedItemIds);

            foreach (var itemId in allItemIds.Distinct())
            {
                var item = _characterService.GetItem(itemId);
                if (item is null) continue;
                var stats = _derivedStatsService.ComputeItem(item, wielder, _definitionStore);
                totalMass += stats.TotalMass;
            }
        }

        // Resource chunks: sum mass directly
        foreach (var chunk in character.ResourceChunks.Values)
        {
            totalMass += chunk.Mass;
        }

        character.CurrentCarryMass = totalMass;

        var current = character.CurrentCarryMass;
        var max = character.MaxCarryMass;
        var ratio = max > 0 ? (float)(current / max) : 0f;

        _encumbranceBar.SetValue(ratio);
        _encumbranceBar.SetLabel($"Encumbrance: {current:F1}/{max:F0} kg");
    }

    /// <summary>
    /// Updates the essence bar (purple). Shows accumulated essence pool.
    /// </summary>
    private void UpdateEssenceHud()
    {
        if (_essenceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _essenceBar.SetValue(0f).SetLabel("Essence: -");
            return;
        }

        // Essence has no hard cap — use LifeforceMax as a reference scale
        // so a "full" bar means enough essence to fully restore lifeforce.
        var essenceMax = Math.Max(1.0, character.LifeforceMax);
        var ratio = (float)Math.Min(1.0, character.Essence / essenceMax);

        _essenceBar.SetValue(ratio);
        _essenceBar.SetLabel($"Essence: {character.Essence:F1}");
    }

    // -----------------------------------------------------------------------
    //  Character and weapon condition HUD
    // -----------------------------------------------------------------------

    /// <summary>
    /// Updates the character attributes section below weapon stats.
    /// </summary>
    private void UpdateCharacterAttributesHud()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _attrStrength?.SetText("-");
            _attrDexterity?.SetText("-");
            _attrIntelligence?.SetText("-");
            _attrCraftingSkill?.SetText("-");
            _attrSpeed?.SetText("-");
            _attrToughness?.SetText("-");
            _attrHealth?.SetText("-");
            return;
        }

        _attrStrength?.SetText($"{character.Strength:F0}");
        _attrDexterity?.SetText($"{character.Dexterity:F0}");
        _attrIntelligence?.SetText($"{character.Intelligence:F0}");
        _attrCraftingSkill?.SetText($"{character.CraftingSkill:F1}");

        var currentSpeed = _sessionController.SpeedTilesPerSecond;
        _attrSpeed?.SetText($"{currentSpeed:F1}");

        _attrToughness?.SetText($"{character.SurfaceHardness:F0}");
        _attrHealth?.SetText($"{character.Health:F0}/{character.MaxHealth:F0}");
    }

    /// <summary>
    /// Updates the weapon condition bars: overall + per-part.
    /// Broken parts/weapons flash red.
    /// </summary>
    private void UpdateWeaponConditionHud()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _weaponOverallBar?.SetValue(0f).SetLabel("Overall: -");
            _weaponNameLabel?.SetText("No character");
            ClearWeaponPartBars();
            return;
        }

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            _weaponOverallBar?.SetValue(0f).SetLabel("Overall: -");
            _weaponNameLabel?.SetText("No weapon equipped");
            ClearWeaponPartBars();
            return;
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null || _derivedStatsService is null || _definitionStore is null)
        {
            _weaponOverallBar?.SetValue(0f).SetLabel("Overall: ?");
            _weaponNameLabel?.SetText("?");
            ClearWeaponPartBars();
            return;
        }

        var stats = _derivedStatsService.ComputeItem(weapon, null, _definitionStore);
        var condition = (float)stats.OverallCondition01;
        var broken = weapon.LifecycleState == ItemLifecycleState.Broken;

        _weaponNameLabel?.SetText(stats.ConditionLabel);

        _weaponOverallBar?.SetValue(condition);
        _weaponOverallBar?.SetLabel($"Overall: {condition:P0}");
        _weaponOverallBar?.SetFillColor(condition switch
        {
            > 0.75f => Color.LightGreen,
            > 0.5f => Color.Yellow,
            > 0.25f => Color.Orange,
            _ => Color.OrangeRed
        });
        _weaponOverallBar?.SetFlashing(broken, Color.Red);

        // Per-part bars
        RebuildWeaponPartBars(weapon);
    }

    /// <summary>
    /// Rebuilds the per-part weapon condition bars to match the current weapon's parts.
    /// </summary>
    private void RebuildWeaponPartBars(ItemInstance weapon)
    {
        if (_weaponPartsContainer is null || _definitionStore is null) return;

        var parts = weapon.Parts.Values.ToList();

        // Only rebuild the UI elements if the part set changed
        var needsRebuild = _weaponPartBars.Count != parts.Count ||
                           _weaponPartBars.Any(b => !weapon.Parts.ContainsKey(b.PartId));

        if (needsRebuild)
        {
            _weaponPartsContainer.ClearChildren();
            _weaponPartBars.Clear();

            foreach (var part in parts)
            {
                var partName = _definitionStore.TryGetPart(part.DefinitionId, out var partDef)
                    ? partDef.DisplayName
                    : part.PartId.ToString()[..8];

                var label = CreateFancyLabel(partName);
                label.SetFontScale(0.85f);
                _weaponPartsContainer.Add(label).Left();
                _weaponPartsContainer.Row().SetPadTop(1);

                var bar = new StatusBar(250f, 12f, Color.LightGreen, _fontSmallStyle);
                bar.SetShowLabel(false);
                _weaponPartsContainer.Add(bar).SetMinWidth(250).SetMinHeight(12).Left();
                _weaponPartsContainer.Row().SetPadTop(2);

                _weaponPartBars.Add((bar, label, part.PartId));
            }
        }

        // Update values
        foreach (var (bar, label, partId) in _weaponPartBars)
        {
            if (!weapon.Parts.TryGetValue(partId, out var part))
            {
                bar.SetValue(0f).SetFillColor(Color.Red).SetFlashing(true, Color.Red);
                continue;
            }

            var durability = (float)part.Durability.Current01;
            var partBroken = durability <= 0.0f;

            bar.SetValue(durability);
            bar.SetFillColor(durability switch
            {
                > 0.75f => Color.LightGreen,
                > 0.5f => Color.Yellow,
                > 0.25f => Color.Orange,
                _ => Color.OrangeRed
            });
            bar.SetFlashing(partBroken, Color.Red);
        }
    }

    /// <summary>
    /// Clears all per-part weapon bars when no weapon is equipped.
    /// </summary>
    private void ClearWeaponPartBars()
    {
        _weaponPartsContainer?.ClearChildren();
        _weaponPartBars.Clear();
    }

    // -----------------------------------------------------------------------
    //  Floating messages
    // -----------------------------------------------------------------------

    /// <summary>
    /// Ticks down floating text lifetimes and removes expired entries.
    /// </summary>
    private void ShowFloatingMessage(string message, float yRatio = 0.35f)
        => _floatingTextMgr.Spawn(message,
            new Vector2(Screen.Width * 0.5f, Screen.Height * yRatio), lifetime: 1.2f);
}
