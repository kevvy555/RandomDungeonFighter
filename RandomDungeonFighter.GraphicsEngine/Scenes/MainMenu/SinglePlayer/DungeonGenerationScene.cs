using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using Nez.UI.Containers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.SinglePlayer;

public sealed class DungeonGenerationScene : BaseScene
{
    private readonly EntityId _characterId;
    private readonly Action<GameStartRequest> _onComplete;
    private readonly Action _onCancel;
    private readonly Action<SessionConfig>? _onExplore3D;

    private GenerationController _controller;
    private SpriteAtlas _forgeAtlas;

    private LabelStyle _font22Style;
    private LabelStyle _font28Style;
    private LabelStyle _font48Style;
    private TextButtonStyle _buttonStyle;

    // Segment size and planet size slider labels
    private Label _segmentSizeValue;
    private Label _minPlanetSizeValue;
    private Label _maxPlanetSizeValue;

    // Region name text fields
    private TextField _galaxyNameField;
    private TextField _solarSystemNameField;
    private TextField _celestialBodyNameField;
    private TextField _dungeonNameField;

    // Value labels that update when sliders change
    private Label _roomCountValue;
    private Label _minRoomCountValue;
    private Label _minRoomSizeValue;
    private Label _maxRoomSizeValue;
    private Label _minRoomSpacingValue;
    private Label _maxRoomSpacingValue;
    private Label _minPassageValue;
    private Label _maxPassageValue;

    // Level allocation labels
    private Label _minLevelValue;
    private Label _maxLevelValue;

    // Segment allocation labels
    private Label _minSegmentsValue;
    private Label _maxSegmentsValue;
    private CheckBox _allSegmentsCheckBox;
    private CheckBox _randomSegmentsCheckBox;

    // Multiple dungeons labels
    private Label _minDungeonCountValue;
    private Label _maxDungeonCountValue;
    private Label _minDungeonLevelsValue;
    private Label _maxDungeonLevelsValue;
    private Label _minLevelSpacingValue;
    private Label _maxLevelSpacingValue;

    // Slider references for dynamic-bound sliders
    private FineSlider _minLevelSlider;
    private FineSlider _maxLevelSlider;
    private FineSlider _minSegmentsSlider;
    private FineSlider _maxSegmentsSlider;
    private FineSlider _minDungeonCountSlider;
    private FineSlider _maxDungeonCountSlider;

    // ── Preview state ──
    private DungeonPreviewData _previewData;
    private int _previewPlanetIndex;
    private long _previewAbsZ;
    private long _previewMinZ;
    private long _previewMaxZ;
    private Label _previewZLabel;
    private Label _previewInfoLabel;
    private Image _previewImage;
    private Texture2D _previewTexture;
    private Texture2D _px;
    private SelectBox<string> _planetSelectBox;

    // Tile textures for preview rendering
    private Texture2D _wallTex;
    private Texture2D _floorTex;
    private Texture2D[] _tileVariants;

    // Hold-to-repeat for Z navigation
    private AtlasTextButton _upBtn;
    private AtlasTextButton _downBtn;
    private float _holdTimer;
    private const float HoldInitialDelay = 0.35f;
    private const float HoldRepeatRate = 0.06f;
    private bool _holdFired;
    private bool _wasPressed;

    // Additional slider refs needed for preset apply
    private FineSlider _segmentSizeSlider;
    private FineSlider _minPlanetSizeSlider;
    private FineSlider _maxPlanetSizeSlider;
    private FineSlider _roomCountSlider;
    private FineSlider _minRoomCountSlider;
    private FineSlider _minRoomSizeSlider;
    private FineSlider _maxRoomSizeSlider;
    private FineSlider _minRoomSpacingSlider;
    private FineSlider _maxRoomSpacingSlider;
    private FineSlider _minPassageSlider;
    private FineSlider _maxPassageSlider;
    private FineSlider _minDungeonLevelsSlider;
    private FineSlider _maxDungeonLevelsSlider;

    // Room type checkboxes (refs needed for preset apply)
    private CheckBox _cbCircles;
    private CheckBox _cbSquares;
    private CheckBox _cbRects;
    private CheckBox _cbPolygons;

    // Corridor parameter sliders and labels
    private FineSlider _minCorridorLengthSlider;
    private FineSlider _maxCorridorLengthSlider;
    private FineSlider _minCorridorWidthSlider;
    private FineSlider _maxCorridorWidthSlider;
    private Label _minCorridorLengthValue;
    private Label _maxCorridorLengthValue;
    private Label _minCorridorWidthValue;
    private Label _maxCorridorWidthValue;

    // Junction parameter sliders and labels
    private FineSlider _junctionRoomChanceSlider;
    private FineSlider _crossJunctionSlider;
    private FineSlider _tJunctionSlider;
    private FineSlider _rightTurnSlider;
    private FineSlider _leftTurnSlider;
    private FineSlider _deadEndSlider;
    private Label _junctionRoomChanceValue;
    private Label _crossJunctionValue;
    private Label _tJunctionValue;
    private Label _rightTurnValue;
    private Label _leftTurnValue;
    private Label _deadEndValue;
    private Label _junctionTotalLabel;

    // Door parameter sliders and labels
    private FineSlider _minDoorsPerCorridorSlider;
    private FineSlider _maxDoorsPerCorridorSlider;
    private FineSlider _minDoorsPerRoomSlider;
    private FineSlider _maxDoorsPerRoomSlider;
    private FineSlider _minDoorWidthSlider;
    private FineSlider _maxDoorWidthSlider;
    private FineSlider _minDoorSpacingSlider;
    private FineSlider _lockedDoorPercentSlider;
    private Label _minDoorsPerCorridorValue;
    private Label _maxDoorsPerCorridorValue;
    private Label _minDoorsPerRoomValue;
    private Label _maxDoorsPerRoomValue;
    private Label _minDoorWidthValue;
    private Label _maxDoorWidthValue;
    private Label _minDoorSpacingValue;
    private Label _lockedDoorPercentValue;
    private SelectBox<string> _doorSwingModeSelectBox;

    // Polygon parameter sliders and labels
    private FineSlider _minPolygonVerticesSlider;
    private FineSlider _maxPolygonVerticesSlider;
    private Label _minPolygonVerticesValue;
    private Label _maxPolygonVerticesValue;

    // Spacing and placement sliders and labels
    private FineSlider _minStructureSpacingSlider;
    private FineSlider _maxPlacementAttemptsSlider;
    private FineSlider _stairChanceSlider;
    private Label _minStructureSpacingValue;
    private Label _maxPlacementAttemptsValue;
    private Label _stairChanceValue;
    private TextField _dungeonSeedField;

    // Monster spawning parameter sliders and labels
    private FineSlider _monsterBaseBudgetSlider;
    private FineSlider _maxMonstersPerRoomSlider;
    private FineSlider _maxMonstersPerCorridorSlider;
    private FineSlider _monsterMaxPerLevelSlider;
    private Label _monsterBaseBudgetValue;
    private Label _maxMonstersPerRoomValue;
    private Label _maxMonstersPerCorridorValue;
    private Label _monsterMaxPerLevelValue;

    // Preset UI and state
    private SelectBox<string> _presetSelectBox;
    private TextField _presetNameField;
    private List<DungeonGenerationPreset> _presets = [];
    private readonly DesktopStorageClient _storage = new();

    // Inspector popup state
    private Stage _stage;
    private Skin _skin;
    private Window _inspectorWindow;

    // Preview tile resolution
    private const int PreviewResolution = 256;

    // ── Zoom / pan state ──
    private float _previewZoom = 1f;
    private double _previewPanX;
    private double _previewPanY;
    private bool _isDragging;
    private Vector2 _dragLastPos;

    // ── Dungeon selector + entrance highlight ──
    private SelectBox<string> _dungeonSelectBox;
    private int _selectedDungeonIndex = -1;
    private float _entranceHighlightTimer;
    private long _entranceHighlightAbsX;
    private long _entranceHighlightAbsY;
    private const float EntranceHighlightDuration = 3f;

    public DungeonGenerationScene(EntityId characterId, Action<GameStartRequest> onComplete, Action onCancel, Action<SessionConfig>? onExplore3D = null)
    {
        _characterId = characterId;
        _onComplete = onComplete;
        _onCancel = onCancel;
        _onExplore3D = onExplore3D;
    }

    public override void Initialize()
    {
        base.Initialize();
    }

    public override void OnStart()
    {
        base.OnStart();
        InitializeMenuScene();

        _controller = new GenerationController();

        try
        {
            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        }
        catch (Exception ex)
        {
            Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
        }

        try
        {
            var font22 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_22.fnt");
            var font28 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
            var font48 = Content.LoadBitmapFont("Content/Fonts/CormorantBold_48.fnt");

            _font22Style = font22 != null ? new LabelStyle { Font = font22 } : new LabelStyle();
            _font28Style = font28 != null ? new LabelStyle { Font = font28 } : new LabelStyle();
            _font48Style = font48 != null ? new LabelStyle { Font = font48 } : new LabelStyle();
        }
        catch (Exception ex)
        {
            Debug.Error($"Error loading fonts: {ex.Message}");
            _font22Style = new LabelStyle();
            _font28Style = new LabelStyle();
            _font48Style = new LabelStyle();
        }

        LoadPreviewTextures();
        SetupUI();

        _controller.OnDerivedBoundsChanged += RefreshDynamicSliders;
        LoadPresets();
    }

