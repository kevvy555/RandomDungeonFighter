using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Transient tool controls only. The host injects rendering and file operations.</summary>
public sealed class BodyGenerationScreen
{
    public Control Root {get;}=new();
    private readonly Func<HeadParameters,HeadLandmarks,bool,bool,bool,string> _update;
    private readonly Func<string,int,string> _load;
    private readonly Func<string> _resetSource;
    private readonly Func<int,string> _benchmark;
    private readonly Label _source=GameControls.Text("Procedural oval head",14,GameTheme.Muted);
    private readonly Label _status=GameControls.Text("",14,GameTheme.Muted);
    private readonly Label _metrics=GameControls.Text("",14);
    private readonly Label _benchmarkText=GameControls.Text("",14);
    private readonly CheckBox _native=new(){Text="Native blend shapes (head close-up/import)"};
    private readonly CheckBox _wire=new(){Text="Show wireframe"};
    private readonly CheckBox _eyes=new(){Text="Show modular eyeballs",ButtonPressed=true};
    private readonly SpinBox _seed=new(){MinValue=0,MaxValue=int.MaxValue,Step=1,Value=42};
    private readonly OptionButton _yaw=new();
    private readonly HSlider[] _morph=new HSlider[6];
    private readonly HSlider[] _landmarks=new HSlider[9];
    private bool _editing;

