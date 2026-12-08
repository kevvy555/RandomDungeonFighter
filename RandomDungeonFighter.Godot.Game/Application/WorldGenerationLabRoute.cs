using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;
using RandomDungeonFighter.Godot.UI.WorldEngineLab;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Composition only: compact presentation and commands into the isolated lab.</summary>
public static class WorldGenerationLabRoute
{
    public static Control Create(Action back)
    {
        var preview=new WorldLabView {CustomMinimumSize=new Vector2(320,240)};
        var page=new CompactLabPage();
        page.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        page.Build(preview,back);
        BuildControls(page,preview);
        page.Poll=()=>Refresh(page,preview);
        preview.StatusChanged+=page.NoteStatus;
        return page;
    }

    private static void BuildControls(CompactLabPage page,WorldLabView preview)
    {
        var world=page.Section("World / navigation","Generate an original seeded world. Open catalogue, system or globe; click globe to choose a surface location.", "World");
        var seed=page.Number(world,"Seed",1729,int.MinValue,int.MaxValue,1,"Deterministic universe seed.",false);
        var showcase=page.Toggle(world,"MineIT showcase",true,"Use the original showcase system and planet.");
        var radiusOverride=page.Number(world,"Radius km",0,0,12000,10,"Zero uses generated radius; otherwise override initial planet radius.",false);
        page.Action(world,"Generate / reset",()=>preview.Generate((int)seed.Value,showcase.ButtonPressed,
            radiusOverride.Value==0?null:radiusOverride.Value*1000),()=>preview.CanGenerate,"Create a new world; clears session edits.");
        var nav=page.ButtonRow(world);
        page.Action(nav,"Galaxy",preview.GalaxyOverview,()=>preview.CanOverview,"Show generated catalogue regions.");
        page.Action(nav,"System",preview.SolarSystem,()=>preview.CanOverview,"Show bodies and orbital paths.");
        page.Action(nav,"Globe",preview.PlanetGlobe,()=>preview.CanOverview,"Sample planet globe; click a location to land.");
        var face=new OptionButton {TooltipText="Cube-sphere face to load.",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(var f in Enum.GetValues<CubeSphereFaceId>())face.AddItem(f.ToString(),(int)f);
        for(int i=0;i<face.ItemCount;i++)if(face.GetItemId(i)==(int)CubeSphereFaceId.PositiveZ)face.Select(i);
        world.AddChild(face);
        var u=page.Number(world,"U",0,-1,1,.01,"Horizontal coordinate on the selected cube face.");
        var v=page.Number(world,"V",0,-1,1,.01,"Vertical coordinate on the selected cube face.");
        var graphics=page.Section("Graphics / streaming","Wireframe is a viewport diagnostic; source textures are used when present. Reload surface to apply resolution, window and decorations.", "Graphics");
        var resolution=page.Number(graphics,"Subdivisions",24,8,64,8,"Surface mesh subdivisions per 1 km chunk.");
        var window=page.Number(graphics,"Window radius",1,1,3,1,"Number of chunks around the centre; higher values cost memory.");
        var toggles=page.ButtonRow(graphics);
        var trees=page.Toggle(toggles,"Trees",true,"Show or hide generated trees.",preview.ShowTrees);
        var rocks=page.Toggle(toggles,"Rocks",true,"Show or hide generated rocks.",preview.ShowRocks);
        page.Toggle(toggles,"Water",true,"Show or hide water meshes.",preview.ShowWater);
        page.Toggle(toggles,"Wireframe",false,"Switch viewport between normal graphics and wireframe.",preview.SetWireframe);
        page.Toggle(graphics,"Height shell",false,"Highlight the height-representable volume collar.",preview.HighlightHybrid);
        var streaming=page.ButtonRow(graphics);
        page.Toggle(streaming,"Stream",true,"Incremental surface streaming and origin rebase.",preview.SetStreaming);
        var predict=page.Number(graphics,"Predict s",6,0,30,1,"Velocity look-ahead in seconds.");predict.ValueChanged+=preview.SetPredictionSeconds;
        var budgets=page.ButtonRow(graphics);
        var workers=page.Number(budgets,"Workers",2,1,4,1,"Maximum surface workers including retiring tasks.",false);workers.ValueChanged+=preview.SetStreamWorkers;
        var attaches=page.Number(budgets,"Attach",1,1,3,1,"Maximum mesh attaches per frame.",false);attaches.ValueChanged+=preview.SetStreamAttaches;
        page.Action(world,"Load surface",()=>preview.Surface(new((CubeSphereFaceId)face.GetSelectedId(),u.Value,v.Value,0),
            (int)resolution.Value,true,(int)window.Value),()=>preview.CanLoadSurface,"Load selected surface; requires a world and no conflicting active edits.");
        BuildTerrain(page,preview);
        BuildCharacter(page,preview);
        BuildShip(page,preview);
        BuildGeology(page,preview);
        var bench=page.Section("Benchmarks","Run repeatable CPU rebuilds or a 2 km surface route; export actual measured frame intervals and memory.", "Benchmarks");
        var runs=page.ButtonRow(bench);
        page.Action(runs,"Rebuild x5",preview.Benchmark,()=>preview.CanBenchmark,"Benchmark the current surface or density view.");
        page.Action(runs,"Route 2 km",preview.BenchmarkTravel,()=>preview.CanTravelBenchmark,"Measure five surface stations.");
        page.Action(bench,"Export JSON",preview.ExportBenchmark,()=>preview.CanExportBenchmark,"Write the last measured report to the user directory.");
        var journey=page.ButtonRow(bench);
        page.Action(journey,"Record trip",preview.StartJourneyCapture,()=>!preview.JourneyRecording,"Record actual frame intervals and memory across the journey.");
        page.Action(journey,"Stop",preview.FinishJourneyCapture,()=>preview.JourneyRecording,"Finish the current journey capture.");
        page.Action(journey,"Export trip",preview.ExportJourney,()=>preview.CanExportJourney,"Export the recorded journey JSON.");
    }

    private static void BuildGeology(CompactLabPage page,WorldLabView preview)
    {
        var section=page.Section("Original geology","Inspect the original column beneath the character or camera focus. Player edits never move its horizons. This first batch does not generate ore bodies.", "Geology");
        var depth=page.Number(section,"Depth m",25,0,500000,1,"Depth below original ground, clamped to the planet centre.",false);
        var report=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,Text=preview.GeologyReport};
        page.Action(section,"Inspect column",()=>{preview.InspectGeology(depth.Value);report.Text=preview.GeologyReport;},
            ()=>preview.CanInspectGeology,"Sample original cover, host lithology and deformation at the current focus.");
        var width=page.Number(section,"Section width m",500,10,5000,10,"Horizontal width of the sampled original geology.");
        var sectionDepth=page.Number(section,"Section depth m",250,1,5000,1,"Vertical extent beneath centre original ground.");
        page.Toggle(section,"Geological colours",false,"Use high-contrast solid lithology colours on exposed sparse terrain; off uses procedural rock detail.",preview.SetGeologicalColours);
        var window=new Window {Title="Original geological section",Visible=false,Transient=true,Exclusive=true,MinSize=new Vector2I(620,450)};
        page.AddChild(window);window.CloseRequested+=()=>window.Hide();
        var layout=new VBoxContainer();window.AddChild(layout);layout.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var toolbar=new HBoxContainer();layout.AddChild(toolbar);
        var modes=new OptionButton();
        foreach(var mode in new[]{"3D cutaway","Vertical X section","Vertical Z section","Horizontal section","X-ray horizons"})modes.AddItem(mode);
        toolbar.AddChild(modes);
        var model=new LabGeologyViewport {CustomMinimumSize=new Vector2(400,250),SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        var slice=new HSlider {MinValue=0,MaxValue=100,Step=1,Value=50,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,TooltipText="Position of cut plane or depth as percentage of section."};
        toolbar.AddChild(slice);
        var wire=new CheckBox {Text="Wireframe"};toolbar.AddChild(wire);
        var close=new Button {Text="Close"};toolbar.AddChild(close);close.Pressed+=()=>window.Hide();
        var info=new Label {Text="Right or left drag to rotate; wheel zooms. Original geology, sampled at 16 x 16 columns."};layout.AddChild(info);
        layout.AddChild(model);
        var legend=new RichTextLabel {BbcodeEnabled=true,FitContent=true,CustomMinimumSize=new Vector2(0,44)};layout.AddChild(legend);
        void RefreshLegend()=>legend.Text=model.Legend;
        modes.ItemSelected+=i=>{model.SetMode((int)i);RefreshLegend();};
        slice.ValueChanged+=v=>{model.SetSlice(v);RefreshLegend();};
        wire.Toggled+=v=>{model.SetWire(v);RefreshLegend();};
        preview.GeologySectionReady+=data=>
        {
            window.PopupCentered(new Vector2I(1000,700));model.Display(data);RefreshLegend();
            info.Text=$"{data.Width:F0} m wide | {data.Depth:F0} m deep | {data.Step:F1} m sample spacing | {data.Address.FaceId} | drag orbit, wheel zoom";
        };
        page.Action(section,"Open 3D geology",()=>preview.ShowGeologySection(width.Value,sectionDepth.Value),
            ()=>preview.CanInspectGeology,"Open a separate rotatable original geological section with slice and X-ray controls.");
        section.AddChild(report);
        preview.StatusChanged+=_=>report.Text=preview.GeologyReport;
    }

    private static void BuildTerrain(CompactLabPage page,WorldLabView preview)
    {
        var terrain=page.Section("Terrain / excavation","Mine or carve directly for sparse body chunks; Legacy patch retains the old bounded diagnostic. Right drag orbits; wheel zooms; WASD/QE pans.", "Terrain");
        var cells=page.Number(terrain,"Cells",32,8,64,8,"Density cells per axis.");
        var spacing=page.Number(terrain,"Legacy spacing m",1,.1,4,.1,"Distance between density samples in the bounded legacy patch.");
        var loads=page.ButtonRow(terrain);
        page.Action(loads,"Legacy patch",()=>preview.Excavation((int)cells.Value,spacing.Value),()=>preview.CanLoadPatch,"Optional Cut 2 bounded patch diagnostic. Normal first-click mining uses sparse chunks.");
        page.Action(loads,"Resume",preview.ResumeExcavation,()=>preview.CanLoadPatch,"Return to the active excavation.");
        var quality=new OptionButton {TooltipText="Sparse volume sample spacing; smaller values produce finer meshes at higher CPU and memory cost.",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(var option in new[]{"Sparse spacing: 0.5 m (fine)","Sparse spacing: 1 m","Sparse spacing: 2 m","Sparse spacing: 4 m (coarse)"})quality.AddItem(option);
        quality.Select(0);quality.ItemSelected+=i=>preview.SetSparseSpacing(new[]{.5,1d,2d,4d}[(int)i]);terrain.AddChild(quality);
        page.Action(terrain,"Apply sparse resolution",preview.ApplySparseSpacing,()=>preview.CanApplySparseSpacing,"Rebuild existing volume and colliders with selected spacing; retained edits are unchanged.");
        var sparse=page.Number(terrain,"Resident m",64,32,128,16,"Sparse neighbourhood radius; edits outside remain retained.");sparse.ValueChanged+=preview.SetSparseRadius;
        var sparseBudget=page.Number(terrain,"Chunk budget",256,64,1024,64,"Maximum resident sparse body chunks; never limits the edit ledger.");sparseBudget.ValueChanged+=preview.SetSparseBudget;
        page.Action(terrain,"Prewarm density",preview.WarmDensity,()=>preview.CanWarmDensity,"Diagnostic: warm 343 procedural source samples and compare eight exact samples. Sparse promotion uses visible height triangles.");
        var shape=new OptionButton {TooltipText="Brush shape: sphere, box or capsule.",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(var s in Enum.GetValues<BrushKind>())shape.AddItem(s.ToString(),(int)s);
        terrain.AddChild(shape);
        var xyz=page.ButtonRow(terrain);
        var x=page.Number(xyz,"X",0,-128,128,.25,"Brush local east offset, metres.",false);
        var y=page.Number(xyz,"Y",-1,-128,128,.25,"Brush local height offset, metres.",false);
        var z=page.Number(xyz,"Z",0,-128,128,.25,"Brush local north offset, metres.",false);
        var radius=page.Number(terrain,"Brush m",3,.1,32,.1,"Sphere radius or box half extent in metres.");
        void Brush(EditKind kind)=>preview.Edit(kind,(BrushKind)shape.GetSelectedId(),new Vector3D(x.Value,y.Value,z.Value),radius.Value);
        var tools=page.ButtonRow(terrain);
        page.Action(tools,"Remove",()=>Brush(EditKind.Remove),()=>preview.CanEdit,"Subtract material at brush coordinates.");
        page.Action(tools,"Add",()=>Brush(EditKind.Add),()=>preview.CanEdit,"Add material at brush coordinates.");
        page.Action(tools,"Carve cave",preview.TestDungeon,()=>preview.CanCarve,"Carve the walkable ramp, two chambers, corridor and shaft.");
        var other=page.ButtonRow(terrain);
        page.Action(other,"Reset edits",preview.ResetEdits,()=>preview.CanOverview,"Clear edits in the current planet.");
        page.Action(other,"Drop probe",preview.DropProbe,()=>preview.CanDropProbe,"Drop a physical radial-gravity probe.");
    }

    private static void BuildCharacter(CompactLabPage page,WorldLabView preview)
    {
        var section=page.Section("Character","Spawn on solid terrain. Focus viewport: WASD, Shift run, Space jump, right drag aim, C camera, left click mine. First mining click raycasts and activates an editable region automatically.", "Character");
        var row=page.ButtonRow(section);
        page.Action(row,"Spawn",preview.SpawnCharacter,()=>preview.CanSpawnCharacter&&!preview.HasCharacter,"Find a clear terrain collider and spawn a human-sized capsule.");
        page.Action(row,"Remove",preview.RemoveCharacter,()=>!preview.Busy&&preview.HasCharacter,"Return to the orbit camera.");
        page.Toggle(row,"1st person",true,"Switch first and third person camera.",preview.SetFirstPerson);
        page.Toggle(row,"Lamp",true,"Enable the character headlamp.",preview.SetHeadlamp);
        page.Action(section,"Find safe spawn",preview.FindSafeSpawn,()=>preview.CanFindSafeSpawn,"Load a dry low-relief site without resetting the planet or sparse edits; then click Spawn.");
        page.Action(section,"Cancel terrain job",preview.CancelLoading,()=>preview.CanCancelSparse,"Cancel the background excavation or residency job; keep the previous terrain.");
        var radius=page.Number(section,"Mine radius",1.5,.5,4,.1,"Size of the spherical mining brush.");
        radius.ValueChanged+=preview.SetMiningRadius;
        var power=page.Number(section,"Dig depth m",1,1,100,1,"Distance into ground along aim; brush radius controls width. Large edits may take longer.");power.ValueChanged+=preview.SetMiningDepth;
        page.Action(section,"Inspect target",preview.InspectMiningTarget,()=>preview.CanInspectMiningTarget,"Read original geology at the aimed collider without mining.");
        var material=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,Text=preview.MiningGeology};section.AddChild(material);
        preview.StatusChanged+=_=>material.Text=preview.MiningGeology;
    }

    private static void BuildShip(CompactLabPage page,WorldLabView preview)
    {
        var section=page.Section("Ship / flight","Deploy beside a grounded character, board within 5 m, launch. Right drag orbits the ship; wheel zooms during autopilot. In space WASD/QE applies thrust. Select a rocky planet and cruise; land after collider checks. Return to the original planet to recover its edits.", "Ship");
        var row=page.ButtonRow(section);
        page.Action(row,"Deploy",preview.SpawnShip,()=>preview.CanSpawnShip,"Create a primitive ship on a clear nearby pad.");
        page.Action(row,"Board",preview.BoardShip,()=>preview.CanBoard,"Board within five metres.");
        page.Action(row,"Launch",preview.LaunchShip,()=>preview.CanLaunch||preview.ManualFlight&&!preview.Busy,"Ascend into the solar-system frame.");
        page.Action(section,"Manual takeoff",preview.ManualTakeoff,()=>preview.CanManualTakeoff,"WASD moves relative to orbit camera; E rises, Q descends. Click viewport to focus.");
        page.Action(section,"Land here",preview.RequestManualLand,()=>preview.CanManualLand,"Descend onto a checked dry level pad beneath the ship.");
        var speed=page.Number(section,"Flight m/s",100,10,500,10,"Manual atmospheric speed; holds for missing terrain.");speed.ValueChanged+=preview.SetManualSpeed;
        var cruise=page.Number(section,"Cruise speed x",1,.25,4,.25,"Live guided cruise time multiplier; automatically tapers before approach.");cruise.ValueChanged+=preview.SetCruiseDial;
        page.Toggle(section,"Hyperdrive (20x)",false,"Arm or disengage hyperdrive during cruise; automatically tapers before destination approach.",preview.SetHyperdrive);
        page.Action(row,"Exit",preview.DisembarkShip,()=>preview.CanDisembark,"Disembark onto clear ground.");
        page.Action(row,"Remove",preview.RemoveLandedShip,()=>preview.CanRemoveShip,"Remove the landed laboratory ship; retained edits are not affected.");
        var destination=new OptionButton {TooltipText="Select a generated rocky planet in the same system.",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        section.AddChild(destination);
        string[] ids=[];
        void Update()
        {
            var options=preview.FlightDestinations;
            if(ids.SequenceEqual(options.Select(x=>x.Id)))return;
            ids=options.Select(x=>x.Id).ToArray();destination.Clear();
            foreach(var p in options)destination.AddItem(p.Name);
            if(ids.Length>0)destination.Select(0);
        }
        preview.StatusChanged+=_=>Update();
        var travel=page.ButtonRow(section);
        page.Action(travel,"Cruise / land",()=>{if(destination.Selected>=0&&destination.Selected<ids.Length)preview.TravelTo(ids[destination.Selected]);},
            ()=>preview.CanCruise&&ids.Length>0,"Prepare destination, fly at accelerated simulation speed, then land.");
        page.Action(travel,"Abort cruise",preview.AbortCruise,()=>preview.CanAbortCruise,"Cancel guidance and retain physical position and velocity.");
    }

    private static void Refresh(CompactLabPage page,WorldLabView preview)
    {
        var progress=preview.LoadingProgress;
        page.UpdateLoading(preview.ModalLoading,progress.Stage,progress.Completed,progress.Total,preview.CancelLoading);
        page.SetDiagnostic("Performance",$"FPS {Engine.GetFramesPerSecond():F0}\nFrame interval {page.FrameMilliseconds:F2} ms\nGPU time N/A");
        page.SetDiagnostic("Memory",$"Managed {GC.GetTotalMemory(false)/1048576d:F1} MiB\nProcess {preview.ProcessWorkingSetBytes/1048576d:F1} MiB\nStatic {OS.GetStaticMemoryUsage()/1048576d:F1} MiB\nMissing source textures {preview.MissingTextures} (procedural fallback)\n{preview.MissingTextureNames}");
        page.SetDiagnostic("World",preview.WorldSummary);
        page.SetDiagnostic("Coordinates",preview.CoordinateDiagnostics);
        page.SetDiagnostic("Surface / streaming",preview.TerrainDiagnostics+"\n"+preview.StreamingDiagnostics+"\n"+preview.FarDiagnostics);
        page.SetDiagnostic("Volume",preview.VolumeDiagnostics+"\nSaved sites "+preview.RetainedSiteCount);
        page.SetDiagnostic("Physics",preview.PhysicsDiagnostics+"\n"+preview.CharacterDiagnostics+"\n"+preview.FlightDiagnostics);
        var stage=preview.Busy&&!preview.ModalLoading?$"\n{progress.Stage} {progress.Completed}/{progress.Total}":"";
        page.SetDiagnostic("Status",preview.ViewMode+stage+"\n"+preview.StatusText);
    }
}