    public override void Update()
    {
        base.Update();

        // Hold-to-repeat Z navigation by polling button press state
        var upPressed = _upBtn?.IsPressed ?? false;
        var downPressed = _downBtn?.IsPressed ?? false;
        var anyPressed = upPressed || downPressed;

        if (anyPressed)
        {
            if (!_wasPressed)
            {
                // Just pressed — reset timer for initial delay
                _holdTimer = 0f;
                _holdFired = false;
                _wasPressed = true;
            }

            _holdTimer += Time.DeltaTime;
            if (!_holdFired && _holdTimer >= HoldInitialDelay)
            {
                _holdFired = true;
                _holdTimer = 0f;
            }
            else if (_holdFired && _holdTimer >= HoldRepeatRate)
            {
                _holdTimer = 0f;
                StepZ(upPressed ? 1 : -1);
            }
        }
        else
        {
            _wasPressed = false;
        }

        // ── Zoom with mouse scroll wheel ──
        if (_previewData != null)
        {
            var wheelDelta = Input.MouseWheelDelta;
            if (wheelDelta != 0)
            {
                _previewZoom = DungeonGenerationScenePolicy.ApplyPreviewZoom(_previewZoom, wheelDelta);
                UpdatePreviewImage();
            }
        }

        // ── Pan with right-click drag ──
        if (_previewData != null)
        {
            if (Input.RightMouseButtonPressed)
            {
                _isDragging = true;
                _dragLastPos = Input.ScaledMousePosition;
            }

            if (_isDragging && Input.RightMouseButtonDown)
            {
                var currentPos = Input.ScaledMousePosition;
                var dx = currentPos.X - _dragLastPos.X;
                var dy = currentPos.Y - _dragLastPos.Y;
                _dragLastPos = currentPos;

                if (Math.Abs(dx) > 0.01f || Math.Abs(dy) > 0.01f)
                {
                    // Convert pixel delta to world-space delta
                    var planet = _previewData.Planets[_previewPlanetIndex];
                    var diameter = planet.Shape.Radius * 2;
                    var viewDiameter = diameter / _previewZoom;

                    // Estimate the on-screen preview image size (Scaling.Fit inside the Image widget)
                    var imageWidth = _previewImage?.GetWidth() ?? PreviewResolution;
                    var imageHeight = _previewImage?.GetHeight() ?? PreviewResolution;
                    var displaySize = Math.Min(imageWidth, imageHeight);

                    var worldPerPixel = viewDiameter / displaySize;
                    _previewPanX -= dx * worldPerPixel;
                    _previewPanY -= dy * worldPerPixel;
                    UpdatePreviewImage();
                }
            }

            if (!Input.RightMouseButtonDown)
                _isDragging = false;
        }

        // ── Tick entrance highlight timer ──
        if (_entranceHighlightTimer > 0)
            UpdatePreviewImage();
    }

    private void LoadPreviewTextures()
    {
        _px = new Texture2D(Core.GraphicsDevice, 1, 1);
        _px.SetData([Color.White]);

        _tileVariants = new Texture2D[6];
        _wallTex = TryLoadTex("Images/Tiles/DungeonWall");
        _floorTex = TryLoadTex("Images/Tiles/DungeonFloor");
        _tileVariants[0] = TryLoadTex("Images/Tiles/RepeatingTiles/A_digital_pixel_art_top-down_seamless_texture_show");
        _tileVariants[1] = TryLoadTex("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_depicts_an");
        _tileVariants[2] = TryLoadTex("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_features_w");
        _tileVariants[3] = TryLoadTex("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_dungeon_floor_tile_f");
        _tileVariants[4] = TryLoadTex("Images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_texture_of_stone_dun");
        _tileVariants[5] = TryLoadTex("Images/Tiles/Stairs");
    }

    private Texture2D TryLoadTex(string asset)
    {
        try { return Content.LoadTexture(asset); }
        catch { return null; }
    }

    // ──────────────────────────────────────────────────────────────
    //  UI Setup — 30 % config left, 70 % preview right
    // ──────────────────────────────────────────────────────────────

