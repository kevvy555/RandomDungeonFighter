using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RandomDungeonFighter.GraphicsEngine.Services.Models;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Owns all HUD construction, update logic, state, and UI element references for
/// <see cref="DungeonGameScene"/>. Created in <c>OnStart</c> after content loads.
/// Other scene partials access HUD state through the internal properties exposed here.
/// </summary>
internal sealed class DungeonHudController
{
    // ── Constants ──────────────────────────────────────────────────────────
    internal const float CompletionOverlayDuration = DungeonHudLayoutPolicy.CompletionOverlayDuration;
    internal const float CompletionFadeStart = DungeonHudLayoutPolicy.CompletionFadeStart;

    /// <summary>Top padding (px) for the underground objectives panel from the screen edge.</summary>
    public const float ObjectivesPanelTopPaddingPx = DungeonHudLayoutPolicy.ObjectivesPanelTopPaddingPx;

    /// <summary>Bottom padding (px) for the walk tuning panel from the screen edge.</summary>
    public const float WalkTuningPanelBottomPaddingPx = DungeonHudLayoutPolicy.WalkTuningPanelBottomPaddingPx;

    // ── Injected stable services ───────────────────────────────────────────
    private readonly CharacterService _characterService;
    private readonly GameSessionController _sessionController;
    private readonly IDefinitionStore? _definitionStore;
    private readonly IDerivedStatsService? _derivedStatsService;
    private readonly ISpeciesDefinitionService? _speciesDefinitionService;
    private readonly CompactCombatConditionSnapshotBuilder? _compactConditionSnapshotBuilder;
    private readonly CombatService? _combatService;
    private readonly ComponentRenderState _renderState;
    private readonly FloatingTextManager _floatingTextMgr;

    // ── Mutable state/method delegates ────────────────────────────────────
    private readonly IReadOnlyList<int> _enteredDungeonIndices;
    private readonly Action _backToDungeonGen;
    private readonly Func<int> _getPlayerLayer;
    private readonly Func<IReadOnlyList<string>> _getDebugLayerInfo;
    private readonly Func<float> _getTileSize;
    private readonly Func<int> _getDebugZOffset;
    private readonly Action _syncWorld;
    private readonly Func<string, Texture2D?> _tryLoadTexture;
    private readonly Func<IReadOnlyList<DroppedLimb>> _getPickedUpLimbs;
    private readonly Func<IReadOnlyList<ItemInstance>> _getWornInventoryItems;
    private readonly Func<ItemInstance, Task<bool>> _dropInventoryItem;
    private readonly Func<MaterialSummary, Task<bool>> _dropInventoryMaterial;
    private readonly Func<DroppedLimb, Task<bool>> _dropInventoryBodyPart;
    private readonly Func<ItemInstance, Task<bool>> _equipInventoryItem;
    private readonly Func<ItemInstance, Task<bool>> _unequipInventoryItem;
    private readonly Func<ItemInstance, bool> _isInventoryItemEquipped;

    // ── Shared state exposed to scene partials ─────────────────────────────
    internal CombatHitOutcome? LastPlayerCombatOutcome { get; set; }
    internal int DebugViewLayer { get; set; } = -1;
    internal bool ShowDebugInfo { get; private set; }
    internal bool ShowDebugWarnings { get; private set; }
    internal bool ShowDebugErrors { get; private set; }
    internal bool ShowCellDebug { get; set; }
    internal float CompletionOverlayTimer { get; set; } = -1f;
    internal int SurfaceInfoDungeonIndex { get; set; } = -1;
    internal bool ArenaQuitFightButtonAdded { get; set; }

    // ── UI element references exposed to scene partials ────────────────────
    internal Stage? HudStage => _hudStage;
    internal AtlasTextButton? BackButton => _backButton;
    internal Table? BottomRightHud => _bottomRightHud;
    internal InventoryPopupPanel? InventoryPopup => _inventoryPopup;

    internal void SetItemVisualCache(Rendering.Items.ItemVisualCacheService? itemVisualCache) =>
        _inventoryPopup?.SetItemVisualCache(itemVisualCache);
    internal ItemPartInspectOverlay? ItemPartInspectOverlay => _itemPartInspectOverlay;
    internal MultiItemPickupPopup? MultiItemPickupPopup => _multiItemPickupPopup;
    private MultiItemPickupPopup? _multiItemPickupPopup;
    private GameSkin? _hudGameSkin;

    /// <summary>True when a modal HUD panel should block dungeon gameplay input (movement, combat, world clicks).</summary>
    internal bool IsBlockingGameplayUiOpen =>
        IsInventoryModalOpen || IsPickupChoicePopupOpen;

    internal bool IsInventoryModalOpen => _inventoryPopup?.IsVisible ?? false;

    internal bool IsPickupChoicePopupOpen => _multiItemPickupPopup?.IsOpen ?? false;

    internal void WirePickupChoiceHandler(ItemPickupHandler pickupHandler)
    {
        if (_multiItemPickupPopup is null)
            return;

        pickupHandler.InitializePickupChoice(_multiItemPickupPopup);
    }
    internal LimbInspectorPanel? LimbInspectorPanel => _limbInspectorPanel;
    internal LimbInspectorRuntimeState LimbInspectorRuntime => _limbInspectorRuntime;
    internal Table? DebugWindowRoot => _debugWindowRoot;
    internal Table? DebugStatusPanel => _debugStatusPanel;
    internal Table? StatusPanelTable => _statusPanelTable;
    internal Label?[] DebugLogLabels => _debugLogLabels;
    internal SpriteAtlas? ForgeAtlas => _forgeAtlas;
    internal LabelStyle FontSmallStyle => _fontSmallStyle;
    internal LabelStyle FontMedStyle => _fontMedStyle;

    // ── Private HUD fields (owned by this controller) ──────────────────────
    private Stage? _hudStage;
    private SpriteAtlas? _forgeAtlas;
    private LabelStyle _fontSmallStyle;
    private LabelStyle _fontMedStyle;

