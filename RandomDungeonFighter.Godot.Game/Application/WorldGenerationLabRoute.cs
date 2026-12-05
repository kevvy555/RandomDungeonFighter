using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Host composition for the laboratory; independent of the current campaign.</summary>
public static class WorldGenerationLabRoute
{
    public static Control Create(Action back)
    {
        var root=new VBoxContainer();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var top=new HBoxContainer();
        root.AddChild(top);
        top.AddChild(new Label {Text="World Generation Lab"});
        Button(top,"Back",back);
        var split=new HSplitContainer {SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        root.AddChild(split);
        var preview=new WorldLabView {CustomMinimumSize=new Vector2(480,320),
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        split.AddChild(preview);
        var scroll=new ScrollContainer {CustomMinimumSize=new Vector2(400,0),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        split.AddChild(scroll);
        var margin=new MarginContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        margin.AddThemeConstantOverride("margin_left",12);margin.AddThemeConstantOverride("margin_right",18);
        margin.AddThemeConstantOverride("margin_top",8);margin.AddThemeConstantOverride("margin_bottom",12);
        scroll.AddChild(margin);
        var panel=new VBoxContainer {SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        margin.AddChild(panel);
        var summary=new Label {Text="No world generated.",AutowrapMode=TextServer.AutowrapMode.WordSmart};
        var status=new Label {Text="Generate a planet to begin.",AutowrapMode=TextServer.AutowrapMode.WordSmart};
        root.AddChild(summary);root.AddChild(status);
        root.MoveChild(summary,1);root.MoveChild(status,2);
        var progressLabel=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart};
        var progress=new ProgressBar {MinValue=0,MaxValue=100,CustomMinimumSize=new Vector2(0,22)};
        var cancel=new Button {Text="Cancel loading",Disabled=true};cancel.Pressed+=preview.CancelLoading;
        var loadRow=new HBoxContainer();root.AddChild(loadRow);root.MoveChild(loadRow,3);
        progress.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        loadRow.AddChild(progressLabel);loadRow.AddChild(progress);loadRow.AddChild(cancel);
        progress.Visible=progressLabel.Visible=false;
        var availability=new List<(Button Button,Func<bool> Enabled)>();
        void ActionButton(string caption,Action action,Func<bool> enabled)
        {
            var button=new Button {Text=caption};button.Pressed+=action;panel.AddChild(button);
            availability.Add((button,enabled));button.Disabled=!enabled();
            button.TooltipText="Requires the relevant lab view and no active loading job.";
        }
        preview.StatusChanged+=message=>
        {
            summary.Text=preview.WorldSummary;status.Text=message;
            var current=preview.LoadingProgress;
            progress.Visible=progressLabel.Visible=preview.Busy;
            progress.Indeterminate=current.Indeterminate;progress.Value=current.Percent;
            progressLabel.Text=current.Indeterminate?current.Stage:$"{current.Stage} ({current.Completed}/{current.Total})";
            cancel.Disabled=!preview.Busy;
            foreach(var (button,enabled) in availability)button.Disabled=!enabled();
        };
        var seed=Number(panel,"Universe seed",1729,int.MinValue,int.MaxValue,1);
        var showcase=new CheckButton {Text="MineIT showcase preset",ButtonPressed=true};panel.AddChild(showcase);
        var radiusOverride=Number(panel,"Planet radius km (0 = generated)",0,0,12000,10);
        ActionButton("Generate world (reset edits)",()=>preview.Generate((int)seed.Value,showcase.ButtonPressed,
            radiusOverride.Value==0?null:radiusOverride.Value*1000),()=>!preview.Busy);
        ActionButton("Galaxy catalogue overview",preview.GalaxyOverview,()=>!preview.Busy&&preview.HasWorld);
        ActionButton("Solar system overview",preview.SolarSystem,()=>!preview.Busy&&preview.HasWorld);
        ActionButton("Planet globe (click to land)",preview.PlanetGlobe,()=>!preview.Busy&&preview.HasWorld);
        var face=new OptionButton();
        foreach(var f in Enum.GetValues<CubeSphereFaceId>())face.AddItem(f.ToString(),(int)f);
        for(int i=0;i<face.ItemCount;i++)if(face.GetItemId(i)==(int)CubeSphereFaceId.PositiveZ)face.Select(i);
        panel.AddChild(new Label {Text="Surface location"});panel.AddChild(face);
        var u=Number(panel,"U",0,-1,1,.01);
        var v=Number(panel,"V",0,-1,1,.01);
        var resolution=Number(panel,"Surface subdivisions",24,8,64,8);
        var windowRadius=Number(panel,"Surface window radius (chunks)",1,1,3,1);
        var trees=new CheckButton {Text="Trees and rocks",ButtonPressed=true};panel.AddChild(trees);
        var water=new CheckButton {Text="Show water",ButtonPressed=true};panel.AddChild(water);water.Toggled+=preview.ShowWater;
        ActionButton("Load surface",()=>preview.Surface(new CubeSphereSurfaceAddress(
            (CubeSphereFaceId)face.GetSelectedId(),u.Value,v.Value,0),(int)resolution.Value,trees.ButtonPressed,(int)windowRadius.Value),()=>preview.CanLoadSurface);
        panel.AddChild(new HSeparator());
        panel.AddChild(new Label {Text="Hybrid volumetric patch"});
        var hybrid=new CheckButton {Text="Highlight height shell"};panel.AddChild(hybrid);
        hybrid.Toggled+=preview.HighlightHybrid;
        var cells=Number(panel,"Density cells per axis",24,8,64,8);
        var spacing=Number(panel,"Spacing (m)",1,.1,4,.1);
        ActionButton("Load density patch",()=>preview.Excavation((int)cells.Value,spacing.Value),()=>preview.CanLoadPatch);
        ActionButton("Resume active excavation",preview.ResumeExcavation,()=>preview.CanLoadPatch);
        var shape=new OptionButton();
        foreach(var s in Enum.GetValues<BrushKind>())shape.AddItem(s.ToString(),(int)s);
        panel.AddChild(shape);
        var x=Number(panel,"Brush X (m)",0,-128,128,.25);
        var y=Number(panel,"Brush Y (m)",-1,-128,128,.25);
        var z=Number(panel,"Brush Z (m)",0,-128,128,.25);
        var radius=Number(panel,"Brush radius / half extent (m)",3,.1,32,.1);
        void Brush(EditKind kind)=>preview.Edit(kind,(BrushKind)shape.GetSelectedId(),
            new Vector3D(x.Value,y.Value,z.Value),radius.Value);
        ActionButton("Remove terrain",()=>Brush(EditKind.Remove),()=>preview.CanEdit);
        ActionButton("Add terrain",()=>Brush(EditKind.Add),()=>preview.CanEdit);
        ActionButton("Carve test rooms and shaft",preview.TestDungeon,()=>preview.CanEdit);
        ActionButton("Reset edits",preview.ResetEdits,()=>!preview.Busy&&preview.HasWorld);
        ActionButton("Drop gravity probe",preview.DropProbe,()=>preview.CanEdit);
        ActionButton("Benchmark view (5 rebuilds)",preview.Benchmark,()=>preview.CanBenchmark);
        ActionButton("Benchmark 2 km surface route",preview.BenchmarkTravel,()=>preview.CanTravelBenchmark);
        ActionButton("Export last benchmark JSON",preview.ExportBenchmark,()=>preview.CanExportBenchmark);
        panel.AddChild(new Label {Text="Right-drag orbit; wheel zoom; focused viewport WASD, Q/E pan.\nOne active edited patch in memory. Reset edits before changing location or patch size. Bounded native seam and collision probe. Mixed LOD, production gameplay and asset parity are pending.",
            AutowrapMode=TextServer.AutowrapMode.WordSmart});
        return root;
    }

    private static SpinBox Number(Container parent,string label,double value,double min,double max,double step)
    {
        parent.AddChild(new Label {Text=label});
        var input=new SpinBox {MinValue=min,MaxValue=max,Step=step,Value=value};
        parent.AddChild(input);return input;
    }

    private static void Button(Container parent,string label,Action action)
    {
        var button=new Button {Text=label};button.Pressed+=action;parent.AddChild(button);
    }
}
