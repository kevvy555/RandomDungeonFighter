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
    private readonly Label _status = GameControls.Text("", 15, GameTheme.Muted);
    private readonly Button _startButton, _exploreButton, _back;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly global::Godot.Timer _poll = new() { Autostart = true, WaitTime = .05 };
    private Task? _pending;
    private bool _refreshing;
    private DungeonPresetPanel? _presets;
    private DungeonPreviewPanel? _preview;
    public Control Root { get; }

    public DungeonGenerationScreen(GenerationController generation, Func<int, bool, Task> start, Action onStarted, Action back,
        Func<Task<DungeonPresetsDocument>>? loadPresets=null,Func<DungeonPresetsDocument,Task>? savePresets=null,
        Func<Func<SessionConfig>,DungeonPreviewPanel>? previewFactory=null)
    {
        _generation = generation;
        _start = start;
        _onStarted = onStarted;
        var margin = new MarginContainer();
        Root = margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        var stack = GameControls.Stack();
        margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Dungeon generation", 32));
        stack.AddChild(GameControls.Text("Universe seed"));
        stack.AddChild(_seed);
        stack.AddChild(GameControls.ActionButton("Randomise universe seed", () => _seed.Text = System.Environment.TickCount.ToString()));
        stack.AddChild(_tabs);
        Build0(Page("World"));
        Build1(Page("Rooms"));
        Build2(Page("Corridors and doors"));
        Build3(Page("Junctions and placement"));
        Build4(Page("Monsters"));
        if(loadPresets is not null&&savePresets is not null)
        {
            _presets=new DungeonPresetPanel(_generation,loadPresets,savePresets);Page("Presets").AddChild(_presets.Root);
        }
        if(previewFactory is not null)
        {
            _preview=previewFactory(CapturePreviewConfig);Page("3D preview").AddChild(_preview.Root);
        }
        stack.AddChild(_status);
        var actions = new HBoxContainer();
        stack.AddChild(actions);
        _startButton = GameControls.ActionButton("Start Game", () => Start(true));
        _exploreButton = GameControls.ActionButton("Explore Planet", () => Start(false));
        _back = GameControls.ActionButton("Back", ()=>{if(_pending is null&&_presets?.Busy!=true&&_preview?.Busy!=true)back();});
        actions.AddChild(_back);
        actions.AddChild(_exploreButton);
        actions.AddChild(_startButton);
        Root.AddChild(_poll);
        _poll.Timeout += Poll;
        _generation.OnDerivedBoundsChanged += Refresh;
        Root.TreeExiting += () => _generation.OnDerivedBoundsChanged -= Refresh;
        Refresh();
    }

    private VBoxContainer Page(string name)
    {
        var content = GameControls.Stack(8);
        var scroll = GameControls.Scroll(content);
        scroll.Name = name;
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        _tabs.AddChild(scroll);
        return content;
    }

    private void Build0(VBoxContainer content)
    {
        Number(content, "Segment size index", () => _generation.SegmentSizeIndex, () => 0, () => SegmentSize.AllowedSizes.Length - 1, _generation.SetSegmentSizeIndex);
        Number(content, "Minimum planet size", () => _generation.MinPlanetSize, () => 1, () => 10, _generation.SetMinPlanetSize);
        Number(content, "Maximum planet size", () => _generation.MaxPlanetSize, () => 1, () => 10, _generation.SetMaxPlanetSize);
        Number(content, "Minimum level Z", () => _generation.MinLevel, () => _generation.LevelSliderMin, () => _generation.LevelSliderMax, _generation.SetMinLevel);
        Number(content, "Maximum level Z", () => _generation.MaxLevel, () => _generation.LevelSliderMin, () => _generation.LevelSliderMax, _generation.SetMaxLevel);
        Number(content, "Minimum segments", () => _generation.MinSegments, () => 1, () => _generation.SegmentSliderMax, _generation.SetMinSegments);
        Number(content, "Maximum segments", () => _generation.MaxSegments, () => 1, () => _generation.SegmentSliderMax, _generation.SetMaxSegments);
        Number(content, "Minimum dungeons", () => _generation.MinDungeonCount, () => 1, () => _generation.DungeonCountSliderMax, _generation.SetMinDungeonCount);
        Number(content, "Maximum dungeons", () => _generation.MaxDungeonCount, () => 1, () => _generation.DungeonCountSliderMax, _generation.SetMaxDungeonCount);
        Number(content, "Minimum levels per dungeon", () => _generation.MinDungeonLevels, () => _generation.MinDungeonLevelsMin, () => _generation.MinDungeonLevelsMax, _generation.SetMinDungeonLevels);
        Number(content, "Maximum levels per dungeon", () => _generation.MaxDungeonLevels, () => _generation.MaxDungeonLevelsMin, () => _generation.MaxDungeonLevelsMax, _generation.SetMaxDungeonLevels);
        Number(content, "Minimum level gap", () => Math.Max(SessionConfig.MinimumPhysicalLevelSpacing,_generation.MinLevelSpacing), () => SessionConfig.MinimumPhysicalLevelSpacing, () => _generation.MinLevelSpacingMax, _generation.SetMinLevelSpacing);
        Number(content, "Maximum level gap", () => Math.Max(SessionConfig.MinimumPhysicalLevelSpacing,_generation.MaxLevelSpacing), () => SessionConfig.MinimumPhysicalLevelSpacing, () => _generation.MaxLevelSpacingMax, _generation.SetMaxLevelSpacing);
        content.AddChild(GameControls.Text("Physical levels require at least one solid voxel between floors.",14,GameTheme.Muted));
        Toggle(content, "All segments", () => _generation.AllSegments, _generation.SetAllSegments);
        Toggle(content, "Random segments", () => _generation.RandomSegments, _generation.SetRandomSegments);
        TextField(content, "Galaxy name", () => _generation.GalaxyName, value => _generation.GalaxyName = value);
        TextField(content, "Solar system name", () => _generation.SolarSystemName, value => _generation.SolarSystemName = value);
        TextField(content, "Celestial body name", () => _generation.CelestialBodyName, value => _generation.CelestialBodyName = value);
        TextField(content, "Dungeon name", () => _generation.DungeonName, value => _generation.DungeonName = value);
    }

    private void Build1(VBoxContainer content)
    {
        Number(content, "Minimum room count", () => _generation.MinRoomCount, () => _generation.MinRoomCountMin, () => _generation.MinRoomCountMax, _generation.SetMinRoomCount);
        Number(content, "Room count", () => _generation.RoomCount, () => _generation.RoomCountMin, () => _generation.RoomCountMax, _generation.SetRoomCount);
        Number(content, "Minimum room size", () => _generation.MinRoomSize, () => _generation.MinRoomSizeMin, () => _generation.MinRoomSizeMax, _generation.SetMinRoomSize);
        Number(content, "Maximum room size", () => _generation.MaxRoomSize, () => _generation.MaxRoomSizeMin, () => _generation.MaxRoomSizeMax, _generation.SetMaxRoomSize);
        Number(content, "Minimum room spacing", () => _generation.MinRoomSpacing, () => _generation.MinRoomSpacingMin, () => _generation.MinRoomSpacingMax, _generation.SetMinRoomSpacing);
        Number(content, "Maximum room spacing", () => _generation.MaxRoomSpacing, () => _generation.MaxRoomSpacingMin, () => _generation.MaxRoomSpacingMax, _generation.SetMaxRoomSpacing);
        Number(content, "Minimum passage width", () => _generation.MinPassageWidth, () => _generation.MinPassageWidthMin, () => _generation.MinPassageWidthMax, _generation.SetMinPassageWidth);
        Number(content, "Maximum passage width", () => _generation.MaxPassageWidth, () => _generation.MaxPassageWidthMin, () => _generation.MaxPassageWidthMax, _generation.SetMaxPassageWidth);
        Number(content, "Minimum polygon vertices", () => _generation.MinPolygonVertices, () => _generation.MinPolygonVerticesMin, () => _generation.MinPolygonVerticesMax, _generation.SetMinPolygonVertices);
        Number(content, "Maximum polygon vertices", () => _generation.MaxPolygonVertices, () => _generation.MaxPolygonVerticesMin, () => _generation.MaxPolygonVerticesMax, _generation.SetMaxPolygonVertices);
        Toggle(content, "Circles", () => _generation.EnableCircles, v => _generation.EnableCircles = v);
        Toggle(content, "Squares", () => _generation.EnableSquares, v => _generation.EnableSquares = v);
        Toggle(content, "Rectangles", () => _generation.EnableRectangles, v => _generation.EnableRectangles = v);
        Toggle(content, "Polygons", () => _generation.EnablePolygons, v => _generation.EnablePolygons = v);
    }

    private void Build2(VBoxContainer content)
    {
        Number(content, "Minimum corridor length", () => _generation.MinCorridorLength, () => _generation.MinCorridorLengthMin, () => _generation.MinCorridorLengthMax, _generation.SetMinCorridorLength);
        Number(content, "Maximum corridor length", () => _generation.MaxCorridorLength, () => _generation.MaxCorridorLengthMin, () => _generation.MaxCorridorLengthMax, _generation.SetMaxCorridorLength);
        Number(content, "Minimum corridor width", () => _generation.MinCorridorWidth, () => _generation.MinCorridorWidthMin, () => _generation.MinCorridorWidthMax, _generation.SetMinCorridorWidth);
        Number(content, "Maximum corridor width", () => _generation.MaxCorridorWidth, () => _generation.MaxCorridorWidthMin, () => _generation.MaxCorridorWidthMax, _generation.SetMaxCorridorWidth);
        Number(content, "Minimum doors per corridor", () => _generation.MinDoorsPerCorridor, () => _generation.MinDoorsPerCorridorMin, () => _generation.MinDoorsPerCorridorMax, _generation.SetMinDoorsPerCorridor);
        Number(content, "Maximum doors per corridor", () => _generation.MaxDoorsPerCorridor, () => _generation.MaxDoorsPerCorridorMin, () => _generation.MaxDoorsPerCorridorMax, _generation.SetMaxDoorsPerCorridor);
        Number(content, "Minimum doors per room", () => _generation.MinDoorsPerRoom, () => _generation.MinDoorsPerRoomMin, () => _generation.MinDoorsPerRoomMax, _generation.SetMinDoorsPerRoom);
        Number(content, "Maximum doors per room", () => _generation.MaxDoorsPerRoom, () => _generation.MaxDoorsPerRoomMin, () => _generation.MaxDoorsPerRoomMax, _generation.SetMaxDoorsPerRoom);
        Number(content, "Minimum door width", () => _generation.MinDoorWidth, () => _generation.MinDoorWidthMin, () => _generation.MinDoorWidthMax, _generation.SetMinDoorWidth);
        Number(content, "Maximum door width", () => _generation.MaxDoorWidth, () => _generation.MaxDoorWidthMin, () => _generation.MaxDoorWidthMax, _generation.SetMaxDoorWidth);
        Number(content, "Minimum door spacing", () => _generation.MinimumDoorSpacing, () => _generation.MinimumDoorSpacingMin, () => _generation.MinimumDoorSpacingMax, _generation.SetMinimumDoorSpacing);
        Number(content, "Locked doors %", () => _generation.LockedDoorPercent, () => _generation.LockedDoorPercentMin, () => _generation.LockedDoorPercentMax, _generation.SetLockedDoorPercent);
        var swing = new OptionButton();
        foreach (var mode in Enum.GetValues<DoorSwingMode>())
            swing.AddItem(mode.ToString(), (int)mode);
        swing.Select(swing.GetItemIndex((int)_generation.DoorSwingMode));
        _refresh.Add(()=>swing.Select(swing.GetItemIndex((int)_generation.DoorSwingMode)));
        swing.ItemSelected += _ => {if(!_refreshing&&_pending is null)_generation.SetDoorSwingMode((DoorSwingMode)swing.GetSelectedId());};
        content.AddChild(GameControls.Text("Door swing mode"));
        content.AddChild(swing);
    }

    private void Build3(VBoxContainer content)
    {
        Number(content, "Junction room chance %", () => _generation.JunctionRoomChancePercent, () => 0, () => 100, _generation.SetJunctionRoomChancePercent);
        Number(content, "Cross %", () => _generation.CrossJunctionPercent, () => 0, () => 100, _generation.SetCrossJunctionPercent);
        Number(content, "T-junction %", () => _generation.TJunctionPercent, () => 0, () => 100, _generation.SetTJunctionPercent);
        Number(content, "Right turn %", () => _generation.RightTurnPercent, () => 0, () => 100, _generation.SetRightTurnPercent);
        Number(content, "Left turn %", () => _generation.LeftTurnPercent, () => 0, () => 100, _generation.SetLeftTurnPercent);
        Number(content, "Dead end %", () => _generation.DeadEndPercent, () => 0, () => 100, _generation.SetDeadEndPercent);
        Number(content, "Minimum structure spacing", () => _generation.MinimumStructureSpacing, () => _generation.MinimumStructureSpacingMin, () => _generation.MinimumStructureSpacingMax, _generation.SetMinimumStructureSpacing);
        Number(content, "Maximum placement attempts", () => _generation.MaxPlacementAttempts, () => _generation.MaxPlacementAttemptsMin, () => _generation.MaxPlacementAttemptsMax, _generation.SetMaxPlacementAttempts);
        Number(content, "Stair chance %", () => _generation.StairChancePercent, () => 1, () => 100, _generation.SetStairChancePercent);
        Number(content, "Dungeon seed", () => _generation.DungeonSeed, () => int.MinValue, () => int.MaxValue, _generation.SetDungeonSeed);
    }

    private void Build4(VBoxContainer content)
    {
        Number(content, "Base budget", () => _generation.MonsterBaseBudget, () => _generation.MonsterBaseBudgetMin, () => _generation.MonsterBaseBudgetMax, _generation.SetMonsterBaseBudget);
        Number(content, "Maximum per room", () => _generation.MaxMonstersPerRoom, () => _generation.MaxMonstersPerRoomMin, () => _generation.MaxMonstersPerRoomMax, _generation.SetMaxMonstersPerRoom);
        Number(content, "Maximum per corridor", () => _generation.MaxMonstersPerCorridor, () => _generation.MaxMonstersPerCorridorMin, () => _generation.MaxMonstersPerCorridorMax, _generation.SetMaxMonstersPerCorridor);
        Number(content, "Maximum per level", () => _generation.MonsterMaxPerLevel, () => _generation.MonsterMaxPerLevelMin, () => _generation.MonsterMaxPerLevelMax, _generation.SetMonsterMaxPerLevel);
    }

    private void Number(VBoxContainer parent, string name, Func<int> read, Func<int> min,
        Func<int> max, Action<int> write)
    {
        var row = new HBoxContainer();
        parent.AddChild(row);
        var label = GameControls.Text(name);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(label);
        var slider = new SpinBox { Step = 1, CustomMinimumSize = new Vector2(180, 0) };
        row.AddChild(slider);
        _refresh.Add(() =>
        {
            slider.MinValue = min();
            slider.MaxValue = max();
            slider.SetValueNoSignal(read());
        });
        slider.ValueChanged += value =>
        {
            if (_refreshing || _pending is not null) return;
            write((int)value);
            Refresh();
        };
    }

    private void Toggle(VBoxContainer parent, string name, Func<bool> read, Action<bool> write)
    {
        var box = new CheckBox { Text = name };
        parent.AddChild(box);
        _refresh.Add(() => box.SetPressedNoSignal(read()));
        box.Toggled += value => { if (!_refreshing && _pending is null) { write(value); Refresh(); } };
    }

    private void TextField(VBoxContainer parent, string name, Func<string> read, Action<string> write)
    {
        parent.AddChild(GameControls.Text(name));
        var field = new LineEdit { Text = read() };
        _refresh.Add(()=>field.Text=read());
        field.TextChanged += value=>{if(!_refreshing&&_pending is null)write(value);};
        parent.AddChild(field);
    }

    private void Refresh()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            foreach (var refresh in _refresh) refresh();
            _status.Text = $"Segment size: {_generation.CurrentSegmentSize} | Junction total: {_generation.JunctionPercentTotal}%";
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
            _status.Text = "Generating world...";
            _tabs.Visible = false;
            _seed.Editable = false;
            _startButton.Disabled = _exploreButton.Disabled = _back.Disabled = true;
        }
        catch (Exception error) { GD.PushError(error.ToString()); _status.Text = "Unable to start generation."; }
    }

    private void Poll()
    {
        if (_pending is not { IsCompleted: true } task) return;
        _pending = null;
        if (task.IsCompletedSuccessfully) { _onStarted(); return; }
        GD.PushError(task.Exception?.GetBaseException().ToString() ?? "Generation cancelled.");
        _status.Text = task.Exception?.GetBaseException().Message ?? "Generation cancelled. Try again.";
        _tabs.Visible = true;
        _seed.Editable = true;
        _startButton.Disabled = _exploreButton.Disabled = _back.Disabled = false;
    }
}