    private AtlasTextButton? _backButton;
    private Table? _bottomRightHud;
    private TextButtonStyle? _browserButtonStyle;

    private Label? _mapInfoValue;
    private Label? _contoursValue;
    private Label? _maskValue;
    private Label? _distFieldValue;
    private Label? _floorValue;
    private Label? _intWallsValue;
    private Label? _extWallsValue;
    private Label? _playerValue;
    private Label? _debugLayerValue;
    private Label? _zSliceValue;
    private Label? _segmentValue;
    private Label? _nearestBodyValue;

    private Table? _debugWindowRoot;
    private Table? _statusPanelTable;
    private CompactCombatConditionPanel? _compactCombatConditionPanel;
    private Label? _debugLayerInfoLabel;
    private CheckBox? _debugInfoCheck;
    private CheckBox? _debugWarnCheck;
    private CheckBox? _debugErrorCheck;
    private CheckBox? _debugCellCheck;
    private readonly Label?[] _debugLogLabels = new Label?[50];
    private LimbInspectorPanel? _limbInspectorPanel;
    private readonly LimbInspectorRuntimeState _limbInspectorRuntime = new();

    private ItemPartInspectOverlay? _itemPartInspectOverlay;
    private InventoryPopupPanel? _inventoryPopup;

    private FancyLabel? _modeValue;
    private FancyLabel? _digCountValue;

    private Label? _dungeonNameLabel;
    private Label? _dungeonThemeLabel;
    private Label? _dungeonDifficultyLabel;
    private Label? _dungeonObjectiveLabel;
    private Label? _dungeonStatusLabel;
    private Table? _dungeonInfoPanel;
    private TextButton? _dungeonEnterButton;
    private Table? _objectivesPanel;
    private readonly List<(Label Name, Label Detail)> _objectiveRows = new();

    private Table? _leaveDungeonPopup;

    private Table? _walkTuningPanelRoot;

    private Table? _dungeonBrowserContainer;
    private Table? _dungeonBrowserContent;
    private readonly List<(TextButton Button, int DungeonIndex)> _dungeonBrowserButtons = new();
    private int _lastBrowserDungeonCount = -1;

    private StatusBar? _staminaBar;
    private StatusBar? _lifeforceBar;
    private StatusBar? _encumbranceBar;
    private StatusBar? _essenceBar;
    private StatusBar? _weaponOverallBar;
    private FancyLabel? _weaponNameLabel;
    private Table? _weaponPartsContainer;
    private readonly List<(StatusBar Bar, FancyLabel Label, EntityId PartId)> _weaponPartBars = new();

    private Table? _debugStatusPanel;

    private FancyLabel? _attrStrength;
    private FancyLabel? _attrDexterity;
    private FancyLabel? _attrIntelligence;
    private FancyLabel? _attrCraftingSkill;
    private FancyLabel? _attrSpeed;
    private FancyLabel? _attrToughness;
    private FancyLabel? _attrHealth;

    // ── Constructor ────────────────────────────────────────────────────────

    internal DungeonHudController(
        CharacterService characterService,
        GameSessionController sessionController,
        IDefinitionStore? definitionStore,
        IDerivedStatsService? derivedStatsService,
        ISpeciesDefinitionService? speciesDefinitionService,
        CombatService? combatService,
        InjuryEffectService? injuryEffectService,
        IInjuryEffectDefinitionService? injuryDefService,
        ComponentRenderState renderState,
        FloatingTextManager floatingTextMgr,
        IReadOnlyList<int> enteredDungeonIndices,
        Action backToDungeonGen,
        Func<int> getPlayerLayer,
        Func<IReadOnlyList<string>> getDebugLayerInfo,
        Func<float> getTileSize,
        Func<int> getDebugZOffset,
        Action syncWorld,
        Func<string, Texture2D?> tryLoadTexture,
        Func<IReadOnlyList<DroppedLimb>> getPickedUpLimbs,
        Func<IReadOnlyList<ItemInstance>> getWornInventoryItems,
        Func<ItemInstance, Task<bool>> dropInventoryItem,
        Func<MaterialSummary, Task<bool>> dropInventoryMaterial,
        Func<DroppedLimb, Task<bool>> dropInventoryBodyPart,
        Func<ItemInstance, Task<bool>> equipInventoryItem,
        Func<ItemInstance, Task<bool>> unequipInventoryItem,
        Func<ItemInstance, bool> isInventoryItemEquipped)
    {
        _characterService = characterService;
        _sessionController = sessionController;
        _definitionStore = definitionStore;
        _derivedStatsService = derivedStatsService;
        _speciesDefinitionService = speciesDefinitionService;
        _combatService = combatService;
        _renderState = renderState;
        _floatingTextMgr = floatingTextMgr;
        _enteredDungeonIndices = enteredDungeonIndices;
        _backToDungeonGen = backToDungeonGen;
        _getPlayerLayer = getPlayerLayer;
        _getDebugLayerInfo = getDebugLayerInfo;
        _getTileSize = getTileSize;
        _getDebugZOffset = getDebugZOffset;
        _syncWorld = syncWorld;
        _tryLoadTexture = tryLoadTexture;
        _getPickedUpLimbs = getPickedUpLimbs;
        _getWornInventoryItems = getWornInventoryItems;
        _dropInventoryItem = dropInventoryItem;
        _dropInventoryMaterial = dropInventoryMaterial;
        _dropInventoryBodyPart = dropInventoryBodyPart;
        _equipInventoryItem = equipInventoryItem;
        _unequipInventoryItem = unequipInventoryItem;
        _isInventoryItemEquipped = isInventoryItemEquipped;

        if (injuryEffectService is not null && injuryDefService is not null)
        {
            _compactConditionSnapshotBuilder = new CompactCombatConditionSnapshotBuilder(
                characterService.ItemStorage,
                injuryEffectService,
                injuryDefService,
                definitionStore);
        }
    }

    // ── HUD setup ──────────────────────────────────────────────────────────