    public BodyGenerationScreen(Control preview,Func<HeadParameters,HeadLandmarks,bool,bool,bool,string> update,
        Func<string,int,string> load,Func<string> resetSource,Func<int,string> benchmark,Action back,Control? hairControls=null,UpperBodyGenerationControls? upper=null,ArachnidGenerationControls? arachnid=null,Action<bool>? selectArachnid=null,MonsterGenerationControls? monster=null,SurfaceGenerationControls? surface=null,SerpentineGenerationControls? serpentine=null,Action<int>? selectPlan=null)
    {
        _update=update;_load=load;_resetSource=resetSource;_benchmark=benchmark;
        Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var margin=new MarginContainer();
        Root.AddChild(margin);margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})margin.AddThemeConstantOverride("margin_"+side,16);
        var layout=GameControls.Stack(10);margin.AddChild(layout);
        var bar=new HBoxContainer();layout.AddChild(bar);
        var title=GameControls.Text("Body Generation POC",28);
        title.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;bar.AddChild(title);
        bar.AddChild(GameControls.ActionButton("Back to main menu",back));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};layout.AddChild(columns);
        columns.AddChild(preview);
        var tabs=new TabContainer{Name="BodyGenerationTabs",CustomMinimumSize=new Vector2(365,0),
            SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        columns.AddChild(tabs);
        var general=AddTab(tabs,"General");
        var controls=AddTab(tabs,"Head");
        if(upper is not null)
        {
            AddTab(tabs,"Torso").AddChild(upper.Torso);
            AddTab(tabs,"Arms").AddChild(upper.Arms);
            AddTab(tabs,"Hands").AddChild(upper.Hands);
            AddTab(tabs,"Pelvis").AddChild(upper.Pelvis);
            AddTab(tabs,"Legs").AddChild(upper.Legs);
            AddTab(tabs,"Feet").AddChild(upper.Feet);
            general.AddChild(upper.General);
        }
        var hair=hairControls is not null?AddTab(tabs,"Hair"):null;
        var pose=upper is not null?AddTab(tabs,"Pose"):null;
        if(upper is not null)pose!.AddChild(upper.Pose);
        var diagnostics=AddTab(tabs,"Diagnostics");
        if(upper is not null)diagnostics.AddChild(upper.Diagnostics);
        var spiderActive=false;var snakeActive=false;
        var snakeTabs=new List<int>();
        var monsterTabs=new List<int>();
        var headBenchmark=GameControls.ActionButton("Benchmark 200 heads",RunBenchmark);
        if(arachnid is not null)
        {
            AddTab(tabs,"Arachnid").AddChild(arachnid.Root);
            general.AddChild(arachnid.General);pose?.AddChild(arachnid.PoseRoot);
            var selector=new OptionButton{Name="BodyPlanSelector"};
            selector.AddItem("Humanoid",0);selector.AddItem("Arachnid",1);
            if(serpentine is not null)selector.AddItem("Serpentine",2);
            general.AddChild(selector);general.MoveChild(selector,0);
            var spiderTab=tabs.GetTabCount()-1;
            void Select(int plan)
            {
                spiderActive=plan==1;snakeActive=plan==2;var human=plan==0;
                SetPlanTabs(tabs,plan,spiderTab,monsterTabs,snakeTabs);
                monster?.Activate(human);
                if(upper is not null){upper.General.Visible=human;upper.Pose.Visible=human;}
                headBenchmark.Visible=human;_benchmarkText.Visible=human;
                if(selectPlan is not null)selectPlan(plan);else selectArachnid?.Invoke(spiderActive);
                arachnid.Activate(spiderActive);serpentine?.Activate(snakeActive);Refresh();
            }
            selector.ItemSelected+=i=>Select((int)i);
            arachnid.Activate(false);tabs.SetTabHidden(spiderTab,true);
        }
        if(monster is not null)
        {
            general.AddChild(monster.General);
            monsterTabs.Add(tabs.GetTabCount());AddTab(tabs,"Anatomy").AddChild(monster.Anatomy);
            monsterTabs.Add(tabs.GetTabCount());AddTab(tabs,"Attachments").AddChild(monster.Attachments);
            pose?.AddChild(monster.Pose);
            monster.PresetApplied+=p=>{upper?.SetMorphology(p.Body);SetMorph(p.Head);};
        }
        if(surface is not null)AddTab(tabs,"Surface").AddChild(surface.Root);
        if(serpentine is not null)
        {
            general.AddChild(serpentine.General);
            foreach(var (name,panel) in serpentine.Tabs)
            {
                var index=tabs.GetTabCount();snakeTabs.Add(index);AddTab(tabs,name).AddChild(panel);tabs.SetTabHidden(index,true);
            }
            serpentine.Activate(false);
        }
        general.AddChild(GameControls.Text("Drag left mouse to orbit | Wheel to zoom",14,GameTheme.Muted));
        controls.AddChild(_source);
        controls.AddChild(GameControls.Text("Morphology",19,GameTheme.Gold));
        _morph[0]=Slider(controls,"Head size",0,1,.5);
        _morph[1]=Slider(controls,"Nose size",0,1,.5);
        _morph[2]=Slider(controls,"Eye size",0,1,.5);
        _morph[3]=Slider(controls,"Mouth size",0,1,.5);
        _morph[4]=Slider(controls,"Ear size",0,1,.5);
        _morph[5]=Slider(controls,"Chin size",0,1,.5);
        general.AddChild(_wire);
        controls.AddChild(_native);controls.AddChild(_eyes);
        foreach(var box in new[]{_native,_wire,_eyes})box.Toggled+=_=>Refresh();
        general.AddChild(GameControls.Text("Seed",16));general.AddChild(_seed);
        general.AddChild(GameControls.ActionButton("Generate from seed",()=>{
            var seed=(int)_seed.Value;if(snakeActive)serpentine?.GenerateFromSeed(seed);else if(spiderActive)arachnid?.GenerateFromSeed(seed);else if(monster is not null)monster.GenerateFromSeed(seed);else{SetMorph(HeadParameters.FromSeed(seed));upper?.GenerateFromSeed(seed);}}));
        general.AddChild(GameControls.ActionButton("Randomise",()=>{
            _seed.Value=Random.Shared.Next();var seed=(int)_seed.Value;
            if(spiderActive)arachnid?.GenerateFromSeed(seed);else if(monster is not null)monster.GenerateFromSeed(seed);else{SetMorph(HeadParameters.FromSeed(seed));upper?.GenerateFromSeed(seed);}}));
        controls.AddChild(GameControls.ActionButton("Reset head morphology",()=>SetMorph(HeadParameters.Neutral)));
        if(hair is not null&&hairControls is not null)hair.AddChild(hairControls);
        controls.AddChild(GameControls.Text("Import and landmark calibration",19,GameTheme.Gold));
        controls.AddChild(GameControls.Text("GLB must face +Z after rotation. Static head; clay preview.",13,GameTheme.Muted));
        foreach(var angle in new[]{0,90,180,270})_yaw.AddItem($"Import yaw {angle} degrees",angle);
        controls.AddChild(_yaw);
        var picker=new FileDialog{FileMode=FileDialog.FileModeEnum.OpenFile,Access=FileDialog.AccessEnum.Filesystem,
            Filters=["*.glb ; GLB head"],Title="Select a static head GLB"};
        Root.AddChild(picker);
        picker.FileSelected+=path=>ChangeSource(()=>_load(path,_yaw.GetSelectedId()));
        controls.AddChild(GameControls.ActionButton("Import head GLB",()=>picker.PopupCenteredRatio(.8f)));
        controls.AddChild(GameControls.ActionButton("Use procedural head",()=>ChangeSource(_resetSource)));
        var l=HeadLandmarks.Default;
        _landmarks[0]=Slider(controls,"Eye half-spacing",.15,.65,l.EyeSpacing);
        _landmarks[1]=Slider(controls,"Eye height",-.6,.6,l.EyeHeight);
        _landmarks[2]=Slider(controls,"Eye surface depth",.05,1.5,l.EyeSurfaceDepth);
        _landmarks[3]=Slider(controls,"Nose height",-.65,.65,l.NoseHeight);
        _landmarks[4]=Slider(controls,"Nose region width",.08,.4,l.NoseRegionWidth);
        _landmarks[5]=Slider(controls,"Nose region height",.12,.55,l.NoseRegionHeight);
        _landmarks[6]=Slider(controls,"Mouth height",-.8,.2,l.MouthHeight);
        _landmarks[7]=Slider(controls,"Ear height",-.55,.55,l.EarHeight);
        _landmarks[8]=Slider(controls,"Chin height",-.95,-.35,l.ChinHeight);
        controls.AddChild(GameControls.ActionButton("Reset landmarks",()=>{ResetLandmarks();Refresh();}));
        layout.AddChild(_status);
        diagnostics.AddChild(_metrics);
        diagnostics.AddChild(headBenchmark);
        diagnostics.AddChild(_benchmarkText);
        foreach(var label in new[]{_source,_status,_metrics,_benchmarkText})
            label.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        tabs.CurrentTab=upper is null?1:0;
        Refresh();
    }

    private static void SetPlanTabs(TabContainer tabs,int plan,int spiderTab,IReadOnlyList<int> monsterTabs,IReadOnlyList<int> snakeTabs)
    {
        tabs.CurrentTab=0;
        for(var i=1;i<tabs.GetTabCount();i++)
        {
            var name=tabs.GetTabTitle(i);
            var hidden=snakeTabs.Contains(i)?plan!=2:i==spiderTab?plan!=1:
                monsterTabs.Contains(i)||name is "Head" or "Torso" or "Arms" or "Hands" or "Pelvis" or "Legs" or "Feet"?plan!=0:
                name is "Hair" or "Pose" or "Surface"?plan==2:false;
            tabs.SetTabHidden(i,hidden);
        }
    }

    private static VBoxContainer AddTab(TabContainer tabs,string name)
    {
        var content=GameControls.Stack(6);
        var scroll=GameControls.Scroll(content);
        scroll.Name=name;
        scroll.HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled;
        tabs.AddChild(scroll);
        return content;
    }

    private HSlider Slider(VBoxContainer parent,string name,double min,double max,double initial)
    {
        var label=GameControls.Text($"{name}: {initial:F2}",14);
        var slider=new HSlider{MinValue=min,MaxValue=max,Step=.01,Value=initial,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        parent.AddChild(label);parent.AddChild(slider);
        slider.ValueChanged+=value=>{label.Text=$"{name}: {value:F2}";Refresh();};
        return slider;
    }

    private void SetMorph(HeadParameters p)
    {
        _editing=true;
        try{var values=new[]{p.HeadSize,p.NoseSize,p.EyeSize,p.MouthSize,p.EarSize,p.ChinSize};for(var i=0;i<values.Length;i++)_morph[i].Value=values[i];}
        finally{_editing=false;}
        Refresh();
    }

    private void ResetLandmarks()
    {
        var p=HeadLandmarks.Default;
        var values=new[]{p.EyeSpacing,p.EyeHeight,p.EyeSurfaceDepth,p.NoseHeight,p.NoseRegionWidth,p.NoseRegionHeight,p.MouthHeight,p.EarHeight,p.ChinHeight};
        _editing=true;
        try{for(var i=0;i<values.Length;i++)_landmarks[i].Value=values[i];}
        finally{_editing=false;}
    }

    private void ChangeSource(Func<string> change)
    {
        try
        {
            _source.Text=change();ResetLandmarks();SetMorph(HeadParameters.Neutral);
            _benchmarkText.Text="";
        }
        catch(Exception error){_status.Text=error.Message;GD.PushWarning(error.ToString());}
    }

    private void Refresh()
    {
        if(_editing||_morph.Any(x=>x is null)||_landmarks.Any(x=>x is null))return;
        try
        {
            var p=new HeadParameters((float)_morph[0].Value,(float)_morph[1].Value,(float)_morph[2].Value,
                (float)_morph[3].Value,(float)_morph[4].Value,(float)_morph[5].Value);
            var l=new HeadLandmarks((float)_landmarks[0].Value,(float)_landmarks[1].Value,(float)_landmarks[2].Value,
                (float)_landmarks[3].Value,(float)_landmarks[4].Value,(float)_landmarks[5].Value,
                (float)_landmarks[6].Value,(float)_landmarks[7].Value,(float)_landmarks[8].Value);
            _metrics.Text=_update(p,l,_native.ButtonPressed,_wire.ButtonPressed,_eyes.ButtonPressed);
            _status.Text="";
        }
        catch(Exception error){_status.Text=error.Message;GD.PushWarning(error.ToString());}
    }

    private void RunBenchmark()
    {
        try{_benchmarkText.Text=_benchmark((int)_seed.Value);}
        catch(Exception error){_status.Text=error.Message;GD.PushWarning(error.ToString());}
    }
}
