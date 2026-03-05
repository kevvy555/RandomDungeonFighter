using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using System;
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

        SetupUI();
    }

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
        mainTable.Top();

        // ===== TITLE =====
        mainTable.Add(new Label("UNIVERSE GENERATION", _font48Style));
        mainTable.Row().SetPadTop(5);
        var subtitle = new Label("Configure your universe and dungeon settings", _font22Style);
        subtitle.SetColor(Color.LightGray);
        mainTable.Add(subtitle);
        mainTable.Row().SetPadTop(10);

        // ===== CONTENT ROW: [Universe + Sliders] [Room Types] =====
        var contentRow = new Table();

        var leftPanel = CreateLeftPanel(skin, mainBorder);
        contentRow.Add(leftPanel).SetExpandY().Fill().SetMinWidth(700);

        var roomTypesBox = CreateRoomTypesPanel(skin, mainBorder);
        contentRow.Add(roomTypesBox).SetExpandY().Fill().SetMinWidth(300).SetPadLeft(10);

        mainTable.Add(contentRow).Expand().Fill();
        mainTable.Row().SetPadTop(10);

        // ===== BUTTON BAR =====
        var buttonBar = new Table();

        var backButton = new AtlasTextButton("Back", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        backButton.OnClicked += _ => _onCancel();
        buttonBar.Add(backButton).SetMinWidth(200).SetMinHeight(60).Left().SetPadRight(20);

        var exploreButton = new AtlasTextButton("Explore Planet", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        exploreButton.OnClicked += _ => StartOnCelestialBody();
        buttonBar.Add(exploreButton).SetMinWidth(250).SetMinHeight(60).SetExpandX().Right().SetPadRight(20);

        var startButton = new AtlasTextButton("Start Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        startButton.OnClicked += _ => StartGame();
        buttonBar.Add(startButton).SetMinWidth(250).SetMinHeight(60).Right();

        mainTable.Add(buttonBar).Fill();
    }

    private Table CreateLeftPanel(Skin skin, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);
        box.Top();

        // ===== UNIVERSE SETTINGS =====
        var universeTitle = new Label("Universe", _font28Style);
        universeTitle.SetColor(Color.Gold);
        box.Add(universeTitle).Left();
        box.Row().SetPadTop(10);

        var sliderStyle = skin.Get<SliderStyle>();

        // Segment size slider (discrete steps: 8, 16, 32, 64, 128, 256)
        AddSliderRow(box, sliderStyle, "Segment Size", _controller.SegmentSizeIndex, 0, SegmentSize.AllowedSizes.Length - 1,
            v => _controller.SetSegmentSizeIndex((int)v), out _segmentSizeValue,
            i => SegmentSize.AllowedSizes[i].ToString());

        // Planet size sliders (1–10; when min == max all planets are the same size)
        AddSliderRow(box, sliderStyle, "Min Planet Size", _controller.MinPlanetSize, 1, 10,
            v => _controller.SetMinPlanetSize((int)v), out _minPlanetSizeValue);
        AddSliderRow(box, sliderStyle, "Max Planet Size", _controller.MaxPlanetSize, 1, 10,
            v => _controller.SetMaxPlanetSize((int)v), out _maxPlanetSizeValue);

        box.Row().SetPadTop(10);

        // Region names
        var textFieldStyle = TextFieldStyle.Create(Color.White, Color.Gold, new Color(80, 80, 120), new Color(30, 30, 40));
        if (_font22Style.Font != null)
            textFieldStyle.Font = _font22Style.Font;

        AddTextFieldRow(box, textFieldStyle, "Galaxy:", _controller.GalaxyName, out _galaxyNameField);
        AddTextFieldRow(box, textFieldStyle, "Solar System:", _controller.SolarSystemName, out _solarSystemNameField);
        AddTextFieldRow(box, textFieldStyle, "Celestial Body:", _controller.CelestialBodyName, out _celestialBodyNameField);
        AddTextFieldRow(box, textFieldStyle, "Dungeon:", _controller.DungeonName, out _dungeonNameField);

        box.Row().SetPadTop(15);

        // ===== DUNGEON SETTINGS =====
        var dungeonTitle = new Label("Dungeon Parameters", _font28Style);
        dungeonTitle.SetColor(Color.Gold);
        box.Add(dungeonTitle).Left();
        box.Row().SetPadTop(10);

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

        box.Row().SetPadTop(15);

        // ===== DUNGEON EXTENT =====
        var extentTitle = new Label("Dungeon Extent (Segments)", _font28Style);
        extentTitle.SetColor(Color.Gold);
        box.Add(extentTitle).Left();
        box.Row().SetPadTop(10);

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

        return box;
    }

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
        parent.Row().SetPadTop(6);
    }

    private void AddSliderRow(Table parent, SliderStyle sliderStyle, string label, int initialValue, int min, int max, Action<float> onChanged, out Label valueLabel, Func<int, string>? formatter = null)
    {
        var row = new Table();

        var nameLabel = new Label(label + ":", _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(180).Right().SetPadRight(10);

        var slider = new Slider(min, max, 1f, false, sliderStyle);
        slider.SetValue(initialValue);
        row.Add(slider).Width(250).SetPadRight(10);

        var displayText = formatter != null ? formatter(initialValue) : initialValue.ToString();
        valueLabel = new Label(displayText, _font22Style);
        valueLabel.SetColor(Color.Yellow);
        row.Add(valueLabel).Width(60).Left();

        var capturedLabel = valueLabel;
        slider.OnChanged += value =>
        {
            var intValue = (int)value;
            capturedLabel.SetText(formatter != null ? formatter(intValue) : intValue.ToString());
            onChanged(intValue);
        };

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(6);
    }

    private Table CreateRoomTypesPanel(Skin skin, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);
        box.Top();

        var titleLabel = new Label("Room Types", _font28Style);
        titleLabel.SetColor(Color.Gold);
        box.Add(titleLabel).Left();
        box.Row().SetPadTop(15);

        var checkBoxStyle = skin.Get<CheckBoxStyle>();

        AddCheckBoxRow(box, checkBoxStyle, "Circles", _controller.EnableCircles, v => _controller.EnableCircles = v);
        AddCheckBoxRow(box, checkBoxStyle, "Squares", _controller.EnableSquares, v => _controller.EnableSquares = v);
        AddCheckBoxRow(box, checkBoxStyle, "Rectangles", _controller.EnableRectangles, v => _controller.EnableRectangles = v);
        AddCheckBoxRow(box, checkBoxStyle, "Polygons", _controller.EnablePolygons, v => _controller.EnablePolygons = v);

        box.Add(new Table()).Expand();

        return box;
    }

    private void AddCheckBoxRow(Table parent, CheckBoxStyle style, string label, bool initialValue, Action<bool> onChanged)
    {
        var checkBox = new CheckBox(label, style);
        checkBox.IsChecked = initialValue;
        checkBox.OnChanged += isChecked => onChanged(isChecked);

        parent.Add(checkBox).Left().SetPadTop(8);
        parent.Row();
    }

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
