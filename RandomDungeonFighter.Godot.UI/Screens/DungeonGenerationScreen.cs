using Godot;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Native configuration editor. Bounds, configuration and generation remain owned by Core.</summary>
public sealed class DungeonGenerationScreen
{
    private readonly GenerationController _generation;
    private readonly Func<int, bool, Task> _start;
    private readonly Action _onStarted;
    private readonly List<Action> _refresh = new();
    private readonly LineEdit _seed = new() { Text = System.Environment.TickCount.ToString() };
    private readonly Label _status = GameControls.Text("", 12, GameTheme.Muted);
    private readonly Label _notice = GameControls.Text("", 12, GameTheme.Amber);
    private readonly Label _junctionTotal = GameControls.Text("", 12, GameTheme.Amber);
    private readonly Button _randomSeed;
    private sealed record NumberBinding(Func<int> Read, Func<int> Min, Func<int> Max, Action<int> Write);
    private readonly Button _startButton, _exploreButton, _back;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly global::Godot.Timer _poll = new() { Autostart = true, WaitTime = .05 };
    private Task? _pending;
    private bool _refreshing;
    private DungeonPresetPanel? _presets;
    private DungeonPreviewPanel? _preview;
    public Control Root { get; }


    public DungeonGenerationScreen(GenerationController generation, Func<int, bool, Task> start, Action onStarted, Action back,
        Func<Task<DungeonPresetsDocument>>? loadPresets = null, Func<DungeonPresetsDocument, Task>? savePresets = null,
        Func<Func<SessionConfig>, DungeonPreviewPanel>? previewFactory = null)
    {
        _generation = generation;
        _start = start;
        _onStarted = onStarted;
        var background = new PanelContainer { Theme = CompactTheme() };
        background.AddThemeStyleboxOverride("panel", GameTheme.Surface(new Color("#191c1e"), new Color("#191c1e"), 0));
        Root = background;
        Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var stack = GameControls.Stack(8);
        background.AddChild(stack);
        var header = Section(stack, null, "#202426");
        header.AddChild(GameControls.Text("Dungeon generation", 23));
        var seedRow = new HBoxContainer();
        header.AddChild(seedRow);
        seedRow.AddChild(GameControls.Text("Universe seed", 14));
        _seed.CustomMinimumSize = new Vector2(155, 0);
        seedRow.AddChild(_seed);
        _randomSeed = CompactButton("Randomise seed", () =>
        {
            _seed.Text = System.Environment.TickCount.ToString();
            Refresh();
        });
        seedRow.AddChild(_randomSeed);
        var hint = Note("Same seed and settings reproduce the world.");
        hint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        seedRow.AddChild(hint);
        stack.AddChild(_tabs);
        BuildConfigPage(loadPresets, savePresets);
        BuildPreviewPage(previewFactory);
        var footer = Section(stack, null, "#202426");
        var actions = new HBoxContainer();
        footer.AddChild(actions);
        var status = GameControls.Stack(2);
        status.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        actions.AddChild(status);
        status.AddChild(_status);
        status.AddChild(_notice);
        _back = CompactButton("Back", () => { if (_pending is null && _presets?.Busy != true && _preview?.Busy != true) back(); });
        _exploreButton = CompactButton("Explore Planet", () => Start(false));
        _startButton = CompactButton("Start Game", () => Start(true));
        _startButton.AddThemeStyleboxOverride("normal", GameTheme.Surface(new Color("#e5bf7a"), new Color("#e5bf7a"), 8));
        _startButton.AddThemeStyleboxOverride("hover", GameTheme.Surface(new Color("#f2cf91"), new Color("#e5bf7a"), 8));
        foreach (var name in new[] { "font_color", "font_hover_color", "font_focus_color" })
            _startButton.AddThemeColorOverride(name, new Color("#211d16"));
        actions.AddChild(_back);
        actions.AddChild(_exploreButton);
        actions.AddChild(_startButton);
        Root.AddChild(_poll);
        _poll.Timeout += Poll;
        _seed.TextChanged += _ => Refresh();
        _generation.OnDerivedBoundsChanged += Refresh;
        Root.TreeExiting += () => _generation.OnDerivedBoundsChanged -= Refresh;
        Refresh();
    }