    private void SetupUI()
    {
        var ui = CreateMenuUi(_forgeAtlas, fontIndex: 1, renderLayer: 999);
        var stage = ui.Stage;
        var skin = ui.Skin;
        var buttonStyle = ui.ButtonStyle;
        _buttonStyle = buttonStyle;
        _stage = stage;
        _skin = skin;

        var mainBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

        var mainTable = stage.AddElement(new Table());
        mainTable.SetFillParent(true);
        mainTable.Top().Pad(8).PadLeft(12).PadRight(12);

        // ===== TITLE =====
        var titleRow = new Table();
        titleRow.Add(new Label("UNIVERSE GENERATION", _font48Style)).SetExpandX();
        mainTable.Add(titleRow).SetExpandX().Fill();
        mainTable.Row().SetPadTop(4);

        // ===== CONTENT ROW: 25% settings | 25% settings | 50% preview =====
        var contentRow = new Table();

        var leftPanel = CreateLeftPanel(skin, mainBorder);
        contentRow.Add(leftPanel).SetExpandY().Fill().Width(Value.PercentWidth(0.25f, mainTable));

        var middlePanel = CreateMiddlePanel(skin, mainBorder);
        contentRow.Add(middlePanel).SetExpandY().Fill().Width(Value.PercentWidth(0.25f, mainTable)).SetPadLeft(7);

        var rightPanel = CreatePreviewPanel(skin, mainBorder, buttonStyle);
        contentRow.Add(rightPanel).SetExpandX().SetExpandY().Fill().SetPadLeft(7);

        mainTable.Add(contentRow).Expand().Fill();
        mainTable.Row().SetPadTop(7);

        // ===== BUTTON BAR =====
        var buttonBar = new Table();

        var backButton = new AtlasTextButton("Back", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        backButton.SetTextPadding(8f, 2f);
        backButton.OnClicked += _ => _onCancel();
        buttonBar.Add(backButton).SetMinWidth(200).Left().SetPadRight(20);

        var previewButton = new AtlasTextButton("Preview", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        previewButton.SetTextPadding(8f, 2f);
        previewButton.OnClicked += _ => RunPreview();
        buttonBar.Add(previewButton).SetMinWidth(200).SetPadRight(20);

        var inspectButton = new AtlasTextButton("Inspect", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        inspectButton.SetTextPadding(8f, 2f);
        inspectButton.OnClicked += _ => ShowLayoutInspector();
        buttonBar.Add(inspectButton).SetMinWidth(200).SetPadRight(20);

        if (_onExplore3D != null)
        {
            var explore3dButton = new AtlasTextButton("Explore 3D", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            explore3dButton.SetTextPadding(8f, 2f);
            explore3dButton.OnClicked += _ => Launch3DExplore();
            buttonBar.Add(explore3dButton).SetMinWidth(200).SetPadRight(20);
        }

        var startGameButton = new AtlasTextButton("Start Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        startGameButton.SetTextPadding(8f, 2f);
        startGameButton.OnClicked += _ => StartGame();
        buttonBar.Add(startGameButton).SetMinWidth(250).SetExpandX().Right();

        mainTable.Add(buttonBar).SetExpandX().Fill();
    }

    // ──────────────────────────────────────────────────────────────
    //  Left panel — all configuration, left-aligned
    // ──────────────────────────────────────────────────────────────

    private Table CreateLeftPanel(Skin skin, NinePatchDrawable border)
    {
        var scroll = new ScrollPane(null);
        scroll.SetScrollingDisabled(true, false);

        var box = new Table();
        box.Pad(9).PadTop(14);
        if (border != null) box.SetBackground(border);
        box.Top().Left();

        // ===== PRESETS =====
        var presetsTitle = new Label("Presets", _font28Style);
        presetsTitle.SetColor(Color.Gold);
        box.Add(presetsTitle).Left();
        box.Row().SetPadTop(6);

        var textFieldStyle = TextFieldStyle.Create(Color.White, Color.Gold, new Color(80, 80, 120), new Color(30, 30, 40));
        if (_font22Style.Font != null)
            textFieldStyle.Font = _font22Style.Font;

        // Preset dropdown + Delete row
        var presetSelectRow = new Table();
        _presetSelectBox = new SelectBox<string>(skin);
        _presetSelectBox.SetItems("(no presets)");
        _presetSelectBox.OnChanged = _ => OnPresetSelected();
        presetSelectRow.Add(_presetSelectBox).SetMinWidth(220).Left().SetPadRight(8);

        var deletePresetBtn = new AtlasTextButton("Delete", _buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        deletePresetBtn.SetTextPadding(8f, 2f);
        deletePresetBtn.OnClicked += _ => DeleteSelectedPreset();
        presetSelectRow.Add(deletePresetBtn).SetMinWidth(100).SetMinHeight(30).Left();

        box.Add(presetSelectRow).Left().SetExpandX().Fill();
        box.Row().SetPadTop(4);

        // Preset name field + Add Preset row
        var presetAddRow = new Table();
        _presetNameField = new TextField("New Preset", textFieldStyle);
        _presetNameField.SetMaxLength(40);
        presetAddRow.Add(_presetNameField).Width(220).Left().SetPadRight(8);

        var addPresetBtn = new AtlasTextButton("Add Preset", _buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        addPresetBtn.SetTextPadding(8f, 2f);
        addPresetBtn.OnClicked += _ => AddPreset();
        presetAddRow.Add(addPresetBtn).SetMinWidth(130).SetMinHeight(30).Left().SetPadRight(8);

        var updatePresetBtn = new AtlasTextButton("Update", _buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        updatePresetBtn.SetTextPadding(8f, 2f);
        updatePresetBtn.OnClicked += _ => UpdateSelectedPreset();
        presetAddRow.Add(updatePresetBtn).SetMinWidth(100).SetMinHeight(30).Left();

        box.Add(presetAddRow).Left().SetExpandX().Fill();
        box.Row().SetPadTop(10);

        // ===== UNIVERSE SETTINGS =====
        var universeTitle = new Label("Universe", _font28Style);
        universeTitle.SetColor(Color.Gold);
        box.Add(universeTitle).Left();
        box.Row().SetPadTop(8);

        var sliderStyle = skin.Get<SliderStyle>();

        AddSliderRow(box, sliderStyle, "Segment Size", _controller.SegmentSizeIndex, 0, SegmentSize.AllowedSizes.Length - 1,
            v => _controller.SetSegmentSizeIndex((int)v), out _segmentSizeValue, out _segmentSizeSlider,
            i => SegmentSize.AllowedSizes[i].ToString());

        AddSliderRow(box, sliderStyle, "Min Planet Size", _controller.MinPlanetSize, 1, 10,
            v => _controller.SetMinPlanetSize((int)v), out _minPlanetSizeValue, out _minPlanetSizeSlider);
        AddSliderRow(box, sliderStyle, "Max Planet Size", _controller.MaxPlanetSize, 1, 10,
            v => _controller.SetMaxPlanetSize((int)v), out _maxPlanetSizeValue, out _maxPlanetSizeSlider);

        box.Row().SetPadTop(8);

        // Region names
        AddTextFieldRow(box, textFieldStyle, "Galaxy:", _controller.GalaxyName, out _galaxyNameField);
        AddTextFieldRow(box, textFieldStyle, "Solar System:", _controller.SolarSystemName, out _solarSystemNameField);
        AddTextFieldRow(box, textFieldStyle, "Celestial Body:", _controller.CelestialBodyName, out _celestialBodyNameField);
        AddTextFieldRow(box, textFieldStyle, "Dungeon:", _controller.DungeonName, out _dungeonNameField);

        box.Row().SetPadTop(10);

        // ===== DUNGEON SETTINGS =====
        var dungeonTitle = new Label("Dungeon Parameters", _font28Style);
        dungeonTitle.SetColor(Color.Gold);
        box.Add(dungeonTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Room Count", _controller.MinRoomCount, _controller.MinRoomCountMin, _controller.MinRoomCountMax,
            v => _controller.SetMinRoomCount((int)v), out _minRoomCountValue, out _minRoomCountSlider);
        AddSliderRow(box, sliderStyle, "Room Count", _controller.RoomCount, _controller.RoomCountMin, _controller.RoomCountMax,
            v => _controller.SetRoomCount((int)v), out _roomCountValue, out _roomCountSlider);
        AddSliderRow(box, sliderStyle, "Min Room Size", _controller.MinRoomSize, _controller.MinRoomSizeMin, _controller.MinRoomSizeMax,
            v => _controller.SetMinRoomSize((int)v), out _minRoomSizeValue, out _minRoomSizeSlider);
        AddSliderRow(box, sliderStyle, "Max Room Size", _controller.MaxRoomSize, _controller.MaxRoomSizeMin, _controller.MaxRoomSizeMax,
            v => _controller.SetMaxRoomSize((int)v), out _maxRoomSizeValue, out _maxRoomSizeSlider);
        AddSliderRow(box, sliderStyle, "Min Room Spacing", _controller.MinRoomSpacing, _controller.MinRoomSpacingMin, _controller.MinRoomSpacingMax,
            v => _controller.SetMinRoomSpacing((int)v), out _minRoomSpacingValue, out _minRoomSpacingSlider);
        AddSliderRow(box, sliderStyle, "Max Room Spacing", _controller.MaxRoomSpacing, _controller.MaxRoomSpacingMin, _controller.MaxRoomSpacingMax,
            v => _controller.SetMaxRoomSpacing((int)v), out _maxRoomSpacingValue, out _maxRoomSpacingSlider);
        AddSliderRow(box, sliderStyle, "Min Passage", _controller.MinPassageWidth, _controller.MinPassageWidthMin, _controller.MinPassageWidthMax,
            v => _controller.SetMinPassageWidth((int)v), out _minPassageValue, out _minPassageSlider);
        AddSliderRow(box, sliderStyle, "Max Passage", _controller.MaxPassageWidth, _controller.MaxPassageWidthMin, _controller.MaxPassageWidthMax,
            v => _controller.SetMaxPassageWidth((int)v), out _maxPassageValue, out _maxPassageSlider);

        box.Row().SetPadTop(10);

        // ===== LEVEL ALLOCATION =====
        var levelTitle = new Label("Level Allocation", _font28Style);
        levelTitle.SetColor(Color.Gold);
        box.Add(levelTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Level (Z)", _controller.MinLevel, _controller.LevelSliderMin, _controller.LevelSliderMax,
            v => _controller.SetMinLevel((int)v), out _minLevelValue, out _minLevelSlider);
        AddSliderRow(box, sliderStyle, "Max Level (Z)", _controller.MaxLevel, _controller.LevelSliderMin, _controller.LevelSliderMax,
            v => _controller.SetMaxLevel((int)v), out _maxLevelValue, out _maxLevelSlider);

        box.Row().SetPadTop(10);

        // ===== SEGMENT ALLOCATION =====
        var segTitle = new Label("Segment Allocation", _font28Style);
        segTitle.SetColor(Color.Gold);
        box.Add(segTitle).Left();
        box.Row().SetPadTop(8);

        var checkBoxStyle = skin.Get<CheckBoxStyle>();
        var segCheckRow = new Table();

        _allSegmentsCheckBox = new CheckBox("All Segments", checkBoxStyle);
        _allSegmentsCheckBox.IsChecked = _controller.AllSegments;
        _allSegmentsCheckBox.OnChanged += v =>
        {
            _controller.SetAllSegments(v);
            if (v) _randomSegmentsCheckBox.IsChecked = false;
        };
        segCheckRow.Add(_allSegmentsCheckBox).Left().SetPadRight(20);

        _randomSegmentsCheckBox = new CheckBox("Random Segments", checkBoxStyle);
        _randomSegmentsCheckBox.IsChecked = _controller.RandomSegments;
        _randomSegmentsCheckBox.OnChanged += v =>
        {
            _controller.SetRandomSegments(v);
            if (v) _allSegmentsCheckBox.IsChecked = false;
        };
        segCheckRow.Add(_randomSegmentsCheckBox).Left();

        box.Add(segCheckRow).Left();
        box.Row().SetPadTop(4);

        AddSliderRow(box, sliderStyle, "Min Segments", _controller.MinSegments, 1, Math.Max(1, _controller.SegmentSliderMax),
            v => _controller.SetMinSegments((int)v), out _minSegmentsValue, out _minSegmentsSlider);
        AddSliderRow(box, sliderStyle, "Max Segments", _controller.MaxSegments, 1, Math.Max(1, _controller.SegmentSliderMax),
            v => _controller.SetMaxSegments((int)v), out _maxSegmentsValue, out _maxSegmentsSlider);

        box.Row().SetPadTop(10);

        // ===== MULTIPLE DUNGEONS =====
        var dungeonCountTitle = new Label("Multiple Dungeons", _font28Style);
        dungeonCountTitle.SetColor(Color.Gold);
        box.Add(dungeonCountTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Dungeons", _controller.MinDungeonCount, 1, Math.Max(1, _controller.DungeonCountSliderMax),
            v => _controller.SetMinDungeonCount((int)v), out _minDungeonCountValue, out _minDungeonCountSlider);
        AddSliderRow(box, sliderStyle, "Max Dungeons", _controller.MaxDungeonCount, 1, Math.Max(1, _controller.DungeonCountSliderMax),
            v => _controller.SetMaxDungeonCount((int)v), out _maxDungeonCountValue, out _maxDungeonCountSlider);
        AddSliderRow(box, sliderStyle, "Min Levels/Dng", _controller.MinDungeonLevels, _controller.MinDungeonLevelsMin, _controller.MinDungeonLevelsMax,
            v => _controller.SetMinDungeonLevels((int)v), out _minDungeonLevelsValue, out _minDungeonLevelsSlider);
        AddSliderRow(box, sliderStyle, "Max Levels/Dng", _controller.MaxDungeonLevels, _controller.MaxDungeonLevelsMin, _controller.MaxDungeonLevelsMax,
            v => _controller.SetMaxDungeonLevels((int)v), out _maxDungeonLevelsValue, out _maxDungeonLevelsSlider);
        AddSliderRow(box, sliderStyle, "Min Lvl Gap", _controller.MinLevelSpacing, _controller.MinLevelSpacingMin, _controller.MinLevelSpacingMax,
            v => _controller.SetMinLevelSpacing((int)v), out _minLevelSpacingValue, out _);
        AddSliderRow(box, sliderStyle, "Max Lvl Gap", _controller.MaxLevelSpacing, _controller.MaxLevelSpacingMin, _controller.MaxLevelSpacingMax,
            v => _controller.SetMaxLevelSpacing((int)v), out _maxLevelSpacingValue, out _);

        scroll.SetWidget(box);
        var wrapper = new Table();
        wrapper.Add(scroll).Expand().Fill();
        return wrapper;
    }

    // ──────────────────────────────────────────────────────────────
    //  Middle panel — room types, corridors, doors, junctions,
    //  polygon rooms, spacing & placement
    // ──────────────────────────────────────────────────────────────

    private Table CreateMiddlePanel(Skin skin, NinePatchDrawable border)
    {
        var scroll = new ScrollPane(null);
        scroll.SetScrollingDisabled(true, false);

        var box = new Table();
        box.Pad(9).PadTop(14);
        if (border != null) box.SetBackground(border);
        box.Top().Left();

        var sliderStyle = skin.Get<SliderStyle>();
        var checkBoxStyle = skin.Get<CheckBoxStyle>();
        var textFieldStyle = TextFieldStyle.Create(Color.White, Color.Gold, new Color(80, 80, 120), new Color(30, 30, 40));
        if (_font22Style.Font != null)
            textFieldStyle.Font = _font22Style.Font;

        // ===== MONSTER SPAWNING =====
        var monsterTitle = new Label("Monster Spawning", _font28Style);
        monsterTitle.SetColor(Color.Gold);
        box.Add(monsterTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Base Budget", _controller.MonsterBaseBudget, _controller.MonsterBaseBudgetMin, _controller.MonsterBaseBudgetMax,
            v => _controller.SetMonsterBaseBudget((int)v), out _monsterBaseBudgetValue, out _monsterBaseBudgetSlider);
        AddSliderRow(box, sliderStyle, "Max/Room", _controller.MaxMonstersPerRoom, _controller.MaxMonstersPerRoomMin, _controller.MaxMonstersPerRoomMax,
            v => _controller.SetMaxMonstersPerRoom((int)v), out _maxMonstersPerRoomValue, out _maxMonstersPerRoomSlider);
        AddSliderRow(box, sliderStyle, "Max/Corridor", _controller.MaxMonstersPerCorridor, _controller.MaxMonstersPerCorridorMin, _controller.MaxMonstersPerCorridorMax,
            v => _controller.SetMaxMonstersPerCorridor((int)v), out _maxMonstersPerCorridorValue, out _maxMonstersPerCorridorSlider);
        AddSliderRow(box, sliderStyle, "Max/Level", _controller.MonsterMaxPerLevel, _controller.MonsterMaxPerLevelMin, _controller.MonsterMaxPerLevelMax,
            v => _controller.SetMonsterMaxPerLevel((int)v), out _monsterMaxPerLevelValue, out _monsterMaxPerLevelSlider);

        box.Row().SetPadTop(10);

        // ===== ROOM TYPES =====
        var roomTypesTitle = new Label("Room Types", _font28Style);
        roomTypesTitle.SetColor(Color.Gold);
        box.Add(roomTypesTitle).Left();
        box.Row().SetPadTop(8);

        var roomTypesRow = new Table();

        _cbCircles = new CheckBox("Circles", checkBoxStyle);
        _cbCircles.IsChecked = _controller.EnableCircles;
        _cbCircles.OnChanged += v => _controller.EnableCircles = v;
        roomTypesRow.Add(_cbCircles).Left().SetPadRight(12);

        _cbSquares = new CheckBox("Squares", checkBoxStyle);
        _cbSquares.IsChecked = _controller.EnableSquares;
        _cbSquares.OnChanged += v => _controller.EnableSquares = v;
        roomTypesRow.Add(_cbSquares).Left().SetPadRight(12);

        _cbRects = new CheckBox("Rectangles", checkBoxStyle);
        _cbRects.IsChecked = _controller.EnableRectangles;
        _cbRects.OnChanged += v => _controller.EnableRectangles = v;
        roomTypesRow.Add(_cbRects).Left().SetPadRight(12);

        _cbPolygons = new CheckBox("Polygons", checkBoxStyle);
        _cbPolygons.IsChecked = _controller.EnablePolygons;
        _cbPolygons.OnChanged += v => _controller.EnablePolygons = v;
        roomTypesRow.Add(_cbPolygons).Left();

        box.Add(roomTypesRow).Left();
        box.Row().SetPadTop(10);

        // ===== CORRIDOR PARAMETERS =====
        var corridorTitle = new Label("Corridors", _font28Style);
        corridorTitle.SetColor(Color.Gold);
        box.Add(corridorTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Corridor Len", _controller.MinCorridorLength, _controller.MinCorridorLengthMin, _controller.MinCorridorLengthMax,
            v => _controller.SetMinCorridorLength((int)v), out _minCorridorLengthValue, out _minCorridorLengthSlider);
        AddSliderRow(box, sliderStyle, "Max Corridor Len", _controller.MaxCorridorLength, _controller.MaxCorridorLengthMin, _controller.MaxCorridorLengthMax,
            v => _controller.SetMaxCorridorLength((int)v), out _maxCorridorLengthValue, out _maxCorridorLengthSlider);
        AddSliderRow(box, sliderStyle, "Min Corridor W", _controller.MinCorridorWidth, _controller.MinCorridorWidthMin, _controller.MinCorridorWidthMax,
            v => _controller.SetMinCorridorWidth((int)v), out _minCorridorWidthValue, out _minCorridorWidthSlider);
        AddSliderRow(box, sliderStyle, "Max Corridor W", _controller.MaxCorridorWidth, _controller.MaxCorridorWidthMin, _controller.MaxCorridorWidthMax,
            v => _controller.SetMaxCorridorWidth((int)v), out _maxCorridorWidthValue, out _maxCorridorWidthSlider);

        box.Row().SetPadTop(10);

        // ===== DOOR PARAMETERS =====
        var doorTitle = new Label("Doors", _font28Style);
        doorTitle.SetColor(Color.Gold);
        box.Add(doorTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Doors/Corr", _controller.MinDoorsPerCorridor, _controller.MinDoorsPerCorridorMin, _controller.MinDoorsPerCorridorMax,
            v => _controller.SetMinDoorsPerCorridor((int)v), out _minDoorsPerCorridorValue, out _minDoorsPerCorridorSlider);
        AddSliderRow(box, sliderStyle, "Max Doors/Corr", _controller.MaxDoorsPerCorridor, _controller.MaxDoorsPerCorridorMin, _controller.MaxDoorsPerCorridorMax,
            v => _controller.SetMaxDoorsPerCorridor((int)v), out _maxDoorsPerCorridorValue, out _maxDoorsPerCorridorSlider);
        AddSliderRow(box, sliderStyle, "Min Doors/Room", _controller.MinDoorsPerRoom, _controller.MinDoorsPerRoomMin, _controller.MinDoorsPerRoomMax,
            v => _controller.SetMinDoorsPerRoom((int)v), out _minDoorsPerRoomValue, out _minDoorsPerRoomSlider);
        AddSliderRow(box, sliderStyle, "Max Doors/Room", _controller.MaxDoorsPerRoom, _controller.MaxDoorsPerRoomMin, _controller.MaxDoorsPerRoomMax,
            v => _controller.SetMaxDoorsPerRoom((int)v), out _maxDoorsPerRoomValue, out _maxDoorsPerRoomSlider);
        AddSliderRow(box, sliderStyle, "Min Door Width", _controller.MinDoorWidth, _controller.MinDoorWidthMin, _controller.MinDoorWidthMax,
            v => _controller.SetMinDoorWidth((int)v), out _minDoorWidthValue, out _minDoorWidthSlider);
        AddSliderRow(box, sliderStyle, "Max Door Width", _controller.MaxDoorWidth, _controller.MaxDoorWidthMin, _controller.MaxDoorWidthMax,
            v => _controller.SetMaxDoorWidth((int)v), out _maxDoorWidthValue, out _maxDoorWidthSlider);
        AddSliderRow(box, sliderStyle, "Door Spacing", _controller.MinimumDoorSpacing, _controller.MinimumDoorSpacingMin, _controller.MinimumDoorSpacingMax,
            v => _controller.SetMinimumDoorSpacing((int)v), out _minDoorSpacingValue, out _minDoorSpacingSlider);
        AddSliderRow(box, sliderStyle, "Locked Doors %", _controller.LockedDoorPercent, _controller.LockedDoorPercentMin, _controller.LockedDoorPercentMax,
            v => _controller.SetLockedDoorPercent((int)v), out _lockedDoorPercentValue, out _lockedDoorPercentSlider);

        // Door swing mode dropdown
        box.Row().SetPadTop(4);
        var swingModeRow = new Table();
        var swingModeLabel = new Label("Swing Mode:", _font22Style);
        swingModeLabel.SetColor(Color.LightGray);
        swingModeRow.Add(swingModeLabel).Left().SetPadRight(10);

        _doorSwingModeSelectBox = new SelectBox<string>(skin);
        _doorSwingModeSelectBox.SetItems("Swing Both Ways", "Swing One Way", "Random");
        _doorSwingModeSelectBox.SetSelectedIndex((int)_controller.DoorSwingMode);
        _doorSwingModeSelectBox.OnChanged = _ =>
        {
            var idx = _doorSwingModeSelectBox.GetSelectedIndex();
            _controller.SetDoorSwingMode((CoreGameEngine.Doors.DoorSwingMode)idx);
        };
        swingModeRow.Add(_doorSwingModeSelectBox).SetMinWidth(200).Left();
        box.Add(swingModeRow).Left();

        box.Row().SetPadTop(10);

        // ===== JUNCTION PARAMETERS =====
        var junctionTitle = new Label("Junctions", _font28Style);
        junctionTitle.SetColor(Color.Gold);
        box.Add(junctionTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Junction/Room %", _controller.JunctionRoomChancePercent, 0, 100,
            v => _controller.SetJunctionRoomChancePercent((int)v), out _junctionRoomChanceValue, out _junctionRoomChanceSlider);

        box.Row().SetPadTop(4);
        var junctionLinkedTitle = new Label("Junction Type % (must sum to 100)", _font22Style);
        junctionLinkedTitle.SetColor(Color.LightGray);
        box.Add(junctionLinkedTitle).Left();
        box.Row().SetPadTop(4);

        AddSliderRow(box, sliderStyle, "Cross %", _controller.CrossJunctionPercent, 0, 100,
            v => { _controller.SetCrossJunctionPercent((int)v); UpdateJunctionTotal(); }, out _crossJunctionValue, out _crossJunctionSlider);
        AddSliderRow(box, sliderStyle, "T-Junction %", _controller.TJunctionPercent, 0, 100,
            v => { _controller.SetTJunctionPercent((int)v); UpdateJunctionTotal(); }, out _tJunctionValue, out _tJunctionSlider);
        AddSliderRow(box, sliderStyle, "Right Turn %", _controller.RightTurnPercent, 0, 100,
            v => { _controller.SetRightTurnPercent((int)v); UpdateJunctionTotal(); }, out _rightTurnValue, out _rightTurnSlider);
        AddSliderRow(box, sliderStyle, "Left Turn %", _controller.LeftTurnPercent, 0, 100,
            v => { _controller.SetLeftTurnPercent((int)v); UpdateJunctionTotal(); }, out _leftTurnValue, out _leftTurnSlider);
        AddSliderRow(box, sliderStyle, "Dead End %", _controller.DeadEndPercent, 0, 100,
            v => { _controller.SetDeadEndPercent((int)v); UpdateJunctionTotal(); }, out _deadEndValue, out _deadEndSlider);

        _junctionTotalLabel = new Label($"Total: {_controller.JunctionPercentTotal}%", _font22Style);
        _junctionTotalLabel.SetColor(_controller.JunctionPercentTotal == 100 ? Color.LightGreen : Color.Red);
        box.Add(_junctionTotalLabel).Left();
        box.Row().SetPadTop(4);

        box.Row().SetPadTop(10);

        // ===== POLYGON PARAMETERS =====
        var polyTitle = new Label("Polygon Rooms", _font28Style);
        polyTitle.SetColor(Color.Gold);
        box.Add(polyTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Vertices", _controller.MinPolygonVertices, _controller.MinPolygonVerticesMin, _controller.MinPolygonVerticesMax,
            v => _controller.SetMinPolygonVertices((int)v), out _minPolygonVerticesValue, out _minPolygonVerticesSlider);
        AddSliderRow(box, sliderStyle, "Max Vertices", _controller.MaxPolygonVertices, _controller.MaxPolygonVerticesMin, _controller.MaxPolygonVerticesMax,
            v => _controller.SetMaxPolygonVertices((int)v), out _maxPolygonVerticesValue, out _maxPolygonVerticesSlider);

        box.Row().SetPadTop(10);

        // ===== SPACING & PLACEMENT =====
        var spacingTitle = new Label("Spacing & Placement", _font28Style);
        spacingTitle.SetColor(Color.Gold);
        box.Add(spacingTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Structure Spacing", _controller.MinimumStructureSpacing, _controller.MinimumStructureSpacingMin, _controller.MinimumStructureSpacingMax,
            v => _controller.SetMinimumStructureSpacing((int)v), out _minStructureSpacingValue, out _minStructureSpacingSlider);
        AddSliderRow(box, sliderStyle, "Place Attempts", _controller.MaxPlacementAttempts, _controller.MaxPlacementAttemptsMin, _controller.MaxPlacementAttemptsMax,
            v => _controller.SetMaxPlacementAttempts((int)v), out _maxPlacementAttemptsValue, out _maxPlacementAttemptsSlider);

        // Dungeon Seed text field
        box.Row().SetPadTop(4);
        var seedRow = new Table();
        var seedLabel = new Label("Dungeon Seed:", _font22Style);
        seedLabel.SetColor(Color.LightGray);
        seedRow.Add(seedLabel).Width(150).Right().SetPadRight(8);
        _dungeonSeedField = new TextField(_controller.DungeonSeed.ToString(), textFieldStyle);
        _dungeonSeedField.SetMaxLength(12);
        seedRow.Add(_dungeonSeedField).Width(140).SetPadRight(8);
        var regenSeedBtn = new AtlasTextButton("Regen", _buttonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
        regenSeedBtn.SetTextPadding(8f, 2f);
        regenSeedBtn.OnClicked += _ =>
        {
            var newSeed = Environment.TickCount;
            _controller.SetDungeonSeed(newSeed);
            _dungeonSeedField?.SetText(newSeed.ToString());
        };
        seedRow.Add(regenSeedBtn).SetMinWidth(80).SetMinHeight(30).Left();
        box.Add(seedRow).SetExpandX().Fill().Left();

        // Stair chance slider
        box.Row().SetPadTop(4);
        AddSliderRow(box, sliderStyle, "Stair Chance %", _controller.StairChancePercent, 1, 100,
            v => _controller.SetStairChancePercent((int)v), out _stairChanceValue, out _stairChanceSlider);

        scroll.SetWidget(box);
        var wrapper2 = new Table();
        wrapper2.Add(scroll).Expand().Fill();
        return wrapper2;
    }

    // ──────────────────────────────────────────────────────────────
    //  Right panel — preview area
    // ──────────────────────────────────────────────────────────────

    private Table CreatePreviewPanel(Skin skin, NinePatchDrawable border, TextButtonStyle buttonStyle)
    {
        var box = new Table();
        box.Pad(9).PadTop(14);
        if (border != null) box.SetBackground(border);
        box.Top();

        // Title
        var previewTitle = new Label("Dungeon Preview", _font28Style);
        previewTitle.SetColor(Color.Gold);
        box.Add(previewTitle).Left();
        box.Row().SetPadTop(8);

        // Controls row: planet selector + Z nav
        var controlsRow = new Table();

        var planetLabel = new Label("Planet:", _font22Style);
        planetLabel.SetColor(Color.LightGray);
        controlsRow.Add(planetLabel).Left().SetPadRight(8);

        _planetSelectBox = new SelectBox<string>(skin);
        _planetSelectBox.SetItems("(click Preview)");
        _planetSelectBox.OnChanged = OnPlanetChanged;
        controlsRow.Add(_planetSelectBox).SetMinWidth(200).Left().SetPadRight(20);

        _downBtn = new AtlasTextButton("Down", buttonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
        _downBtn.SetTextPadding(8f, 2f);
        _downBtn.OnClicked += _ => StepZ(-1);
        controlsRow.Add(_downBtn).SetMinWidth(100).SetMinHeight(30).Left().SetPadRight(8);

        _upBtn = new AtlasTextButton("Up", buttonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
        _upBtn.SetTextPadding(8f, 2f);
        _upBtn.OnClicked += _ => StepZ(1);
        controlsRow.Add(_upBtn).SetMinWidth(100).SetMinHeight(30).Left().SetPadRight(12);

        _previewZLabel = new Label("Z: -", _font22Style);
        _previewZLabel.SetColor(Color.Yellow);
        controlsRow.Add(_previewZLabel).Width(300).Left();

        box.Add(controlsRow).Left().SetExpandX().Fill();
        box.Row().SetPadTop(4);

        // Dungeon selector row
        var dungeonRow = new Table();

        var dungeonLabel = new Label("Dungeon:", _font22Style);
        dungeonLabel.SetColor(Color.LightGray);
        dungeonRow.Add(dungeonLabel).Left().SetPadRight(8);

        _dungeonSelectBox = new SelectBox<string>(skin);
        _dungeonSelectBox.SetItems("(all)");
        _dungeonSelectBox.OnChanged = OnDungeonChanged;
        dungeonRow.Add(_dungeonSelectBox).SetMinWidth(200).Left().SetPadRight(20);

        var resetViewBtn = new AtlasTextButton("Reset View", buttonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
        resetViewBtn.SetTextPadding(8f, 2f);
        resetViewBtn.OnClicked += _ => ResetPreviewView();
        dungeonRow.Add(resetViewBtn).SetMinWidth(120).SetMinHeight(30).Left();

        box.Add(dungeonRow).Left().SetExpandX().Fill();
        box.Row().SetPadTop(4);

        // Info label
        _previewInfoLabel = new Label("Click Preview to generate", _font22Style);
        _previewInfoLabel.SetColor(Color.LightGray);
        _previewInfoLabel.SetWrap(true);
        box.Add(_previewInfoLabel).SetExpandX().Fill().Left();
        box.Row().SetPadTop(4);

        // Tile legend (matches in-game dungeon renderer colors)
        box.Add(CreatePreviewLegend()).Left().SetExpandX().Fill();
        box.Row().SetPadTop(4);

        // Preview image (placeholder)
        _previewTexture = CreateBlankTexture(PreviewResolution, PreviewResolution);
        _previewImage = new Image(new SpriteDrawable(new Sprite(_previewTexture)));
        _previewImage.SetScaling(Scaling.Fit);
        _previewImage.SetAlignment(Align.Center);
        box.Add(_previewImage).Expand().Fill();

        return box;
    }

    // ──────────────────────────────────────────────────────────────
    //  Helpers for slider / text field / checkbox rows
    // ──────────────────────────────────────────────────────────────

    private void AddTextFieldRow(Table parent, TextFieldStyle style, string label, string initialValue, out TextField field)
    {
        var row = new Table();

        var nameLabel = new Label(label, _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(140).Right().SetPadRight(10);

        field = new TextField(initialValue, style);
        field.SetMaxLength(40);
        row.Add(field).Width(300).SetPadRight(10);

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(4);
    }

    private void AddSliderRow(Table parent, SliderStyle sliderStyle, string label, int initialValue, int min, int max, Action<float> onChanged, out Label valueLabel, Func<int, string> formatter = null)
    {
        AddSliderRow(parent, sliderStyle, label, initialValue, min, max, onChanged, out valueLabel, out _, formatter);
    }

    private void AddSliderRow(Table parent, SliderStyle sliderStyle, string label, int initialValue, int min, int max, Action<float> onChanged, out Label valueLabel, out FineSlider slider, Func<int, string> formatter = null)
    {
        var row = new Table();

        var nameLabel = new Label(label + ":", _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(150).Right().SetPadRight(8);

        slider = new FineSlider(min, max, sliderStyle, _buttonStyle);
        slider.SetValue(initialValue);
        row.Add(slider).SetExpandX().Fill().SetPadRight(8);

        var displayText = formatter != null ? formatter(initialValue) : initialValue.ToString();
        valueLabel = new Label(displayText, _font22Style);
        valueLabel.SetColor(Color.Yellow);
        row.Add(valueLabel).Width(50).Left();

        var capturedLabel = valueLabel;
        slider.OnChanged += value =>
        {
            var intValue = (int)value;
            capturedLabel.SetText(formatter != null ? formatter(intValue) : intValue.ToString());
            onChanged(intValue);
        };

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(4);
    }

    // ──────────────────────────────────────────────────────────────
    //  Dynamic slider range updates
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Called when <see cref="GenerationController.OnDerivedBoundsChanged"/> fires.
    /// Updates the min/max of all dynamic-bound sliders and refreshes their value labels.
    /// </summary>
    private void RefreshDynamicSliders()
    {
        UpdateSliderRange(_minLevelSlider, _minLevelValue, _controller.LevelSliderMin, _controller.LevelSliderMax, _controller.MinLevel);
        UpdateSliderRange(_maxLevelSlider, _maxLevelValue, _controller.LevelSliderMin, _controller.LevelSliderMax, _controller.MaxLevel);

        var segMax = Math.Max(1, _controller.SegmentSliderMax);
        UpdateSliderRange(_minSegmentsSlider, _minSegmentsValue, 1, segMax, _controller.MinSegments);
        UpdateSliderRange(_maxSegmentsSlider, _maxSegmentsValue, 1, segMax, _controller.MaxSegments);

        var dungeonMax = Math.Max(1, _controller.DungeonCountSliderMax);
        UpdateSliderRange(_minDungeonCountSlider, _minDungeonCountValue, 1, dungeonMax, _controller.MinDungeonCount);
        UpdateSliderRange(_maxDungeonCountSlider, _maxDungeonCountValue, 1, dungeonMax, _controller.MaxDungeonCount);
    }

    private static void UpdateSliderRange(FineSlider slider, Label valueLabel, int min, int max, int currentValue)
    {
        if (slider is null) return;
        (min, max) = DungeonGenerationScenePolicy.NormalizeSliderBounds(min, max);
        slider.SetMinMax(min, max);
        slider.SetValue(currentValue);
        valueLabel?.SetText(DungeonGenerationScenePolicy.FormatSliderValue(currentValue));
    }

    private void UpdateJunctionTotal()
    {
        if (_junctionTotalLabel == null) return;
        var total = _controller.JunctionPercentTotal;
        _junctionTotalLabel.SetText(DungeonGenerationScenePolicy.FormatJunctionTotalLabel(total));
        _junctionTotalLabel.SetColor(DungeonGenerationScenePolicy.ResolveJunctionTotalColor(total));
    }

    // ──────────────────────────────────────────────────────────────
    //  Preview generation and rendering
    // ──────────────────────────────────────────────────────────────

    private void RunPreview()
    {
        ApplyRegionNames();
        var seed = Environment.TickCount;

        _previewInfoLabel?.SetText("Generating...");
        _previewData = _controller.GeneratePreview(seed);

        // Populate planet dropdown
        var names = new List<string>();
        foreach (var p in _previewData.Planets)
            names.Add(p.Name);
        _planetSelectBox?.SetItems(names);

        _previewPlanetIndex = 0;
        if (_previewData.Planets.Count > 0)
        {
            // Start at the first dungeon level Z if available, otherwise sphere centre
            var layout = _previewData.Planets[0].Layout;
            if (layout.Levels.Count > 0)
                _previewAbsZ = layout.Levels[0].AbsZ;
            else
                _previewAbsZ = _previewData.GetCenterAbsZ(0);

            (_previewMinZ, _previewMaxZ) = _previewData.GetZRange(0);
        }

        // Reset zoom/pan and populate dungeon dropdown
        _previewZoom = 1f;
        _previewPanX = 0;
        _previewPanY = 0;
        _selectedDungeonIndex = -1;
        _entranceHighlightTimer = 0;
        PopulateDungeonDropdown();

        UpdatePreviewImage();
    }

    private void OnPlanetChanged(string selected)
    {
        if (_previewData == null) return;

        for (var i = 0; i < _previewData.Planets.Count; i++)
        {
            if (_previewData.Planets[i].Name == selected)
            {
                _previewPlanetIndex = i;
                (_previewMinZ, _previewMaxZ) = _previewData.GetZRange(i);

                var layout = _previewData.Planets[i].Layout;
                if (layout.Levels.Count > 0)
                    _previewAbsZ = layout.Levels[0].AbsZ;
                else
                    _previewAbsZ = _previewData.GetCenterAbsZ(i);

                // Reset zoom/pan and repopulate dungeon dropdown
                _previewZoom = 1f;
                _previewPanX = 0;
                _previewPanY = 0;
                _selectedDungeonIndex = -1;
                _entranceHighlightTimer = 0;
                PopulateDungeonDropdown();

                UpdatePreviewImage();
                return;
            }
        }
    }

    private void StepZ(int delta)
    {
        if (_previewData == null) return;

        _previewAbsZ = DungeonGenerationScenePolicy.ClampPreviewZ(_previewAbsZ + delta, _previewMinZ, _previewMaxZ);
        UpdatePreviewImage();
    }

    private void OnDungeonChanged(string selected)
    {
        if (_previewData == null || _previewPlanetIndex < 0 || _previewPlanetIndex >= _previewData.Planets.Count)
            return;

        if (selected == "(all)")
        {
            _selectedDungeonIndex = -1;
            _entranceHighlightTimer = 0;
            return;
        }

        // Parse dungeon index from "Dungeon 0", "Dungeon 1", etc.
        var parts = selected.Split(' ');
        if (parts.Length < 2 || !int.TryParse(parts[^1], out var dungeonIndex))
            return;

        _selectedDungeonIndex = dungeonIndex;

        var layout = _previewData.Planets[_previewPlanetIndex].Layout;

        // Find the entrance for this dungeon
        var entry = layout.SurfaceEntries.FirstOrDefault(e => e.DungeonIndex == dungeonIndex);
        if (entry != default)
        {
            // Navigate to the first level Z for this dungeon
            var firstLevel = layout.Levels.FirstOrDefault(l => l.DungeonIndex == dungeonIndex);
            if (firstLevel != default)
                _previewAbsZ = firstLevel.AbsZ;
            else
                _previewAbsZ = entry.AbsZ;

            _previewAbsZ = DungeonGenerationScenePolicy.ClampPreviewZ(_previewAbsZ, _previewMinZ, _previewMaxZ);

            // Set up entrance highlight
            _entranceHighlightAbsX = entry.AbsX;
            _entranceHighlightAbsY = entry.AbsY;
            _entranceHighlightTimer = EntranceHighlightDuration;
        }

        UpdatePreviewImage();
    }

    private void ResetPreviewView()
    {
        _previewZoom = 1f;
        _previewPanX = 0;
        _previewPanY = 0;
        _isDragging = false;
        _entranceHighlightTimer = 0;
        UpdatePreviewImage();
    }

    private void PopulateDungeonDropdown()
    {
        if (_dungeonSelectBox == null) return;

        var items = new List<string> { "(all)" };
        if (_previewData != null && _previewPlanetIndex >= 0 && _previewPlanetIndex < _previewData.Planets.Count)
        {
            var layout = _previewData.Planets[_previewPlanetIndex].Layout;
            foreach (var d in layout.Dungeons)
                items.Add($"Dungeon {d.Index}");
        }
        _dungeonSelectBox.SetItems(items);
    }

    private Table CreatePreviewLegend()
    {
        var legendTable = new Table();
        legendTable.Left().PadTop(2);

        var entries = new (Color Color, string Label)[]
        {
            (new Color(80, 80, 80),   "Rock"),
            (new Color(128, 0, 200),  "Floor"),
            (new Color(220, 50, 50),  "Shaft"),
            (Color.White,             "Stairs"),
            (new Color(30, 160, 60),  "Room"),
            (new Color(100, 180, 220),"Corridor"),
            (new Color(160, 100, 40), "Door"),
            (new Color(255, 105, 180),"Cross"),
            (new Color(255, 220, 50), "T-Junc"),
            (new Color(255, 140, 0),  "R-Turn"),
            (new Color(0, 0, 139),    "L-Turn"),
            (new Color(180, 30, 30),  "Dead End"),
            (new Color(200, 200, 255),"Stair Junc"),
        };

        const int perRow = 7;
        for (var i = 0; i < entries.Length; i++)
        {
            if (i > 0 && i % perRow == 0)
                legendTable.Row().SetPadTop(3);

            var (color, label) = entries[i];
            var swatch = new Image(new SpriteDrawable(new Sprite(_px)));
            swatch.SetColor(color);
            legendTable.Add(swatch).Width(12).Height(12).SetPadRight(3).SetPadLeft(i % perRow == 0 ? 0 : 8);
            var lbl = new Label(label, _font22Style);
            lbl.SetColor(Color.LightGray);
            legendTable.Add(lbl).Left();
        }

        return legendTable;
    }

    private void UpdatePreviewImage()
    {
        if (_previewData == null || _previewData.Planets.Count == 0) return;

        var planet = _previewData.Planets[_previewPlanetIndex];
        var sphere = planet.Shape;
        var diameter = sphere.Radius * 2;
        var viewDiameter = diameter / _previewZoom;
        var viewCenterX = sphere.CenterX + _previewPanX;
        var viewCenterY = sphere.CenterY + _previewPanY;

        var tileTypes = _previewData.ComputeZSliceTileTypes(
            _previewPlanetIndex, _previewAbsZ, PreviewResolution,
            viewCenterX, viewCenterY, viewDiameter);

        // Render tile types to pixel data using the same colors as the in-game dungeon renderer
        var pixels = new Color[PreviewResolution * PreviewResolution];
        var dugAtZ = 0;
        var stairsAtZ = 0;
        for (var i = 0; i < tileTypes.Length; i++)
        {
            var t = tileTypes[i];
            if (t != VoxelTileType.Rock && t != VoxelTileType.OutsideSphere) dugAtZ++;
            if (t == VoxelTileType.Stairs) stairsAtZ++;
            pixels[i] = t switch
            {
                VoxelTileType.OutsideSphere      => Color.Black,
                VoxelTileType.Rock               => new Color(80, 80, 80),
                VoxelTileType.Floor              => new Color(128, 0, 200),
                VoxelTileType.Shaft              => new Color(220, 50, 50),
                VoxelTileType.Stairs             => Color.White,
                VoxelTileType.Room               => new Color(30, 160, 60),
                VoxelTileType.Corridor           => new Color(100, 180, 220),
                VoxelTileType.Door               => new Color(160, 100, 40),
                VoxelTileType.JunctionCross      => new Color(255, 105, 180),
                VoxelTileType.JunctionT          => new Color(255, 220, 50),
                VoxelTileType.JunctionRight      => new Color(255, 140, 0),
                VoxelTileType.JunctionLeft       => new Color(0, 0, 139),
                VoxelTileType.JunctionDeadEnd    => new Color(180, 30, 30),
                VoxelTileType.JunctionEntrance   => Color.White,
                VoxelTileType.JunctionStairs     => new Color(200, 200, 255),
                VoxelTileType.JunctionRoomStairs => new Color(200, 200, 255),
                _                                => new Color(50, 50, 50),
            };
        }

        // Draw entrance highlight red box
        if (_entranceHighlightTimer > 0)
        {
            _entranceHighlightTimer -= Time.DeltaTime;
            var minWorldX = viewCenterX - viewDiameter / 2;
            var minWorldY = viewCenterY - viewDiameter / 2;
            var tileSize = viewDiameter / PreviewResolution;

            // Convert entrance abs tile coordinates to world coordinates
            var entWorldX = _entranceHighlightAbsX / (double)_previewData.SegmentSize;
            var entWorldY = _entranceHighlightAbsY / (double)_previewData.SegmentSize;

            // Convert to pixel coordinates
            var px = (int)((entWorldX - minWorldX) / tileSize);
            var py = (int)((entWorldY - minWorldY) / tileSize);

            // Draw a hollow red box (8 pixel radius)
            var boxRadius = Math.Max(3, (int)(8 / _previewZoom * _previewZoom));
            var highlightColor = new Color(255, 40, 40);
            for (var side = -boxRadius; side <= boxRadius; side++)
            {
                SetPixelSafe(pixels, px + side, py - boxRadius, highlightColor);
                SetPixelSafe(pixels, px + side, py + boxRadius, highlightColor);
                SetPixelSafe(pixels, px - boxRadius, py + side, highlightColor);
                SetPixelSafe(pixels, px + boxRadius, py + side, highlightColor);
            }
        }

        // Update or recreate the texture
        if (_previewTexture == null || _previewTexture.Width != PreviewResolution)
            _previewTexture = CreateBlankTexture(PreviewResolution, PreviewResolution);

        _previewTexture.SetData(pixels);

        // Update labels
        _previewZLabel?.SetText($"Z: {_previewAbsZ}  ({_previewMinZ} to {_previewMaxZ})");

        var levelMatch = "";
        foreach (var level in planet.Layout.Levels)
        {
            if (Math.Abs(level.AbsZ - _previewAbsZ) <= 1)
            {
                levelMatch = $"  [Level {level.Index}]";
                break;
            }
        }

        var zoomLabel = _previewZoom > 1.01f || _previewZoom < 0.99f ? $"  Zoom={_previewZoom:F1}x" : "";
        _previewInfoLabel?.SetText($"{planet.Name}  R={planet.Shape.Radius:F1}  " +
            $"Dungeons={planet.Layout.Dungeons.Count}  Rooms={planet.Layout.Rooms.Count}  Levels={planet.Layout.Levels.Count}  " +
            $"Dug tiles={dugAtZ}  Stairs={stairsAtZ}{levelMatch}{zoomLabel}");
    }

    private void SetPixelSafe(Color[] pixels, int x, int y, Color color)
    {
        if (x >= 0 && x < PreviewResolution && y >= 0 && y < PreviewResolution)
            pixels[y * PreviewResolution + x] = color;
    }

    private Texture2D CreateBlankTexture(int w, int h)
    {
        var tex = new Texture2D(Core.GraphicsDevice, w, h);
        var blank = new Color[w * h];
        Array.Fill(blank, Color.Black);
        tex.SetData(blank);
        return tex;
    }

    // ──────────────────────────────────────────────────────────────
    //  Game start actions
    // ──────────────────────────────────────────────────────────────

    private void StartGame()
    {
        ApplyRegionNames();
        var request = _controller.BuildGameStartRequest(_characterId, Environment.TickCount);
        _onComplete(request);
    }

    private void Launch3DExplore()
    {
        ApplyRegionNames();
        var config = _controller.BuildConfig(Environment.TickCount);
        _onExplore3D?.Invoke(config);
    }

    private void ApplyRegionNames()
    {
        _controller.GalaxyName = _galaxyNameField?.GetText() ?? _controller.GalaxyName;
        _controller.SolarSystemName = _solarSystemNameField?.GetText() ?? _controller.SolarSystemName;
        _controller.CelestialBodyName = _celestialBodyNameField?.GetText() ?? _controller.CelestialBodyName;
        _controller.DungeonName = _dungeonNameField?.GetText() ?? _controller.DungeonName;

        if (int.TryParse(_dungeonSeedField?.GetText(), out var seedVal))
            _controller.SetDungeonSeed(seedVal);
    }

    // ──────────────────────────────────────────────────────────────
    //  Preset management
    // ──────────────────────────────────────────────────────────────

    private void LoadPresets()
    {
        try
        {
            var doc = Task.Run(() => _storage.LoadPresetsAsync()).GetAwaiter().GetResult();
            _presets = doc.Presets;
        }
        catch (Exception ex)
        {
            Debug.Error($"Failed to load presets: {ex.Message}");
            _presets = [];
        }
        RefreshPresetDropdown();
    }

    private void SavePresets()
    {
        try
        {
            Task.Run(() => _storage.SavePresetsAsync(new DungeonPresetsDocument { Presets = _presets })).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Debug.Error($"Failed to save presets: {ex.Message}");
        }
    }

    private void RefreshPresetDropdown()
    {
        if (_presetSelectBox == null) return;

        if (_presets.Count == 0)
        {
            _presetSelectBox.SetItems("(no presets)");
            return;
        }

        _presetSelectBox.SetItems(_presets.Select(p => p.Name).ToArray());
        _presetSelectBox.SetSelectedIndex(0);
    }

    private void OnPresetSelected()
    {
        if (_presets.Count == 0) return;

        var selected = _presetSelectBox?.GetSelected();
        if (selected == null) return;

        var preset = _presets.FirstOrDefault(p => p.Name == selected);
        if (preset != null)
            ApplyPresetToUI(preset);
    }

    private void AddPreset()
    {
        var name = _presetNameField?.GetText()?.Trim();
        if (!DungeonGenerationScenePolicy.IsPresetNameValid(name)) return;

        ApplyRegionNames();

        // Replace existing preset with same name, or append
        var existing = _presets.FindIndex(p => p.Name == name);
        var preset = _controller.CapturePreset(name);
        if (existing >= 0)
            _presets[existing] = preset;
        else
            _presets.Add(preset);

        SavePresets();
        RefreshPresetDropdown();

        // Select the newly added preset
        var idx = _presets.FindIndex(p => p.Name == name);
        if (idx >= 0) _presetSelectBox?.SetSelectedIndex(idx);
    }

    private void DeleteSelectedPreset()
    {
        if (_presets.Count == 0) return;

        var selected = _presetSelectBox?.GetSelected();
        if (selected == null) return;

        _presets.RemoveAll(p => p.Name == selected);
        SavePresets();
        RefreshPresetDropdown();
    }

    private void UpdateSelectedPreset()
    {
        if (_presets.Count == 0) return;

        var selected = _presetSelectBox?.GetSelected();
        if (selected == null) return;

        var idx = _presets.FindIndex(p => p.Name == selected);
        if (idx < 0) return;

        ApplyRegionNames();
        _presets[idx] = _controller.CapturePreset(selected);
        SavePresets();
        RefreshPresetDropdown();

        // Re-select the updated preset
        var newIdx = _presets.FindIndex(p => p.Name == selected);
        if (newIdx >= 0) _presetSelectBox?.SetSelectedIndex(newIdx);
    }

    private void ApplyPresetToUI(DungeonGenerationPreset preset)
    {
        // Apply to controller (fires OnDerivedBoundsChanged once, which updates dynamic slider ranges)
        _controller.ApplyPreset(preset);

        // Non-dynamic sliders
        _segmentSizeSlider?.SetValue(preset.SegmentSizeIndex);
        _minPlanetSizeSlider?.SetValue(preset.MinPlanetSize);
        _maxPlanetSizeSlider?.SetValue(preset.MaxPlanetSize);
        _roomCountSlider?.SetValue(preset.RoomCount);
        _minRoomCountSlider?.SetValue(preset.MinRoomCount);
        _minRoomSizeSlider?.SetValue(preset.MinRoomSize);
        _maxRoomSizeSlider?.SetValue(preset.MaxRoomSize);
        _minRoomSpacingSlider?.SetValue(preset.MinRoomSpacing);
        _maxRoomSpacingSlider?.SetValue(preset.MaxRoomSpacing);
        _minPassageSlider?.SetValue(preset.MinPassageWidth);
        _maxPassageSlider?.SetValue(preset.MaxPassageWidth);
        _minDungeonLevelsSlider?.SetValue(preset.MinDungeonLevels);
        _maxDungeonLevelsSlider?.SetValue(preset.MaxDungeonLevels);

        // Dynamic sliders (ranges already updated by RefreshDynamicSliders via OnDerivedBoundsChanged)
        _minLevelSlider?.SetValue(preset.MinLevel);
        _maxLevelSlider?.SetValue(preset.MaxLevel);
        _minSegmentsSlider?.SetValue(preset.MinSegments);
        _maxSegmentsSlider?.SetValue(preset.MaxSegments);
        _minDungeonCountSlider?.SetValue(preset.MinDungeonCount);
        _maxDungeonCountSlider?.SetValue(preset.MaxDungeonCount);

        // Checkboxes
        if (_allSegmentsCheckBox != null) _allSegmentsCheckBox.IsChecked = preset.AllSegments;
        if (_randomSegmentsCheckBox != null) _randomSegmentsCheckBox.IsChecked = preset.RandomSegments;
        if (_cbCircles != null) _cbCircles.IsChecked = preset.EnableCircles;
        if (_cbSquares != null) _cbSquares.IsChecked = preset.EnableSquares;
        if (_cbRects != null) _cbRects.IsChecked = preset.EnableRectangles;
        if (_cbPolygons != null) _cbPolygons.IsChecked = preset.EnablePolygons;

        // Text fields
        _galaxyNameField?.SetText(preset.GalaxyName);
        _solarSystemNameField?.SetText(preset.SolarSystemName);
        _celestialBodyNameField?.SetText(preset.CelestialBodyName);
        _dungeonNameField?.SetText(preset.DungeonName);

        // New corridor/junction/door/polygon/spacing sliders
        _minCorridorLengthSlider?.SetValue(preset.MinCorridorLength);
        _maxCorridorLengthSlider?.SetValue(preset.MaxCorridorLength);
        _minCorridorWidthSlider?.SetValue(preset.MinCorridorWidth);
        _maxCorridorWidthSlider?.SetValue(preset.MaxCorridorWidth);
        _junctionRoomChanceSlider?.SetValue(preset.JunctionRoomChancePercent);
        _crossJunctionSlider?.SetValue(preset.CrossJunctionPercent);
        _tJunctionSlider?.SetValue(preset.TJunctionPercent);
        _rightTurnSlider?.SetValue(preset.RightTurnPercent);
        _leftTurnSlider?.SetValue(preset.LeftTurnPercent);
        _deadEndSlider?.SetValue(preset.DeadEndPercent);
        _minDoorsPerCorridorSlider?.SetValue(preset.MinDoorsPerCorridor);
        _maxDoorsPerCorridorSlider?.SetValue(preset.MaxDoorsPerCorridor);
        _minDoorsPerRoomSlider?.SetValue(preset.MinDoorsPerRoom);
        _maxDoorsPerRoomSlider?.SetValue(preset.MaxDoorsPerRoom);
        _minDoorWidthSlider?.SetValue(preset.MinDoorWidth);
        _maxDoorWidthSlider?.SetValue(preset.MaxDoorWidth);
        _minDoorSpacingSlider?.SetValue(preset.MinimumDoorSpacing);
        _lockedDoorPercentSlider?.SetValue(preset.LockedDoorPercent);
        _doorSwingModeSelectBox?.SetSelectedIndex(System.Math.Clamp(preset.DoorSwingMode, 0, 2));
        _minPolygonVerticesSlider?.SetValue(preset.MinPolygonVertices);
        _maxPolygonVerticesSlider?.SetValue(preset.MaxPolygonVertices);
        _minStructureSpacingSlider?.SetValue(preset.MinimumStructureSpacing);
        _maxPlacementAttemptsSlider?.SetValue(preset.MaxPlacementAttempts);
        _stairChanceSlider?.SetValue(preset.StairChancePercent);
        _dungeonSeedField?.SetText(preset.DungeonSeed.ToString());
        _monsterBaseBudgetSlider?.SetValue(preset.MonsterBaseBudget);
        _maxMonstersPerRoomSlider?.SetValue(preset.MaxMonstersPerRoom);
        _maxMonstersPerCorridorSlider?.SetValue(preset.MaxMonstersPerCorridor);
        _monsterMaxPerLevelSlider?.SetValue(preset.MonsterMaxPerLevel);
        UpdateJunctionTotal();
    }

    // ──────────────────────────────────────────────────────────────
    //  Layout Inspector popup
    // ──────────────────────────────────────────────────────────────

    private void ShowLayoutInspector()
    {
        if (_previewData == null || _previewData.Planets.Count == 0)
            return;

        CloseLayoutInspector();

        var planet = _previewData.Planets[_previewPlanetIndex];
        var layout = planet.Layout;

        var windowStyle = new WindowStyle
        {
            TitleFont = _font28Style.Font ?? Graphics.Instance.BitmapFont,
            TitleFontColor = Color.Gold,
            Background = new PrimitiveDrawable(new Color(20, 20, 30), 6f, 6f),
            StageBackground = new PrimitiveDrawable(new Color(0, 0, 0, 150))
        };

        _inspectorWindow = new Window("Dungeon Inspector", windowStyle);
        _inspectorWindow.SetMovable(true);
        _inspectorWindow.SetResizable(true);
        _inspectorWindow.PadTop(40).Pad(10);

        var treeStyle = new TreeStyle
        {
            Plus = new PrimitiveDrawable(10, 10, Color.LightGreen),
            Minus = new PrimitiveDrawable(10, 10, Color.Orange),
            Selection = new PrimitiveDrawable(new Color(60, 60, 100)),
            Over = new PrimitiveDrawable(new Color(40, 40, 70))
        };

        var tree = new Tree(treeStyle);
        tree.SetYSpacing(4);
        tree.SetPadding(4);

        // Planet root
        var planetNode = MakeNode($"{planet.Name}  (R={planet.Shape.Radius:F1})", Color.White);
        tree.Add(planetNode);

        // Summary
        var summaryNode = MakeNode("Summary", Color.Gold);
        planetNode.Add(summaryNode);
        summaryNode.Add(MakeLeaf($"Dungeons: {layout.Dungeons.Count}"));
        summaryNode.Add(MakeLeaf($"Levels: {layout.Levels.Count}"));
        summaryNode.Add(MakeLeaf($"Rooms: {layout.Rooms.Count}"));
        summaryNode.Add(MakeLeaf($"Corridors: {layout.Corridors.Count}"));
        summaryNode.Add(MakeLeaf($"Junctions: {layout.Junctions.Count}"));
        summaryNode.Add(MakeLeaf($"Doors: {layout.Doors.Count}"));
        summaryNode.Add(MakeLeaf($"Surface Entries: {layout.SurfaceEntries.Count}"));
        summaryNode.Add(MakeLeaf($"Allocated Segments: {layout.AllocatedSegments.Count}"));
        summaryNode.Add(MakeLeaf($"Total Voxels Dug: {layout.TotalVoxelsDug:N0}"));

        // Group by dungeon
        foreach (var dungeon in layout.Dungeons)
        {
            var dNode = MakeNode($"Dungeon {dungeon.Index}  (Levels: {dungeon.LevelCount}, Rooms: {dungeon.RoomCount})", Color.Gold);
            planetNode.Add(dNode);

            var levels = layout.Levels.Where(l => l.DungeonIndex == dungeon.Index).ToList();
            if (levels.Count > 0)
            {
                var levelsNode = MakeNode($"Levels ({levels.Count})", Color.LightBlue);
                dNode.Add(levelsNode);
                foreach (var lv in levels)
                    levelsNode.Add(MakeLeaf($"Level {lv.Index} > Z={lv.AbsZ}, WorldZ={lv.WorldZ:F2}, CrossSection={lv.CrossSectionRadiusTiles:F1}"));
            }

            var rooms = layout.Rooms.Where(r => r.DungeonIndex == dungeon.Index).ToList();
            if (rooms.Count > 0)
            {
                var roomsNode = MakeNode($"Rooms ({rooms.Count})", Color.LightBlue);
                dNode.Add(roomsNode);
                foreach (var rm in rooms)
                    roomsNode.Add(MakeLeaf($"({rm.CenterAbsX}, {rm.CenterAbsY}) Radius={rm.RadiusTiles} {rm.Shape}"));
            }

            var corridors = layout.Corridors.Where(c => c.DungeonIndex == dungeon.Index).ToList();
            if (corridors.Count > 0)
            {
                var corrsNode = MakeNode($"Corridors ({corridors.Count})", Color.LightBlue);
                dNode.Add(corrsNode);
                foreach (var cr in corridors)
                    corrsNode.Add(MakeLeaf($"({cr.StartAbsX}, {cr.StartAbsY}) L={cr.Length} W={cr.Width} {cr.Direction}"));
            }

            var junctions = layout.Junctions.Where(j => j.DungeonIndex == dungeon.Index).ToList();
            if (junctions.Count > 0)
            {
                var juncNode = MakeNode($"Junctions ({junctions.Count})", Color.LightBlue);
                dNode.Add(juncNode);
                foreach (var jn in junctions)
                    juncNode.Add(MakeLeaf($"({jn.CenterAbsX}, {jn.CenterAbsY}) Size={jn.Size} {jn.Type}"));
            }

            var doors = layout.Doors.Where(d => d.DungeonIndex == dungeon.Index).ToList();
            if (doors.Count > 0)
            {
                var doorsNode = MakeNode($"Doors ({doors.Count})", Color.LightBlue);
                dNode.Add(doorsNode);
                foreach (var dr in doors)
                    doorsNode.Add(MakeLeaf($"({dr.AbsX}, {dr.AbsY}) W={dr.Width} {dr.FaceDirection}"));
            }
        }

        // Surface entries (not grouped by dungeon)
        if (layout.SurfaceEntries.Count > 0)
        {
            var entriesNode = MakeNode($"Surface Entries ({layout.SurfaceEntries.Count})", Color.Gold);
            planetNode.Add(entriesNode);
            foreach (var entry in layout.SurfaceEntries)
                entriesNode.Add(MakeLeaf($"({entry.AbsX}, {entry.AbsY}, {entry.AbsZ}) Dungeon {entry.DungeonIndex}"));
        }

        // Expand root and summary
        planetNode.SetExpanded(true);
        summaryNode.SetExpanded(true);

        var scroll = new ScrollPane(tree);
        _inspectorWindow.Add(scroll).Expand().Fill();
        _inspectorWindow.Row().SetPadTop(8);

        var closeBtn = new AtlasTextButton("Close", _buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        closeBtn.OnClicked += _ => CloseLayoutInspector();
        _inspectorWindow.Add(closeBtn).SetMinWidth(150).SetMinHeight(50).Right();

        var screenW = _stage.GetWidth();
        var screenH = _stage.GetHeight();
        var winW = screenW * 0.7f;
        var winH = screenH * 0.85f;
        _inspectorWindow.SetBounds((screenW - winW) / 2f, (screenH - winH) / 2f, winW, winH);

        _stage.AddElement(_inspectorWindow);
    }

    private Node MakeNode(string text, Color color)
    {
        var label = new Label(text, _font22Style);
        label.SetColor(color);
        var node = new Node(label);
        node.SetSelectable(false);
        return node;
    }

    private Node MakeLeaf(string text)
    {
        var label = new Label(text, _font22Style);
        label.SetColor(Color.LightGray);
        return new Node(label);
    }

    private void CloseLayoutInspector()
    {
        if (_inspectorWindow != null)
        {
            _inspectorWindow.Remove();
            _inspectorWindow = null;
        }
    }
}
