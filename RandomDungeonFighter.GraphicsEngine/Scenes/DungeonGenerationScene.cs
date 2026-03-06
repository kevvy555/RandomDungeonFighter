using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed class DungeonGenerationScene : BaseScene
{
    private readonly EntityId _characterId;
    private readonly Action _onComplete;
    private readonly Action _onCancel;

    private GenerationController _controller;
    private SpriteAtlas _forgeAtlas;

    private LabelStyle _font22Style;
    private LabelStyle _font28Style;
    private LabelStyle _font48Style;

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
    private Label _minRoomSizeValue;
    private Label _maxRoomSizeValue;
    private Label _minRoomSpacingValue;
    private Label _maxRoomSpacingValue;
    private Label _minPassageValue;
    private Label _maxPassageValue;
    private Label _minLevelsValue;
    private Label _maxLevelsValue;

    // Dungeon extent labels
    private Label _minDungeonWidthValue;
    private Label _maxDungeonWidthValue;
    private Label _minDungeonLengthValue;
    private Label _maxDungeonLengthValue;
    private Label _minDungeonHeightValue;
    private Label _maxDungeonHeightValue;
    private Label _maxDungeonSegmentsValue;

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

    // Preview tile resolution
    private const int PreviewResolution = 256;

    public DungeonGenerationScene(EntityId characterId, Action onComplete, Action onCancel)
    {
        _characterId = characterId;
        _onComplete = onComplete;
        _onCancel = onCancel;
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

        var mainBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

        var mainTable = stage.AddElement(new Table());
        mainTable.SetFillParent(true);
        mainTable.Top().Pad(8);

        // ===== TITLE =====
        var titleRow = new Table();
        titleRow.Add(new Label("UNIVERSE GENERATION", _font48Style)).SetExpandX();
        mainTable.Add(titleRow).SetExpandX().Fill();
        mainTable.Row().SetPadTop(5);

        // ===== CONTENT ROW: 30 % config | 70 % preview =====
        var contentRow = new Table();

        var leftPanel = CreateLeftPanel(skin, mainBorder);
        contentRow.Add(leftPanel).SetExpandY().Fill().Width(Value.PercentWidth(0.30f, mainTable));

        var rightPanel = CreatePreviewPanel(skin, mainBorder, buttonStyle);
        contentRow.Add(rightPanel).SetExpandX().SetExpandY().Fill().SetPadLeft(8);

        mainTable.Add(contentRow).Expand().Fill();
        mainTable.Row().SetPadTop(8);

        // ===== BUTTON BAR =====
        var buttonBar = new Table();

        var backButton = new AtlasTextButton("Back", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        backButton.OnClicked += _ => _onCancel();
        buttonBar.Add(backButton).SetMinWidth(200).SetMinHeight(60).Left().SetPadRight(20);

        var previewButton = new AtlasTextButton("Preview", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        previewButton.OnClicked += _ => RunPreview();
        buttonBar.Add(previewButton).SetMinWidth(200).SetMinHeight(60).SetPadRight(20);

        var exploreButton = new AtlasTextButton("Explore Planet", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        exploreButton.OnClicked += _ => StartOnCelestialBody();
        buttonBar.Add(exploreButton).SetMinWidth(250).SetMinHeight(60).SetExpandX().Right().SetPadRight(20);

        var startButton = new AtlasTextButton("Start Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        startButton.OnClicked += _ => StartGame();
        buttonBar.Add(startButton).SetMinWidth(250).SetMinHeight(60).Right();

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
        box.Pad(10).PadTop(15);
        if (border != null) box.SetBackground(border);
        box.Top().Left();

        // ===== UNIVERSE SETTINGS =====
        var universeTitle = new Label("Universe", _font28Style);
        universeTitle.SetColor(Color.Gold);
        box.Add(universeTitle).Left();
        box.Row().SetPadTop(8);

        var sliderStyle = skin.Get<SliderStyle>();

        AddSliderRow(box, sliderStyle, "Segment Size", _controller.SegmentSizeIndex, 0, SegmentSize.AllowedSizes.Length - 1,
            v => _controller.SetSegmentSizeIndex((int)v), out _segmentSizeValue,
            i => SegmentSize.AllowedSizes[i].ToString());

        AddSliderRow(box, sliderStyle, "Min Planet Size", _controller.MinPlanetSize, 1, 10,
            v => _controller.SetMinPlanetSize((int)v), out _minPlanetSizeValue);
        AddSliderRow(box, sliderStyle, "Max Planet Size", _controller.MaxPlanetSize, 1, 10,
            v => _controller.SetMaxPlanetSize((int)v), out _maxPlanetSizeValue);

        box.Row().SetPadTop(8);

        // Region names
        var textFieldStyle = TextFieldStyle.Create(Color.White, Color.Gold, new Color(80, 80, 120), new Color(30, 30, 40));
        if (_font22Style.Font != null)
            textFieldStyle.Font = _font22Style.Font;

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

        AddSliderRow(box, sliderStyle, "Room Count", _controller.RoomCount, _controller.MinRoomCount, _controller.MaxRoomCount,
            v => _controller.SetRoomCount((int)v), out _roomCountValue);
        AddSliderRow(box, sliderStyle, "Min Room Size", _controller.MinRoomSize, _controller.MinRoomSizeMin, _controller.MinRoomSizeMax,
            v => _controller.SetMinRoomSize((int)v), out _minRoomSizeValue);
        AddSliderRow(box, sliderStyle, "Max Room Size", _controller.MaxRoomSize, _controller.MaxRoomSizeMin, _controller.MaxRoomSizeMax,
            v => _controller.SetMaxRoomSize((int)v), out _maxRoomSizeValue);
        AddSliderRow(box, sliderStyle, "Min Room Spacing", _controller.MinRoomSpacing, _controller.MinRoomSpacingMin, _controller.MinRoomSpacingMax,
            v => _controller.SetMinRoomSpacing((int)v), out _minRoomSpacingValue);
        AddSliderRow(box, sliderStyle, "Max Room Spacing", _controller.MaxRoomSpacing, _controller.MaxRoomSpacingMin, _controller.MaxRoomSpacingMax,
            v => _controller.SetMaxRoomSpacing((int)v), out _maxRoomSpacingValue);
        AddSliderRow(box, sliderStyle, "Min Passage", _controller.MinPassageWidth, _controller.MinPassageWidthMin, _controller.MinPassageWidthMax,
            v => _controller.SetMinPassageWidth((int)v), out _minPassageValue);
        AddSliderRow(box, sliderStyle, "Max Passage", _controller.MaxPassageWidth, _controller.MaxPassageWidthMin, _controller.MaxPassageWidthMax,
            v => _controller.SetMaxPassageWidth((int)v), out _maxPassageValue);
        AddSliderRow(box, sliderStyle, "Min Levels", _controller.MinLevelCount, _controller.MinLevelCountMin, _controller.MinLevelCountMax,
            v => _controller.SetMinLevelCount((int)v), out _minLevelsValue);
        AddSliderRow(box, sliderStyle, "Max Levels", _controller.MaxLevelCount, _controller.MaxLevelCountMin, _controller.MaxLevelCountMax,
            v => _controller.SetMaxLevelCount((int)v), out _maxLevelsValue);

        box.Row().SetPadTop(10);

        // ===== DUNGEON EXTENT =====
        var extentTitle = new Label("Dungeon Extent (Segments)", _font28Style);
        extentTitle.SetColor(Color.Gold);
        box.Add(extentTitle).Left();
        box.Row().SetPadTop(8);

        AddSliderRow(box, sliderStyle, "Min Width", _controller.MinDungeonWidth, _controller.ExtentMin, _controller.ExtentMax,
            v => _controller.SetMinDungeonWidth((int)v), out _minDungeonWidthValue);
        AddSliderRow(box, sliderStyle, "Max Width", _controller.MaxDungeonWidth, _controller.ExtentMin, _controller.ExtentMax,
            v => _controller.SetMaxDungeonWidth((int)v), out _maxDungeonWidthValue);
        AddSliderRow(box, sliderStyle, "Min Length", _controller.MinDungeonLength, _controller.ExtentMin, _controller.ExtentMax,
            v => _controller.SetMinDungeonLength((int)v), out _minDungeonLengthValue);
        AddSliderRow(box, sliderStyle, "Max Length", _controller.MaxDungeonLength, _controller.ExtentMin, _controller.ExtentMax,
            v => _controller.SetMaxDungeonLength((int)v), out _maxDungeonLengthValue);
        AddSliderRow(box, sliderStyle, "Min Height", _controller.MinDungeonHeight, _controller.ExtentMin, _controller.ExtentMax,
            v => _controller.SetMinDungeonHeight((int)v), out _minDungeonHeightValue);
        AddSliderRow(box, sliderStyle, "Max Height", _controller.MaxDungeonHeight, _controller.ExtentMin, _controller.ExtentMax,
            v => _controller.SetMaxDungeonHeight((int)v), out _maxDungeonHeightValue);
        AddSliderRow(box, sliderStyle, "Max Segments", _controller.MaxDungeonSegments, _controller.MaxSegmentsMin, _controller.MaxSegmentsMax,
            v => _controller.SetMaxDungeonSegments((int)v), out _maxDungeonSegmentsValue);

        box.Row().SetPadTop(10);

        // ===== ROOM TYPES (single line) =====
        var roomTypesTitle = new Label("Room Types", _font28Style);
        roomTypesTitle.SetColor(Color.Gold);
        box.Add(roomTypesTitle).Left();
        box.Row().SetPadTop(8);

        var checkBoxStyle = skin.Get<CheckBoxStyle>();
        var roomTypesRow = new Table();

        var cbCircles = new CheckBox("Circles", checkBoxStyle);
        cbCircles.IsChecked = _controller.EnableCircles;
        cbCircles.OnChanged += v => _controller.EnableCircles = v;
        roomTypesRow.Add(cbCircles).Left().SetPadRight(12);

        var cbSquares = new CheckBox("Squares", checkBoxStyle);
        cbSquares.IsChecked = _controller.EnableSquares;
        cbSquares.OnChanged += v => _controller.EnableSquares = v;
        roomTypesRow.Add(cbSquares).Left().SetPadRight(12);

        var cbRects = new CheckBox("Rectangles", checkBoxStyle);
        cbRects.IsChecked = _controller.EnableRectangles;
        cbRects.OnChanged += v => _controller.EnableRectangles = v;
        roomTypesRow.Add(cbRects).Left().SetPadRight(12);

        var cbPolygons = new CheckBox("Polygons", checkBoxStyle);
        cbPolygons.IsChecked = _controller.EnablePolygons;
        cbPolygons.OnChanged += v => _controller.EnablePolygons = v;
        roomTypesRow.Add(cbPolygons).Left();

        box.Add(roomTypesRow).Left();

        scroll.SetWidget(box);
        var wrapper = new Table();
        wrapper.Add(scroll).Expand().Fill();
        return wrapper;
    }

    // ──────────────────────────────────────────────────────────────
    //  Right panel — preview area
    // ──────────────────────────────────────────────────────────────

    private Table CreatePreviewPanel(Skin skin, NinePatchDrawable border, TextButtonStyle buttonStyle)
    {
        var box = new Table();
        box.Pad(10).PadTop(15);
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
        _downBtn.SetTextPadding(8f, 4f);
        _downBtn.OnClicked += _ => StepZ(-1);
        controlsRow.Add(_downBtn).SetMinWidth(100).SetMinHeight(40).Left().SetPadRight(8);

        _upBtn = new AtlasTextButton("Up", buttonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
        _upBtn.SetTextPadding(8f, 4f);
        _upBtn.OnClicked += _ => StepZ(1);
        controlsRow.Add(_upBtn).SetMinWidth(100).SetMinHeight(40).Left().SetPadRight(12);

        _previewZLabel = new Label("Z: -", _font22Style);
        _previewZLabel.SetColor(Color.Yellow);
        controlsRow.Add(_previewZLabel).Width(300).Left();

        box.Add(controlsRow).Left().SetExpandX().Fill();
        box.Row().SetPadTop(4);

        // Info label
        _previewInfoLabel = new Label("Click Preview to generate", _font22Style);
        _previewInfoLabel.SetColor(Color.LightGray);
        _previewInfoLabel.SetWrap(true);
        box.Add(_previewInfoLabel).SetExpandX().Fill().Left();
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
        var row = new Table();

        var nameLabel = new Label(label + ":", _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(150).Right().SetPadRight(8);

        var slider = new Slider(min, max, 1f, false, sliderStyle);
        slider.SetValue(initialValue);
        row.Add(slider).Width(200).SetPadRight(8);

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

                UpdatePreviewImage();
                return;
            }
        }
    }

    private void StepZ(int delta)
    {
        if (_previewData == null) return;

        _previewAbsZ = Math.Clamp(_previewAbsZ + delta, _previewMinZ, _previewMaxZ);
        UpdatePreviewImage();
    }

    private void UpdatePreviewImage()
    {
        if (_previewData == null || _previewData.Planets.Count == 0) return;

        var density = _previewData.ComputeZSlice(
            _previewPlanetIndex, _previewAbsZ, PreviewResolution,
            out _, out _, out _);

        // Render density to pixel data
        var pixels = new Color[PreviewResolution * PreviewResolution];
        for (var i = 0; i < density.Length; i++)
        {
            var d = density[i];
            if (d >= 1.5f)
                pixels[i] = Color.Black; // void (outside sphere)
            else if (d >= 0.5f)
                pixels[i] = new Color(35, 35, 45); // solid rock
            else if (d <= -2.5f)
                pixels[i] = new Color(180, 160, 130); // stairs
            else if (d <= -1.5f)
                pixels[i] = new Color(140, 140, 155); // shaft
            else
                pixels[i] = new Color(80, 70, 60); // dug floor
        }

        // Update or recreate the texture
        if (_previewTexture == null || _previewTexture.Width != PreviewResolution)
            _previewTexture = CreateBlankTexture(PreviewResolution, PreviewResolution);

        _previewTexture.SetData(pixels);

        // Update labels
        var planet = _previewData.Planets[_previewPlanetIndex];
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

        var dugAtZ = 0;
        var stairsAtZ = 0;
        for (var i = 0; i < density.Length; i++)
        {
            if (density[i] <= -0.5f) dugAtZ++;
            if (density[i] <= -2.5f) stairsAtZ++;
        }

        _previewInfoLabel?.SetText($"{planet.Name}  R={planet.Shape.Radius:F1}  " +
            $"Rooms={planet.Layout.Rooms.Count}  Levels={planet.Layout.Levels.Count}  " +
            $"Dug tiles={dugAtZ}  Stairs={stairsAtZ}{levelMatch}");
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
        _controller.StartSession(_characterId, Environment.TickCount);
        _onComplete();
    }

    private void StartOnCelestialBody()
    {
        ApplyRegionNames();
        _controller.StartSessionOnCelestialBody(_characterId, Environment.TickCount);
        _onComplete();
    }

    private void ApplyRegionNames()
    {
        _controller.GalaxyName = _galaxyNameField?.GetText() ?? _controller.GalaxyName;
        _controller.SolarSystemName = _solarSystemNameField?.GetText() ?? _controller.SolarSystemName;
        _controller.CelestialBodyName = _celestialBodyNameField?.GetText() ?? _controller.CelestialBodyName;
        _controller.DungeonName = _dungeonNameField?.GetText() ?? _controller.DungeonName;
    }
}