    /// <summary>
    /// Builds all HUD UI elements. Must be called from <c>OnStart</c> after content
    /// has been loaded (fonts, atlas) and <see cref="CreateMenuUi"/> has been called
    /// on the scene so that <paramref name="stage"/> is a valid Nez UI stage.
    /// </summary>
    internal void SetupHudUi(
        Stage stage,
        Skin skin,
        TextButtonStyle buttonStyle,
        SpriteAtlas? forgeAtlas,
        LabelStyle fontSmall,
        LabelStyle fontMed,
        bool isArenaMode)
    {
        _hudStage = stage;
        _hudStage.KeyboardEmulatesGamepad = false;
        _forgeAtlas = forgeAtlas;
        _fontSmallStyle = fontSmall;
        _fontMedStyle = fontMed;

        var checkBoxStyle = skin.Get<CheckBoxStyle>();
        var tbStyle = skin.Get<TextButtonStyle>();
        _browserButtonStyle = tbStyle;

        // ── Walk tuning panel (bottom-centre; toggled with D0) ──────────
        var walkTuningPanel = new Table();
        walkTuningPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 140)));
        walkTuningPanel.Pad(8);
        walkTuningPanel.Defaults().Left();
        walkTuningPanel.Add(new Label("Walk Tuning", _fontSmallStyle).SetFontColor(Color.Gold)).Left();
        walkTuningPanel.Row().SetPadTop(4);

        var sliderStyle = skin.Get<SliderStyle>();

        AddWalkTuningSliderRow(
            walkTuningPanel, sliderStyle, "RefSpeed", 1f, 20f, 0.1f,
            Rendering.Animation.CreatureAnimationController.ReferenceSpeedTilesPerSecond,
            v => v.ToString("0.0"),
            value => Rendering.Animation.CreatureAnimationController.ReferenceSpeedTilesPerSecond = value,
            _ => { });

        AddWalkTuningSliderRow(
            walkTuningPanel, sliderStyle, "StrideAmp", 0f, 1f, 0.01f,
            Rendering.Animation.CreatureAnimationController.StrideAmplitude,
            v => v.ToString("0.00"),
            value => Rendering.Animation.CreatureAnimationController.StrideAmplitude = value,
            _ => { });

        AddWalkTuningSliderRow(
            walkTuningPanel, sliderStyle, "BobAmp", 0f, 1f, 0.01f,
            Rendering.Animation.CreatureAnimationController.BobAmplitude,
            v => v.ToString("0.00"),
            value => Rendering.Animation.CreatureAnimationController.BobAmplitude = value,
            _ => { });

        _walkTuningPanelRoot = _hudStage.AddElement(new Table());
        _walkTuningPanelRoot.SetFillParent(true);
        _walkTuningPanelRoot.Bottom().Center().PadBottom(DungeonHudLayoutPolicy.WalkTuningPanelBottomPaddingPx);
        _walkTuningPanelRoot.SetTouchable(Touchable.ChildrenOnly);
        _walkTuningPanelRoot.Add(walkTuningPanel).Center().SetMinWidth(HudPanelChrome.ContentMinWidth);
        _walkTuningPanelRoot.SetVisible(false);

        // ── Dungeon info panel (top-centre; surface + underground) ──────
        var session = _sessionController.Session;
        if (session.DungeonScenarios.Count > 0)
        {
            var centreTop = _hudStage.AddElement(new Table());
            centreTop.SetFillParent(true);
            centreTop.Top().Pad(DungeonHudLayoutPolicy.DungeonInfoPanelEdgePaddingPx);
            centreTop.SetTouchable(Touchable.ChildrenOnly);

            _dungeonInfoPanel = new Table();
            _dungeonInfoPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 200)));
            _dungeonInfoPanel.Pad(10);
            _dungeonInfoPanel.Defaults().Left();

            _dungeonNameLabel = new Label("", _fontMedStyle).SetFontColor(Color.Gold);
            _dungeonInfoPanel.Add(_dungeonNameLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(4);

            _dungeonThemeLabel = new Label("", _fontSmallStyle).SetFontColor(Color.LightGray);
            _dungeonInfoPanel.Add(_dungeonThemeLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonDifficultyLabel = new Label("", _fontSmallStyle).SetFontColor(Color.LightGray);
            _dungeonInfoPanel.Add(_dungeonDifficultyLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonObjectiveLabel = new Label("", _fontSmallStyle).SetFontColor(Color.LightBlue);
            _dungeonInfoPanel.Add(_dungeonObjectiveLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(2);

            _dungeonStatusLabel = new Label("", _fontSmallStyle).SetFontColor(Color.White);
            _dungeonInfoPanel.Add(_dungeonStatusLabel).Left();
            _dungeonInfoPanel.Row().SetPadTop(6);

            _dungeonEnterButton = new TextButton("Enter Dungeon", tbStyle);
            _dungeonEnterButton.OnClicked += _ =>
            {
                if (_sessionController.IsSurfaceMode && SurfaceInfoDungeonIndex >= 0)
                {
                    _sessionController.EnterDungeonByIndex(SurfaceInfoDungeonIndex);
                    _syncWorld();
                }
            };
            _dungeonInfoPanel.Add(_dungeonEnterButton).Center()
                .SetMinWidth(DungeonHudLayoutPolicy.DungeonEnterButtonMinWidthPx)
                .SetMinHeight(DungeonHudLayoutPolicy.DungeonEnterButtonMinHeightPx);
            _dungeonInfoPanel.SetVisible(false);

            centreTop.Add(_dungeonInfoPanel).Center();

            // Objectives panel (underground only — one row per entered dungeon)
            _objectivesPanel = _hudStage.AddElement(new Table());
            _objectivesPanel.SetFillParent(true);
            // Top() then Center() would reset _align to center-only and vertically center the table on screen.
            _objectivesPanel.Align(DungeonHudLayoutPolicy.ObjectivesPanelAlign).PadTop(DungeonHudLayoutPolicy.ObjectivesPanelTopPaddingPx);
            _objectivesPanel.SetTouchable(Touchable.ChildrenOnly);

            var objPanel = new Table();
            objPanel.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 180)));
            objPanel.Pad(8);
            objPanel.Defaults().Left();
            objPanel.Add(new Label("Objectives", _fontSmallStyle).SetFontColor(Color.Gold)).Left();
            objPanel.Row().SetPadTop(4);

            foreach (var kv in session.DungeonScenarios)
            {
                var nameLabel = new Label("", _fontSmallStyle).SetFontColor(Color.White);
                var detailLabel = new Label("", _fontSmallStyle).SetFontColor(Color.White);
                nameLabel.SetVisible(false);
                detailLabel.SetVisible(false);
                objPanel.Add(nameLabel).Left();
                objPanel.Row().SetPadTop(2);
                objPanel.Add(detailLabel).Left().SetPadLeft(12);
                objPanel.Row().SetPadTop(4);
                _objectiveRows.Add((nameLabel, detailLabel));
            }

            _objectivesPanel.Add(objPanel).SetAlign(Align.Top | Align.Center);
            _objectivesPanel.SetVisible(false);

            // Leave dungeon popup (underground, on entrance tile)
            var centrePopup = _hudStage.AddElement(new Table());
            centrePopup.SetFillParent(true);
            centrePopup.Center();
            centrePopup.SetTouchable(Touchable.ChildrenOnly);

            _leaveDungeonPopup = new Table();
            _leaveDungeonPopup.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 200)));
            _leaveDungeonPopup.Pad(12);

            _leaveDungeonPopup.Add(new Label("Return to surface?", _fontSmallStyle).SetFontColor(Color.Gold)).Center();
            _leaveDungeonPopup.Row().SetPadTop(8);

            var leaveBtnStyle = skin.Get<TextButtonStyle>();
            var leaveBtn = new TextButton("Leave Dungeon", leaveBtnStyle);
            leaveBtn.OnClicked += _ =>
            {
                if (_sessionController.IsUndergroundMode)
                {
                    _sessionController.TrySurfaceExit();
                    _syncWorld();
                }
            };
            _leaveDungeonPopup.Add(leaveBtn).Center()
                .SetMinWidth(DungeonHudLayoutPolicy.LeaveDungeonButtonMinWidthPx)
                .SetMinHeight(DungeonHudLayoutPolicy.LeaveDungeonButtonMinHeightPx);
            _leaveDungeonPopup.SetVisible(false);
            centrePopup.Add(_leaveDungeonPopup);

            // Dungeon browser (surface): built here; parented under the right HUD column below stats.
            _dungeonBrowserContainer = new Table();
            _dungeonBrowserContainer.SetBackground(new PrimitiveDrawable(HudPanelChrome.Background));
            _dungeonBrowserContainer.Pad(HudPanelChrome.HorizontalPadding);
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

            _dungeonBrowserContainer.Add(browserScroll)
                .SetExpandX()
                .SetFillX()
                .GrowY()
                .SetMinWidth(HudPanelChrome.ContentMinWidth)
                .SetMinHeight(DungeonHudLayoutPolicy.DungeonBrowserScrollMinHeightPx);

            _dungeonBrowserContainer.SetVisible(false);
        }

        var statusPanel = new Table();
        _statusPanelTable = statusPanel;
        statusPanel.SetBackground(new PrimitiveDrawable(HudPanelChrome.Background));
        statusPanel.Pad(HudPanelChrome.HorizontalPadding);
        statusPanel.Defaults().Left();

        AddFancyStatusRow(statusPanel, "Mode", out _modeValue);
        AddFancyStatusRow(statusPanel, "Dug", out _digCountValue);

        AddFancyStatusHeader(statusPanel, "Character");

        _staminaBar = new StatusBar(Color.Green, _fontSmallStyle);
        statusPanel.Add(_staminaBar).SetMinWidth(HudPanelChrome.ContentMinWidth).SetMinHeight(DungeonHudLayoutPolicy.StatusBarMinHeightPx).Left();
        statusPanel.Row().SetPadTop(3);

        _lifeforceBar = new StatusBar(Color.CornflowerBlue, _fontSmallStyle);
        statusPanel.Add(_lifeforceBar).SetMinWidth(HudPanelChrome.ContentMinWidth).SetMinHeight(DungeonHudLayoutPolicy.StatusBarMinHeightPx).Left();
        statusPanel.Row().SetPadTop(3);

        _encumbranceBar = new StatusBar(Color.Gray, _fontSmallStyle);
        statusPanel.Add(_encumbranceBar).SetMinWidth(HudPanelChrome.ContentMinWidth).SetMinHeight(DungeonHudLayoutPolicy.StatusBarMinHeightPx).Left();
        statusPanel.Row().SetPadTop(3);

        _essenceBar = new StatusBar(new Color(160, 90, 220), _fontSmallStyle);
        statusPanel.Add(_essenceBar).SetMinWidth(HudPanelChrome.ContentMinWidth).SetMinHeight(DungeonHudLayoutPolicy.StatusBarMinHeightPx).Left();
        statusPanel.Row().SetPadTop(6);

        AddFancyStatusHeader(statusPanel, "Weapon");

        _weaponNameLabel = CreateFancyLabel("");
        statusPanel.Add(_weaponNameLabel).Left();
        statusPanel.Row().SetPadTop(2);

        _weaponOverallBar = new StatusBar(Color.LightGreen, _fontSmallStyle);
        statusPanel.Add(_weaponOverallBar).SetMinWidth(HudPanelChrome.ContentMinWidth).SetMinHeight(DungeonHudLayoutPolicy.WeaponOverallBarMinHeightPx).Left();
        statusPanel.Row().SetPadTop(3);

        _weaponPartsContainer = new Table();
        _weaponPartsContainer.Defaults().Left();
        statusPanel.Add(_weaponPartsContainer).Left();
        statusPanel.Row().SetPadTop(3);

        AddFancyStatusHeader(statusPanel, "Attributes");
        AddFancyStatusRow(statusPanel, "Strength", out _attrStrength);
        AddFancyStatusRow(statusPanel, "Dexterity", out _attrDexterity);
        AddFancyStatusRow(statusPanel, "Intelligence", out _attrIntelligence);
        AddFancyStatusRow(statusPanel, "Crafting", out _attrCraftingSkill);
        AddFancyStatusRow(statusPanel, "Speed", out _attrSpeed);
        AddFancyStatusRow(statusPanel, "Toughness", out _attrToughness);
        AddFancyStatusRow(statusPanel, "Health", out _attrHealth);

        _debugStatusPanel = new Table();
        _debugStatusPanel.Defaults().Left();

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
        AddStatusInfo(_debugStatusPanel, "D0 - Toggle walk tuning panel");
        AddStatusInfo(_debugStatusPanel, "D5 - Cycle swing (mining/combat)");
        AddStatusInfo(_debugStatusPanel, "Click to dig/attack");
        AddStatusInfo(_debugStatusPanel, "R/F - Move up/down");
        AddStatusInfo(_debugStatusPanel, "F (surface) - Enter hole");
        AddStatusInfo(_debugStatusPanel, "R (underground) - Exit");
        AddStatusInfo(_debugStatusPanel, "F10 - Toggle graphics");
        AddStatusInfo(_debugStatusPanel, "F11 - Collision diag (needs F6 collision on)");
        AddStatusInfo(_debugStatusPanel, "F12 - Toggle debug");
        AddStatusInfo(_debugStatusPanel, "D9 (arena) - Toggle particle probe");
        AddStatusInfo(_debugStatusPanel, "Esc - Pause (Quit returns to lobby)");

        var rightHudColumn = _hudStage.AddElement(new Table());
        rightHudColumn.SetFillParent(true);
        // Table position: top-right of the stage (do not leave default Center on table _align).
        rightHudColumn.Align(DungeonHudLayoutPolicy.RightHudColumnAlign).Pad(DungeonHudLayoutPolicy.RightHudColumnEdgePaddingPx);
        rightHudColumn.SetTouchable(Touchable.ChildrenOnly);
        // Cells default to centering children horizontally; with a full-width column that puts panels in the middle.
        rightHudColumn.Add(statusPanel).Top().Right().SetExpandX().SetMinWidth(HudPanelChrome.OuterMinWidth);
        if (_dungeonBrowserContainer is not null)
        {
            rightHudColumn.Row().SetPadTop(8);
            rightHudColumn.Add(_dungeonBrowserContainer)
                .Top()
                .Right()
                .GrowY()
                .SetExpandX()
                .SetMinWidth(HudPanelChrome.OuterMinWidth);
        }

        if (isArenaMode)
        {
            _bottomRightHud = _hudStage.AddElement(new Table());
            _bottomRightHud.SetFillParent(true);
            _bottomRightHud.Bottom().Right().Pad(DungeonHudLayoutPolicy.BottomRightHudEdgePaddingPx);
            _bottomRightHud.SetTouchable(Touchable.ChildrenOnly);

            _backButton = new AtlasTextButton("Back to Lobby", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            _backButton.OnClicked += _ => _backToDungeonGen();
            _bottomRightHud.Add(_backButton)
                .SetMinWidth(DungeonHudLayoutPolicy.ArenaBackButtonMinWidthPx)
                .SetMinHeight(DungeonHudLayoutPolicy.ArenaBackButtonMinHeightPx);
        }

        // ── Debug window (hidden by default, toggled with F12) ───────────
        SetupDebugWindow(skin, tbStyle, checkBoxStyle);

        // ── Limb inspector panel ─────────────────────────────────────────
        _limbInspectorPanel = new LimbInspectorPanel();
        _limbInspectorPanel.AddToStage(_hudStage!, checkBoxStyle);

        // ── Item inspect overlay (inventory Inspect + floor Shift+right-click) ──
        _itemPartInspectOverlay = new ItemPartInspectOverlay((GameSkin)skin, _fontSmallStyle, _forgeAtlas);
        _hudGameSkin = (GameSkin)skin;
        _multiItemPickupPopup = new MultiItemPickupPopup(_hudGameSkin, _fontSmallStyle, buttonStyle);
        _multiItemPickupPopup.AddToStage(_hudStage!);

        // ── Inventory popup ──────────────────────────────────────────────
        _inventoryPopup = new InventoryPopupPanel(
            _characterService,
            _definitionStore,
            _derivedStatsService,
            _fontSmallStyle,
            _fontMedStyle,
            _forgeAtlas,
            (GameSkin)skin,
            _itemPartInspectOverlay,
            getPickedUpLimbs: _getPickedUpLimbs,
            getWornItems: _getWornInventoryItems,
            dropItemAction: _dropInventoryItem,
            dropMaterialAction: _dropInventoryMaterial,
            dropBodyPartAction: _dropInventoryBodyPart,
            equipItemAction: _equipInventoryItem,
            unequipItemAction: _unequipInventoryItem,
            isItemEquipped: _isInventoryItemEquipped);
        _inventoryPopup.AddToStage(_hudStage!);
        _itemPartInspectOverlay.AddToStage(_hudStage!);

        // ── Compact combat condition panel ───────────────────────────────
        var compactCombatTextButtonStyle = tbStyle.Clone();
        if (_fontMedStyle.Font is not null)
            compactCombatTextButtonStyle.Font = _fontMedStyle.Font;

        var detailIconTexture = _tryLoadTexture("Images/UI/Icons/detail_icon");
        var bloodIconTexture = _tryLoadTexture("Images/UI/Icons/blood_icon");
        var recentHitIconTexture = _tryLoadTexture("Images/UI/Icons/recent_hit_icon");
        var warningsIconTexture = _tryLoadTexture("Images/UI/Icons/internal_warnings_icon");
        var penaltiesIconTexture = _tryLoadTexture("Images/UI/Icons/active_penalties_icon");

        _compactCombatConditionPanel = new CompactCombatConditionPanel(
            _fontMedStyle,
            _fontMedStyle,
            compactCombatTextButtonStyle,
            detailIconTexture,
            bloodIconTexture,
            recentHitIconTexture,
            warningsIconTexture,
            penaltiesIconTexture,
            checkBoxStyle,
            _tryLoadTexture,
            OnApplyBodyPartWoundAction);
        _compactCombatConditionPanel.AddToStage(_hudStage!);
    }

    // ── Debug window setup ─────────────────────────────────────────────────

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
        _debugInfoCheck.IsChecked = ShowDebugInfo;
        _debugInfoCheck.OnChanged += v => ShowDebugInfo = v;
        buttonRow.Add(_debugInfoCheck).SetPadRight(4);

        _debugWarnCheck = new CheckBox("Warn", checkBoxStyle);
        _debugWarnCheck.IsChecked = ShowDebugWarnings;
        _debugWarnCheck.OnChanged += v => ShowDebugWarnings = v;
        buttonRow.Add(_debugWarnCheck).SetPadRight(4);

        _debugErrorCheck = new CheckBox("Error", checkBoxStyle);
        _debugErrorCheck.IsChecked = ShowDebugErrors;
        _debugErrorCheck.OnChanged += v => ShowDebugErrors = v;
        buttonRow.Add(_debugErrorCheck).SetPadRight(4);

        var layerUpBtn = new TextButton("Layer Up", tbStyle);
        layerUpBtn.OnClicked += _ =>
        {
            var maxLayer = _sessionController.Session.TotalLayers - 1;
            if (DebugViewLayer < 0)
                DebugViewLayer = _getPlayerLayer();
            DebugViewLayer = Math.Max(0, DebugViewLayer - 1);
            DebugLog.Log($"[DEBUG VIEW] Layer view set to {DebugViewLayer}/{maxLayer}");
        };
        buttonRow.Add(layerUpBtn).SetPadRight(4);

        var layerDownBtn = new TextButton("Layer Down", tbStyle);
        layerDownBtn.OnClicked += _ =>
        {
            var maxLayer = _sessionController.Session.TotalLayers - 1;
            if (DebugViewLayer < 0)
                DebugViewLayer = _getPlayerLayer();
            DebugViewLayer = Math.Min(maxLayer, DebugViewLayer + 1);
            DebugLog.Log($"[DEBUG VIEW] Layer view set to {DebugViewLayer}/{maxLayer}");
        };
        buttonRow.Add(layerDownBtn);

        panel.Add(buttonRow).Left();
        panel.Row().SetPadTop(4);

        _debugCellCheck = new CheckBox("Cell Debug", checkBoxStyle);
        _debugCellCheck.IsChecked = ShowCellDebug;
        _debugCellCheck.OnChanged += v => ShowCellDebug = v;
        panel.Add(_debugCellCheck).Left();
        panel.Row().SetPadTop(6);

        _debugLayerInfoLabel = new Label("", _fontSmallStyle);
        _debugLayerInfoLabel.SetFontColor(Color.LightGray);
        panel.Add(_debugLayerInfoLabel).Left();
        panel.Row().SetPadTop(6);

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

    // ── HUD update ─────────────────────────────────────────────────────────

    /// <summary>Refreshes all HUD labels and bars. Call once per frame from the scene's update.</summary>
    internal void UpdateHud()
    {
        var world = _sessionController.World;
        _mapInfoValue?.SetText($"{world.Map.Width}x{world.Map.Height} | {_getTileSize():F0}px");
        UpdateToggleLabel(_contoursValue, _renderState.ShowContours);
        UpdateToggleLabel(_maskValue, _renderState.ShowContourMask);
        UpdateToggleLabel(_distFieldValue, _renderState.ShowDistanceField);
        UpdateToggleLabel(_floorValue, _renderState.ShowFloor);
        UpdateToggleLabel(_intWallsValue, _renderState.ShowInteriorWalls);
        UpdateToggleLabel(_extWallsValue, _renderState.ShowExteriorWalls);
        UpdateToggleLabel(_playerValue, _renderState.ShowPlayer);

        var currentLayerDisplay = DebugViewLayer >= 0 ? DebugViewLayer : _getPlayerLayer();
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
            var debugZOffset = _getDebugZOffset();
            var debugSuffix = debugZOffset != 0 ? $" [DBG:{debugZOffset:+0;-0}]" : string.Empty;
            _zSliceValue?.SetText(double.IsNaN(zSlice) ? $"N/A{debugSuffix}" : $"{zSlice:F2}{debugSuffix}");
        }

        var seg = world.Player.Position.Segment;
        _segmentValue?.SetText($"({seg.SegX}, {seg.SegY}, {seg.SegZ})");

        var nearest = _sessionController.FindNearestSphere();
        if (nearest is { } nb)
            _nearestBodyValue?.SetText($"{nb.Region.Name} ({nb.SurfaceDistance:F1})");
        else
            _nearestBodyValue?.SetText("None");

        var gfxSuffix = _renderState.Environment == ComponentRenderMode.FullGraphics ? " [GFX]" : " [DBG]";
        if (_sessionController.IsSpaceMode)
            _modeValue?.SetText("Space");
        else if (_sessionController.IsSurfaceMode)
            _modeValue?.SetText("Surface");
        else if (_sessionController.IsUndergroundMode)
            _modeValue?.SetText($"Underground{gfxSuffix}");
        else
            _modeValue?.SetText("Cross-Section");

        var digState = _sessionController.CurrentDigState;
        _digCountValue?.SetText(digState is not null ? $"{digState.DugCount}" : "-");

        UpdateStaminaHud();
        UpdateCompactCombatConditionHud();
        UpdateLifeforceHud();
        UpdateEncumbranceHud();
        UpdateEssenceHud();
        UpdateWeaponConditionHud();
        UpdateCharacterAttributesHud();

        if (_renderState.ShowDebugPanel)
        {
            var layerInfo = _getDebugLayerInfo();
            _debugLayerInfoLabel?.SetText(string.Join("\n", layerInfo));
            RefreshDebugLog();
        }

        UpdateDungeonInfoHud();
    }

    // ── Mouse hit testing ──────────────────────────────────────────────────

    internal bool IsMouseOverHud()
    {
        if (_hudStage is null) return false;
        var mousePos = _hudStage.GetMousePosition();
        var stageCoords = _hudStage.ScreenToStageCoordinates(mousePos);
        var hit = _hudStage.Hit(stageCoords);
        if (hit is null)
            return false;

        if (_multiItemPickupPopup is not null && _multiItemPickupPopup.IsOpen
            && !_multiItemPickupPopup.ContainsHitTarget(hit))
            return false;

        return true;
    }

    // ── Debug log (moved from DungeonGameScene.Debug.cs) ───────────────────

    internal void RefreshDebugLog()
    {
        var entries = DebugLog.GetSnapshot();
        var maxLabels = _debugLogLabels.Length;

        var filtered = new List<DebugLogEntry>(maxLabels);
        for (var i = entries.Count - 1; i >= 0 && filtered.Count < maxLabels; i--)
        {
            var entry = entries[i];
            if (!IsSeverityVisible(entry.Severity))
                continue;
            filtered.Add(entry);
        }
        filtered.Reverse();

        for (var i = 0; i < maxLabels; i++)
        {
            var label = _debugLogLabels[i];
            if (label is null) continue;

            if (i < filtered.Count)
            {
                var entry = filtered[i];
                label.SetText(entry.ToSingleLineString());
                label.SetFontColor(entry.Severity switch
                {
                    DebugLogSeverity.Error => Color.OrangeRed,
                    DebugLogSeverity.Warning => Color.Khaki,
                    _ => Color.LightGray
                });
                label.SetVisible(true);
            }
            else
            {
                label.SetVisible(false);
            }
        }
    }

    private bool IsSeverityVisible(DebugLogSeverity severity)
    {
        return severity switch
        {
            DebugLogSeverity.Error => ShowDebugErrors,
            DebugLogSeverity.Warning => ShowDebugWarnings,
            _ => ShowDebugInfo
        };
    }

    // ── Dungeon objective completion ────────────────────────────────────────

    internal void OnDungeonObjectiveCompleted(DungeonScenario scenario)
    {
        CompletionOverlayTimer = DungeonHudLayoutPolicy.CompletionOverlayDuration;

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

    // ── Dungeon info HUD ────────────────────────────────────────────────────

    private static string FormatObjectiveState(ObjectiveState state) => state switch
    {
        ObjectiveState.NotStarted => "Not Started",
        ObjectiveState.InProgress => "In Progress",
        ObjectiveState.Completed  => "Completed",
        _                         => "Unknown"
    };

    private static Color GetObjectiveStateColor(ObjectiveState state) =>
        state == ObjectiveState.Completed ? Color.LimeGreen : Color.White;

    private void UpdateDungeonInfoHud()
    {
        if (_dungeonInfoPanel is null) return;

        var session = _sessionController.Session;

        if (_sessionController.IsUndergroundMode)
        {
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

            for (var i = 0; i < _objectiveRows.Count && i < _enteredDungeonIndices.Count; i++)
            {
                var dungeonIdx = _enteredDungeonIndices[i];
                var (nameLabel, detailLabel) = _objectiveRows[i];

                var bodyId = _sessionController.GetCurrentCelestialBodyRegionId();
                if (!bodyId.HasValue || !session.TryGetDungeonScenario(bodyId.Value, dungeonIdx, out var sc))
                    continue;

                nameLabel.SetText($"{sc.DungeonName} - {sc.Objective.DisplayText}");

                detailLabel.SetText(FormatObjectiveState(sc.Objective.State));
                detailLabel.SetFontColor(GetObjectiveStateColor(sc.Objective.State));

                nameLabel.SetVisible(true);
                detailLabel.SetVisible(true);
            }

            for (var i = _enteredDungeonIndices.Count; i < _objectiveRows.Count; i++)
            {
                _objectiveRows[i].Name.SetVisible(false);
                _objectiveRows[i].Detail.SetVisible(false);
            }
        }
        else if (_sessionController.IsSurfaceMode)
        {
            _objectivesPanel?.SetVisible(false);
            _leaveDungeonPopup?.SetVisible(false);

            if (_dungeonBrowserContainer is not null)
            {
                _dungeonBrowserContainer.SetVisible(true);
                RefreshDungeonBrowserButtons(session);
            }

            var surfaceBodyId = _sessionController.GetCurrentCelestialBodyRegionId();
            if (SurfaceInfoDungeonIndex < 0
                || !surfaceBodyId.HasValue
                || !session.TryGetDungeonScenario(surfaceBodyId.Value, SurfaceInfoDungeonIndex, out var scenario))
            {
                _dungeonInfoPanel.SetVisible(false);
                return;
            }

            _dungeonInfoPanel.SetVisible(true);
            _dungeonNameLabel?.SetText(scenario.DungeonName);
            _dungeonThemeLabel?.SetText($"Theme: {scenario.Theme.ToDisplayName()}");
            _dungeonDifficultyLabel?.SetText($"Difficulty: {scenario.Difficulty}");
            _dungeonObjectiveLabel?.SetText($"Objective: {scenario.Objective.DisplayText}");

            _dungeonStatusLabel?.SetText($"Status: {FormatObjectiveState(scenario.Objective.State)}");
            _dungeonStatusLabel?.SetFontColor(GetObjectiveStateColor(scenario.Objective.State));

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

            var browserBodyId = _sessionController.GetCurrentCelestialBodyRegionId();
            var dungeonName = browserBodyId.HasValue
                && session.TryGetDungeonScenario(browserBodyId.Value, entry.DungeonIndex, out var sc)
                ? sc.DungeonName
                : $"Dungeon {entry.DungeonIndex}";

            var capturedIndex = entry.DungeonIndex;
            var btn = new TextButton(dungeonName, _browserButtonStyle);
            btn.OnClicked += _ =>
            {
                if (_sessionController.IsSurfaceMode)
                {
                    _sessionController.TeleportToDungeonSurface(capturedIndex);
                    _syncWorld();
                    SurfaceInfoDungeonIndex = capturedIndex;
                }
            };

            _dungeonBrowserContent.Add(btn).SetExpandX().SetFillX().Pad(2);
            _dungeonBrowserContent.Row();
            _dungeonBrowserButtons.Add((btn, capturedIndex));
        }
    }

    // ── Combat condition HUD ────────────────────────────────────────────────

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
            LastPlayerCombatOutcome,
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

    // ── Resource bar updates ────────────────────────────────────────────────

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
        var ratio = DungeonHudLayoutPolicy.ComputeStatusBarFillRatio(current, max);

        _staminaBar.SetValue(ratio);
        _staminaBar.SetLabel($"Stamina: {current:F0}/{max:F0}");

        var zone = _sessionController.CurrentStaminaZone;
        var (fillColor, flash) = zone switch
        {
            StaminaZone.Fresh    => (Color.Green,      false),
            StaminaZone.Winded   => (Color.YellowGreen, false),
            StaminaZone.Fatigued => (Color.Orange,      false),
            StaminaZone.Spent    => (Color.Red,         true),
            _                    => (Color.Green,       false)
        };
        _staminaBar.SetFillColor(fillColor);
        _staminaBar.SetFlashing(flash, Color.Red);
    }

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
        var ratio = DungeonHudLayoutPolicy.ComputeStatusBarFillRatio(current, max);

        _lifeforceBar.SetValue(ratio);
        _lifeforceBar.SetLabel($"Lifeforce: {current:F0}/{max:F0}");

        var lowLifeforce = ratio < 0.25f;
        _lifeforceBar.SetFlashing(lowLifeforce);
    }

    private void UpdateEncumbranceHud()
    {
        if (_encumbranceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _encumbranceBar.SetValue(0f).SetLabel("Encumbrance: -");
            return;
        }

        // MaxCarryMass and CurrentCarryMass are computed in UpdateCarryMassState()
        // (DungeonGameScene.Update.cs) before the session update each frame.
        var current = character.CurrentCarryMass;
        var max = character.MaxCarryMass;
        var ratio = DungeonHudLayoutPolicy.ComputeStatusBarFillRatio(current, max);

        _encumbranceBar.SetValue(ratio);
        _encumbranceBar.SetLabel($"Encumbrance: {current:F1}/{max:F0} kg");
    }

    private void UpdateEssenceHud()
    {
        if (_essenceBar is null) return;

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            _essenceBar.SetValue(0f).SetLabel("Essence: -");
            return;
        }

        var essenceMax = Math.Max(1.0, character.LifeforceMax);
        var ratio = (float)Math.Min(1.0, character.Essence / essenceMax);

        _essenceBar.SetValue(ratio);
        _essenceBar.SetLabel($"Essence: {character.Essence:F1}");
    }

    // ── Character attributes and weapon condition ───────────────────────────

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
        var unusable = !WeaponMeleeUsability.IsWeaponUsableForMelee(weapon);
        var condition = unusable ? 0f : (float)stats.OverallCondition01;

        _weaponNameLabel?.SetText(unusable ? "Broken" : stats.ConditionLabel);

        _weaponOverallBar?.SetValue(condition);
        _weaponOverallBar?.SetLabel(unusable ? "Overall: 0%" : $"Overall: {condition:P0}");
        _weaponOverallBar?.SetFillColor(unusable ? Color.Red : condition switch
        {
            > 0.75f => Color.LightGreen,
            > 0.5f => Color.Yellow,
            > 0.25f => Color.Orange,
            _ => Color.OrangeRed
        });
        _weaponOverallBar?.SetFlashing(unusable, Color.Red);

        RebuildWeaponPartBars(weapon);
    }

    private void RebuildWeaponPartBars(ItemInstance weapon)
    {
        if (_weaponPartsContainer is null || _definitionStore is null) return;

        var parts = weapon.Parts.Values.ToList();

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

    private void ClearWeaponPartBars()
    {
        _weaponPartsContainer?.ClearChildren();
        _weaponPartBars.Clear();
    }

    // ── HUD builder helpers ─────────────────────────────────────────────────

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

    private FancyLabel CreateFancyLabel(string text)
    {
        var font = _fontSmallStyle.Font ?? Nez.UI.Skin.CreateDefaultSkin().Get<LabelStyle>().Font;
        return new FancyLabel(text, font, Color.White, new Color(0, 0, 0, 180), new Vector2(1, 1));
    }

    private void AddFancyStatusRow(Table table, string label, out FancyLabel valueLabel)
    {
        var row = new Table();
        row.Add(CreateFancyLabel(label)).Left().SetPadRight(10);
        valueLabel = CreateFancyLabel("");
        row.Add(valueLabel).Left();
        table.Add(row).Left();
        table.Row().SetPadTop(2);
    }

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
            .Width(80).Left().SetPadRight(6);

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

    // ── Floating messages ───────────────────────────────────────────────────

    private void ShowFloatingMessage(string message, float yRatio = DungeonHudLayoutPolicy.DefaultFloatingMessageYRatio)
        => _floatingTextMgr.Spawn(
            message,
            DungeonHudLayoutPolicy.ComputeFloatingTextScreenPosition(Screen.Width, Screen.Height, yRatio),
            lifetime: 1.2f);

    // ── Compact combat panel helpers (called from Update.cs) ────────────────

    internal void ToggleCompactCombatPanel()
    {
        if (_compactCombatConditionPanel is null) return;
        _compactCombatConditionPanel.SetHudVisible(!_compactCombatConditionPanel.IsHudVisible);
    }

    internal void ToggleWalkTuningPanel()
    {
        if (_walkTuningPanelRoot is null) return;
        _walkTuningPanelRoot.SetVisible(!_walkTuningPanelRoot.IsVisible());
    }

    internal bool IsMouseOverCompactCombatPanel(Vector2 mousePosition)
        => _compactCombatConditionPanel?.IsMouseOverCombatPanel(mousePosition) ?? false;
}