    private void BuildConfigPage(Func<Task<DungeonPresetsDocument>>? loadPresets, Func<DungeonPresetsDocument, Task>? savePresets)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        var scroll = GameControls.Scroll(grid);
        scroll.Name = "World Config";
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Auto;
        _tabs.AddChild(scroll);
        var left = Column(grid);
        BuildWorld(Section(left, "World & planet"));
        BuildLevels(Section(left, "Dungeon levels"));
        BuildNames(Section(left, "World names"));
        var middle = Column(grid);
        BuildRooms(Section(middle, "Rooms"));
        BuildCorridors(Section(middle, "Corridors & doors"));
        var right = Column(grid);
        BuildJunctions(Section(right, "Junctions & placement"));
        BuildMonsters(Section(right, "Monsters"));
        if (loadPresets is not null && savePresets is not null)
        {
            _presets = new DungeonPresetPanel(_generation, loadPresets, savePresets);
            Section(right, "Presets").AddChild(_presets.Root);
        }
        scroll.Resized += () => grid.Columns = scroll.Size.X > 1150 ? 3 : scroll.Size.X > 720 ? 2 : 1;
    }

    private void BuildPreviewPage(Func<Func<SessionConfig>, DungeonPreviewPanel>? previewFactory)
    {
        if (previewFactory is not null)
        {
            _preview = previewFactory(CapturePreviewConfig);
            _preview.Root.Name = "3D Preview";
            _tabs.AddChild(_preview.Root);
        }
        else
        {
            var empty = new ColorRect { Name = "3D Preview", Color = Colors.Black };
            _tabs.AddChild(empty);
        }
    }

    private static VBoxContainer Column(Container parent)
    {
        var column = GameControls.Stack(12);
        column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        column.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        parent.AddChild(column);
        return column;
    }

    private static VBoxContainer Section(Container parent, string? title, string colour = "#23282a")
    {
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        panel.AddThemeStyleboxOverride("panel", GameTheme.Surface(new Color(colour), new Color("#3b4447"), 12));
        parent.AddChild(panel);
        var content = GameControls.Stack(5);
        panel.AddChild(content);
        if (title is not null) content.AddChild(GameControls.Text(title, 15, new Color("#e5bf7a")));
        return content;
    }

    private static Theme CompactTheme()
    {
        var theme = GameTheme.Create();
        theme.DefaultFontSize = 13;
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, GameTheme.Surface(new Color("#171b1d"), new Color("#3b4447"), 5));
            theme.SetStylebox("hover", type, GameTheme.Surface(new Color("#23282a"), new Color("#e5bf7a"), 5));
            theme.SetStylebox("pressed", type, GameTheme.Surface(new Color("#383026"), new Color("#e5bf7a"), 5));
            theme.SetColor("font_pressed_color", type, new Color("#e5bf7a"));
        }
        theme.SetStylebox("normal", "LineEdit", GameTheme.Surface(new Color("#171b1d"), new Color("#3b4447"), 4));
        theme.SetStylebox("panel", "TabContainer", GameTheme.Surface(new Color("#191c1e"), new Color("#191c1e"), 8));
        theme.SetStylebox("tab_selected", "TabContainer", GameTheme.Surface(new Color("#383026"), new Color("#e5bf7a"), 8));
        theme.SetStylebox("tab_unselected", "TabContainer", GameTheme.Surface(new Color("#171b1d"), new Color("#3b4447"), 8));
        theme.SetConstant("separation", "HBoxContainer", 6);
        theme.SetConstant("h_separation", "GridContainer", 8);
        theme.SetConstant("v_separation", "GridContainer", 8);
        theme.SetStylebox("slider", "HSlider", GameTheme.Surface(new Color("#171b1d"), new Color("#3b4447"), 1));
        theme.SetStylebox("grabber_area", "HSlider", GameTheme.Surface(new Color("#e5bf7a"), new Color("#e5bf7a"), 1));
        theme.SetStylebox("grabber_area_highlight", "HSlider", GameTheme.Surface(new Color("#f2cf91"), new Color("#e5bf7a"), 1));
        return theme;
    }

    private static Button CompactButton(string text, Action action)
    {
        var button = GameControls.ActionButton(text, action);
        button.CustomMinimumSize = new Vector2(0, 30);
        return button;
    }

    private static Label Note(string text)
    {
        var label = GameControls.Text(text, 12, GameTheme.Muted);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }

    private void BuildWorld(VBoxContainer content)
    {
        content.AddChild(Note("Segment size (tiles per side)"));
        var sizes = Choices(content);
        for (var index = 0; index < SegmentSize.AllowedSizes.Length; index++)
        {
            var selected = index;
            Choice(sizes, SegmentSize.AllowedSizes[index].ToString(),
                () => _generation.SegmentSizeIndex == selected, () => _generation.SetSegmentSizeIndex(selected));
        }
        Pair(content, "Planet size", new(() => _generation.MinPlanetSize, () => 1, () => 10, _generation.SetMinPlanetSize), new(() => _generation.MaxPlanetSize, () => 1, () => 10, _generation.SetMaxPlanetSize));
        Pair(content, "Level Z", new(() => _generation.MinLevel, () => _generation.LevelSliderMin, () => _generation.LevelSliderMax, _generation.SetMinLevel), new(() => _generation.MaxLevel, () => _generation.LevelSliderMin, () => _generation.LevelSliderMax, _generation.SetMaxLevel));
        Pair(content, "Segments", new(() => _generation.MinSegments, () => 1, () => _generation.SegmentSliderMax, _generation.SetMinSegments), new(() => _generation.MaxSegments, () => 1, () => _generation.SegmentSliderMax, _generation.SetMaxSegments));
        content.AddChild(Note("Segment selection"));
        var segments = Choices(content);
        Choice(segments, "All segments", () => _generation.AllSegments, () => _generation.SetAllSegments(true));
        Choice(segments, "Random segments", () => _generation.RandomSegments, () => _generation.SetRandomSegments(true));
        Choice(segments, "Neither", () => !_generation.AllSegments && !_generation.RandomSegments, () =>
        {
            _generation.SetAllSegments(false);
            _generation.SetRandomSegments(false);
        });
        content.AddChild(Note("All and random segments are mutually exclusive."));
    }

    private void BuildLevels(VBoxContainer content)
    {
        Pair(content, "Dungeon count", new(() => _generation.MinDungeonCount, () => 1, () => _generation.DungeonCountSliderMax, _generation.SetMinDungeonCount), new(() => _generation.MaxDungeonCount, () => 1, () => _generation.DungeonCountSliderMax, _generation.SetMaxDungeonCount));
        Pair(content, "Levels per dungeon", new(() => _generation.MinDungeonLevels, () => _generation.MinDungeonLevelsMin, () => _generation.MinDungeonLevelsMax, _generation.SetMinDungeonLevels), new(() => _generation.MaxDungeonLevels, () => _generation.MaxDungeonLevelsMin, () => _generation.MaxDungeonLevelsMax, _generation.SetMaxDungeonLevels));
        Pair(content, "Level gap", new(() => Math.Max(SessionConfig.MinimumPhysicalLevelSpacing,_generation.MinLevelSpacing), () => SessionConfig.MinimumPhysicalLevelSpacing, () => _generation.MinLevelSpacingMax, _generation.SetMinLevelSpacing), new(() => Math.Max(SessionConfig.MinimumPhysicalLevelSpacing,_generation.MaxLevelSpacing), () => SessionConfig.MinimumPhysicalLevelSpacing, () => _generation.MaxLevelSpacingMax, _generation.SetMaxLevelSpacing));
        content.AddChild(Note("Physical levels require at least one solid voxel between floors."));
    }

    private void BuildNames(VBoxContainer content)
    {
        var grid = new GridContainer { Columns = 2 };
        content.AddChild(grid);
        TextField(grid, "Galaxy name", () => _generation.GalaxyName, value => _generation.GalaxyName = value);
        TextField(grid, "Solar system name", () => _generation.SolarSystemName, value => _generation.SolarSystemName = value);
        TextField(grid, "Celestial body name", () => _generation.CelestialBodyName, value => _generation.CelestialBodyName = value);
        TextField(grid, "Dungeon name", () => _generation.DungeonName, value => _generation.DungeonName = value);
    }

    private void BuildRooms(VBoxContainer content)
    {
        Pair(content, "Room count", new(() => _generation.MinRoomCount, () => _generation.MinRoomCountMin, () => _generation.MinRoomCountMax, _generation.SetMinRoomCount), new(() => _generation.RoomCount, () => _generation.RoomCountMin, () => _generation.RoomCountMax, _generation.SetRoomCount), "Count");
        Pair(content, "Room size", new(() => _generation.MinRoomSize, () => _generation.MinRoomSizeMin, () => _generation.MinRoomSizeMax, _generation.SetMinRoomSize), new(() => _generation.MaxRoomSize, () => _generation.MaxRoomSizeMin, () => _generation.MaxRoomSizeMax, _generation.SetMaxRoomSize));
        Pair(content, "Room spacing", new(() => _generation.MinRoomSpacing, () => _generation.MinRoomSpacingMin, () => _generation.MinRoomSpacingMax, _generation.SetMinRoomSpacing), new(() => _generation.MaxRoomSpacing, () => _generation.MaxRoomSpacingMin, () => _generation.MaxRoomSpacingMax, _generation.SetMaxRoomSpacing));
        Pair(content, "Passage width", new(() => _generation.MinPassageWidth, () => _generation.MinPassageWidthMin, () => _generation.MinPassageWidthMax, _generation.SetMinPassageWidth), new(() => _generation.MaxPassageWidth, () => _generation.MaxPassageWidthMin, () => _generation.MaxPassageWidthMax, _generation.SetMaxPassageWidth));
        Pair(content, "Polygon vertices", new(() => _generation.MinPolygonVertices, () => _generation.MinPolygonVerticesMin, () => _generation.MinPolygonVerticesMax, _generation.SetMinPolygonVertices), new(() => _generation.MaxPolygonVertices, () => _generation.MaxPolygonVerticesMin, () => _generation.MaxPolygonVerticesMax, _generation.SetMaxPolygonVertices));
        content.AddChild(new HSeparator());
        content.AddChild(Note("Allowed room shapes"));
        var shapes = Choices(content);
        Toggle(shapes, "Circles", () => _generation.EnableCircles, v => _generation.EnableCircles = v);
        Toggle(shapes, "Squares", () => _generation.EnableSquares, v => _generation.EnableSquares = v);
        Toggle(shapes, "Rectangles", () => _generation.EnableRectangles, v => _generation.EnableRectangles = v);
        Toggle(shapes, "Polygons", () => _generation.EnablePolygons, v => _generation.EnablePolygons = v);
    }

    private void BuildCorridors(VBoxContainer content)
    {
        Pair(content, "Corridor length", new(() => _generation.MinCorridorLength, () => _generation.MinCorridorLengthMin, () => _generation.MinCorridorLengthMax, _generation.SetMinCorridorLength), new(() => _generation.MaxCorridorLength, () => _generation.MaxCorridorLengthMin, () => _generation.MaxCorridorLengthMax, _generation.SetMaxCorridorLength));
        Pair(content, "Corridor width", new(() => _generation.MinCorridorWidth, () => _generation.MinCorridorWidthMin, () => _generation.MinCorridorWidthMax, _generation.SetMinCorridorWidth), new(() => _generation.MaxCorridorWidth, () => _generation.MaxCorridorWidthMin, () => _generation.MaxCorridorWidthMax, _generation.SetMaxCorridorWidth));
        Pair(content, "Doors per corridor", new(() => _generation.MinDoorsPerCorridor, () => _generation.MinDoorsPerCorridorMin, () => _generation.MinDoorsPerCorridorMax, _generation.SetMinDoorsPerCorridor), new(() => _generation.MaxDoorsPerCorridor, () => _generation.MaxDoorsPerCorridorMin, () => _generation.MaxDoorsPerCorridorMax, _generation.SetMaxDoorsPerCorridor));
        Pair(content, "Doors per room", new(() => _generation.MinDoorsPerRoom, () => _generation.MinDoorsPerRoomMin, () => _generation.MinDoorsPerRoomMax, _generation.SetMinDoorsPerRoom), new(() => _generation.MaxDoorsPerRoom, () => _generation.MaxDoorsPerRoomMin, () => _generation.MaxDoorsPerRoomMax, _generation.SetMaxDoorsPerRoom));
        Pair(content, "Door width", new(() => _generation.MinDoorWidth, () => _generation.MinDoorWidthMin, () => _generation.MinDoorWidthMax, _generation.SetMinDoorWidth), new(() => _generation.MaxDoorWidth, () => _generation.MaxDoorWidthMin, () => _generation.MaxDoorWidthMax, _generation.SetMaxDoorWidth));
        Number(content, "Minimum door spacing", new(() => _generation.MinimumDoorSpacing, () => _generation.MinimumDoorSpacingMin, () => _generation.MinimumDoorSpacingMax, _generation.SetMinimumDoorSpacing));
        Number(content, "Locked doors %", new(() => _generation.LockedDoorPercent, () => _generation.LockedDoorPercentMin, () => _generation.LockedDoorPercentMax, _generation.SetLockedDoorPercent));
        content.AddChild(new HSeparator());
        content.AddChild(Note("Door swing mode"));
        var swing = Choices(content);
        Choice(swing, "Both ways", () => _generation.DoorSwingMode == DoorSwingMode.BothWays,
            () => _generation.SetDoorSwingMode(DoorSwingMode.BothWays));
        Choice(swing, "One way", () => _generation.DoorSwingMode == DoorSwingMode.OneWay,
            () => _generation.SetDoorSwingMode(DoorSwingMode.OneWay));
        Choice(swing, "Random", () => _generation.DoorSwingMode == DoorSwingMode.Random,
            () => _generation.SetDoorSwingMode(DoorSwingMode.Random));
    }

    private void BuildJunctions(VBoxContainer content)
    {
        Number(content, "Junction room chance %", new(() => _generation.JunctionRoomChancePercent, () => 0, () => 100, _generation.SetJunctionRoomChancePercent));
        Number(content, "Stair chance %", new(() => _generation.StairChancePercent, () => 1, () => 100, _generation.SetStairChancePercent));
        content.AddChild(new HSeparator());
        var title = new HBoxContainer();
        content.AddChild(title);
        title.AddChild(GameControls.Text("Junction distribution", 13));
        title.AddChild(_junctionTotal);
        var meter = new HBoxContainer { CustomMinimumSize = new Vector2(0, 7) };
        meter.AddThemeConstantOverride("separation", 0);
        content.AddChild(meter);
        BuildDistributionMeter(meter);
        Number(content, "Cross %", new(() => _generation.CrossJunctionPercent, () => 0, () => 100, _generation.SetCrossJunctionPercent));
        Number(content, "T-junction %", new(() => _generation.TJunctionPercent, () => 0, () => 100, _generation.SetTJunctionPercent));
        Number(content, "Right turn %", new(() => _generation.RightTurnPercent, () => 0, () => 100, _generation.SetRightTurnPercent));
        Number(content, "Left turn %", new(() => _generation.LeftTurnPercent, () => 0, () => 100, _generation.SetLeftTurnPercent));
        Number(content, "Dead end %", new(() => _generation.DeadEndPercent, () => 0, () => 100, _generation.SetDeadEndPercent));
        content.AddChild(Note("Cross, T, right, left and dead end must total 100%. Room chance is independent."));
        content.AddChild(new HSeparator());
        Number(content, "Minimum structure spacing", new(() => _generation.MinimumStructureSpacing, () => _generation.MinimumStructureSpacingMin, () => _generation.MinimumStructureSpacingMax, _generation.SetMinimumStructureSpacing));
        Number(content, "Maximum placement attempts", new(() => _generation.MaxPlacementAttempts, () => _generation.MaxPlacementAttemptsMin, () => _generation.MaxPlacementAttemptsMax, _generation.SetMaxPlacementAttempts));
        var row = SettingRow(content, "Dungeon seed");
        row.AddChild(NumericInput("Dungeon seed", new(() => _generation.DungeonSeed, () => int.MinValue, () => int.MaxValue, _generation.SetDungeonSeed), false));
    }

    private void BuildDistributionMeter(HBoxContainer meter)
    {
        var portions = new (Func<int> Read, string Colour)[]
        {
            (() => _generation.CrossJunctionPercent, "#88aebd"),
            (() => _generation.TJunctionPercent, "#d4a65c"),
            (() => _generation.RightTurnPercent, "#af8fbf"),
            (() => _generation.LeftTurnPercent, "#81ad90"),
            (() => _generation.DeadEndPercent, "#bd8176"),
            (() => Math.Max(0, 100 - _generation.JunctionPercentTotal), "#151819")
        };
        foreach (var (read, colour) in portions)
        {
            var bar = new ColorRect { Color = new Color(colour), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore };
            meter.AddChild(bar);
            _refresh.Add(() =>
            {
                var value = read();
                bar.Visible = value > 0;
                bar.SizeFlagsStretchRatio = Math.Max(1, value);
            });
        }
    }

    private void BuildMonsters(VBoxContainer content)
    {
        Number(content, "Base budget", new(() => _generation.MonsterBaseBudget, () => _generation.MonsterBaseBudgetMin, () => _generation.MonsterBaseBudgetMax, _generation.SetMonsterBaseBudget));
        Number(content, "Maximum per room", new(() => _generation.MaxMonstersPerRoom, () => _generation.MaxMonstersPerRoomMin, () => _generation.MaxMonstersPerRoomMax, _generation.SetMaxMonstersPerRoom));
        Number(content, "Maximum per corridor", new(() => _generation.MaxMonstersPerCorridor, () => _generation.MaxMonstersPerCorridorMin, () => _generation.MaxMonstersPerCorridorMax, _generation.SetMaxMonstersPerCorridor));
        Number(content, "Maximum per level", new(() => _generation.MonsterMaxPerLevel, () => _generation.MonsterMaxPerLevelMin, () => _generation.MonsterMaxPerLevelMax, _generation.SetMonsterMaxPerLevel));
    }

    private static HBoxContainer SettingRow(VBoxContainer parent, string name)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 40) };
        parent.AddChild(row);
        var label = GameControls.Text(name, 13);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(105, 0);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.SizeFlagsStretchRatio = 1;
        row.AddChild(label);
        return row;
    }

    private void Pair(VBoxContainer parent, string name, NumberBinding min, NumberBinding max, string maxCaption = "Max")
    {
        var row = SettingRow(parent, name);
        var pair = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.5f };
        row.AddChild(pair);
        pair.AddChild(NumericInput("Minimum " + name, min, true, "Min"));
        pair.AddChild(NumericInput(maxCaption + " " + name, max, true, maxCaption));
    }

    private void Number(VBoxContainer parent, string name, NumberBinding binding)
    {
        var row = SettingRow(parent, name);
        var input = NumericInput(name, binding, true);
        input.SizeFlagsStretchRatio = 1.5f;
        row.AddChild(input);
    }

    private Control NumericInput(string name, NumberBinding binding, bool useSlider, string? caption = null)
    {
        var input = new SpinBox { Step = 1, CustomMinimumSize = new Vector2(65, 0), TooltipText = name };
        input.GetLineEdit().AddThemeConstantOverride("minimum_character_width", 4);
        var slider = useSlider ? new HSlider { Step = 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(38, 13), TooltipText = name } : null;
        Container layout;
        if (caption is not null)
        {
            var stack = GameControls.Stack(2);
            var top = new HBoxContainer();
            var label = Note(caption);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            top.AddChild(label);
            top.AddChild(input);
            stack.AddChild(top);
            if (slider is not null) stack.AddChild(slider);
            layout = stack;
        }
        else
        {
            layout = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            if (slider is not null) layout.AddChild(slider);
            else input.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            layout.AddChild(input);
        }
        layout.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _refresh.Add(() =>
        {
            var min = binding.Min();
            var max = binding.Max();
            var value = binding.Read();
            SetRange(input, min, max, value);
            if (slider is not null) SetRange(slider, min, max, value);
        });
        void Changed(double value)
        {
            if (_refreshing || _pending is not null) return;
            binding.Write((int)value);
            Refresh();
        }
        input.ValueChanged += Changed;
        if (slider is not null) slider.ValueChanged += Changed;
        return layout;
    }

    private static void SetRange(global::Godot.Range control, int min, int max, int value)
    {
        // Set the upper bound first when expanding upwards, otherwise the lower bound first.
        if (min > control.MaxValue) control.MaxValue = max;
        control.MinValue = min;
        control.MaxValue = max;
        control.SetValueNoSignal(value);
    }

    private static HFlowContainer Choices(Container parent)
    {
        var row = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("h_separation", 5);
        row.AddThemeConstantOverride("v_separation", 5);
        parent.AddChild(row);
        return row;
    }

    private void Choice(Container parent, string name, Func<bool> selected, Action select)
        => Toggle(parent, name, selected, _ => select());

    private void Toggle(Container parent, string name, Func<bool> read, Action<bool> write)
    {
        var button = new Button { Text = name, ToggleMode = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 28) };
        parent.AddChild(button);
        _refresh.Add(() => button.SetPressedNoSignal(read()));
        button.Toggled += value =>
        {
            if (_refreshing || _pending is not null) return;
            write(value);
            Refresh();
        };
    }

    private void TextField(Container parent, string name, Func<string> read, Action<string> write)
    {
        var stack = GameControls.Stack(3);
        stack.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        parent.AddChild(stack);
        stack.AddChild(Note(name));
        var field = new LineEdit { Text = read(), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = name };
        field.AddThemeConstantOverride("minimum_character_width", 4);
        stack.AddChild(field);
        _refresh.Add(() => { if (field.Text != read()) field.Text = read(); });
        field.TextChanged += value => { if (!_refreshing && _pending is null) write(value); };
    }

    private void Refresh()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            foreach (var refresh in _refresh) refresh();
            var total = _generation.JunctionPercentTotal;
            _junctionTotal.Text = $"{total}% / 100%";
            _junctionTotal.AddThemeColorOverride("font_color", total == 100 ? GameTheme.Green : GameTheme.Amber);
            _status.Text = $"Segment size: {_generation.CurrentSegmentSize} | Junction total: {total}%";
            var validSeed = int.TryParse(_seed.Text, out _);
            _notice.Text = total != 100 ? "Junction percentages must total 100%." :
                !validSeed ? "Enter a valid integer universe seed." : "";
            _startButton.Disabled = _exploreButton.Disabled = _pending is not null || total != 100 || !validSeed;
        }
        finally { _refreshing = false; }
    }
    private SessionConfig CapturePreviewConfig()
    {
        if(!int.TryParse(_seed.Text,out var seed))throw new ArgumentException("Enter a valid integer universe seed.");
        if(_generation.JunctionPercentTotal!=100)throw new InvalidOperationException("Junction percentages must total 100.");
        return (_generation.BuildConfig(seed) with { UseConnectedPhysicalStairs=true,
            PhysicalMinPlanetRadius=_generation.MinPlanetSize,PhysicalMaxPlanetRadius=_generation.MaxPlanetSize }).WithPhysicalLevelSpacing();
    }

    private void Start(bool startInDungeon)
    {
        if (_pending is not null||_presets?.Busy==true||_preview?.Busy==true) return;
        if (!int.TryParse(_seed.Text, out var seed))
        {
            _status.Text = "Enter a valid integer universe seed.";
            return;
        }
        if (_generation.JunctionPercentTotal != 100)
        {
            _status.Text = "Junction percentages must total 100.";
            return;
        }
        try
        {
            _pending = _start(seed, startInDungeon);
            _notice.Text = "Generating world...";
            _tabs.Visible = false;
            _seed.Editable = false;
            _randomSeed.Disabled = true;
            _startButton.Disabled = _exploreButton.Disabled = _back.Disabled = true;
        }
        catch (Exception error) { GD.PushError(error.ToString()); _notice.Text = "Unable to start generation."; }
    }

    private void Poll()
    {
        if (_pending is not { IsCompleted: true } task) return;
        _pending = null;
        if (task.IsCompletedSuccessfully) { _onStarted(); return; }
        GD.PushError(task.Exception?.GetBaseException().ToString() ?? "Generation cancelled.");
        var error = task.Exception?.GetBaseException().Message ?? "Generation cancelled. Try again.";
        _tabs.Visible = true;
        _seed.Editable = true;
        _randomSeed.Disabled = _back.Disabled = false;
        Refresh();
        _notice.Text = error;
    }
}
