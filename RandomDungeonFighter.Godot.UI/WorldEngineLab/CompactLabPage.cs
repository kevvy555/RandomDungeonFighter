using Godot;

namespace RandomDungeonFighter.Godot.UI.WorldEngineLab;

/// <summary>Presentation only. Polls operation state each frame, independent of infrequent status events.</summary>
public partial class CompactLabPage : VBoxContainer
{
    private TabContainer _controlTabs=null!;
    private readonly Dictionary<string,VBoxContainer> _controlPages=new();
    private VBoxContainer _diagnostics=null!;
    private PanelContainer _loading=null!;
    private Label _stage=null!,_elapsed=null!,_error=null!;
    private ProgressBar _progress=null!;
    private Button _cancel=null!;
    private readonly Dictionary<string,Label> _values=new();
    private readonly List<(Button Button,Func<bool> Enabled)> _actions=[];
    private Action? _cancelAction;
    private double _busySeconds,_refreshSeconds;
    private bool _wasBusy;
    public Action? Poll {get;set;}
    public double FrameMilliseconds {get;private set;}
    public bool LoadingVisible=>_loading?.Visible==true;
    public string LoadingStage=>_stage?.Text??"";
    public double LoadingPercent=>_progress?.Value??0;

    public void Build(Control viewport,Action back)
    {
        Theme=new Theme {DefaultFontSize=13};
        var normal=new StyleBoxFlat {BgColor=new Color("#303940"),ContentMarginLeft=4,ContentMarginRight=4,ContentMarginTop=1,ContentMarginBottom=1};
        foreach(var type in new[]{"Button","OptionButton","CheckButton"})
            foreach(var state in new[]{"normal","hover","pressed","focus"})Theme.SetStylebox(state,type,normal);
        var disabled=new StyleBoxFlat {BgColor=new Color("#24292d"),ContentMarginLeft=4,ContentMarginRight=4,ContentMarginTop=1,ContentMarginBottom=1};
        Theme.SetStylebox("disabled","Button",disabled);
        Theme.SetConstant("separation","VBoxContainer",2);
        Theme.SetConstant("separation","HBoxContainer",4);
        var header=new HBoxContainer();AddChild(header);
        header.AddChild(new Label {Text="WORLD ENGINE LAB",SizeFlagsHorizontal=SizeFlags.ExpandFill});
        var scale=new OptionButton {TooltipText="Change compact lab font size."};
        foreach(int size in new[]{11,12,13,14,16})scale.AddItem(size.ToString(),size);
        scale.Select(2);scale.ItemSelected+=i=>Theme.DefaultFontSize=scale.GetItemId((int)i);header.AddChild(scale);
        var exit=new Button {Text="Back",TooltipText="Leave the laboratory."};exit.Pressed+=back;header.AddChild(exit);
        var columns=new HBoxContainer {SizeFlagsVertical=SizeFlags.ExpandFill};AddChild(columns);
        var diagnosticsScroll=new ScrollContainer {CustomMinimumSize=new Vector2(235,0),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Auto,VerticalScrollMode=ScrollContainer.ScrollMode.Auto};
        columns.AddChild(diagnosticsScroll);
        _diagnostics=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        diagnosticsScroll.AddChild(_diagnostics);
        var center=new Control {SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(320,240)};
        columns.AddChild(center);center.AddChild(viewport);viewport.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        BuildControlTabs(columns);
        BuildOverlay(center);
        _error=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,MaxLinesVisible=3,Text="No recent errors."};
        _diagnostics.AddChild(_error);
    }

    private void BuildControlTabs(Container columns)
    {
        _controlTabs=new TabContainer {CustomMinimumSize=new Vector2(365,0),SizeFlagsVertical=SizeFlags.ExpandFill,ClipTabs=true};
        columns.AddChild(_controlTabs);
        foreach(var category in new[]{"World","Graphics","Terrain","Character","Ship","Geology","Benchmarks"})
        {
            var scroll=new ScrollContainer {Name=category,HorizontalScrollMode=ScrollContainer.ScrollMode.Auto,
                VerticalScrollMode=ScrollContainer.ScrollMode.Auto,SizeFlagsVertical=SizeFlags.ExpandFill};
            _controlTabs.AddChild(scroll);
            var content=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
            scroll.AddChild(content);
            _controlPages.Add(category,content);
        }
        _controlTabs.CurrentTab=0;
    }

    private void BuildOverlay(Control center)
    {
        _loading=new PanelContainer {CustomMinimumSize=new Vector2(300,100),MouseFilter=MouseFilterEnum.Stop};
        center.AddChild(_loading);_loading.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _loading.OffsetLeft=-160;_loading.OffsetRight=160;_loading.OffsetTop=-65;_loading.OffsetBottom=65;
        var box=new VBoxContainer();_loading.AddChild(box);
        _stage=new Label {HorizontalAlignment=HorizontalAlignment.Center,AutowrapMode=TextServer.AutowrapMode.WordSmart};
        _progress=new ProgressBar {MinValue=0,MaxValue=100,CustomMinimumSize=new Vector2(0,20)};
        _elapsed=new Label {HorizontalAlignment=HorizontalAlignment.Center};
        _cancel=new Button {Text="Cancel",TooltipText="Cancel after the current safe sampling step."};
        _cancel.Pressed+=()=>_cancelAction?.Invoke();
        box.AddChild(_stage);box.AddChild(_progress);box.AddChild(_elapsed);box.AddChild(_cancel);
        _loading.Hide();
    }

    public VBoxContainer Section(string title,string help,string category="World")
    {
        var panel=new VBoxContainer();_controlPages[category].AddChild(panel);
        panel.AddChild(new HSeparator());var row=ButtonRow(panel);
        row.AddChild(new Label {Text=title,SizeFlagsHorizontal=SizeFlags.ExpandFill});
        var question=new Button {Text="?",TooltipText=help};row.AddChild(question);
        question.Pressed+=()=>ShowHelp(title,help);
        return panel;
    }

    private void ShowHelp(string title,string help)
    {
        var dialog=new AcceptDialog {Title=title,DialogText=help};AddChild(dialog);
        dialog.Confirmed+=dialog.QueueFree;dialog.Canceled+=dialog.QueueFree;dialog.PopupCentered();
    }
    private static string DiagnosticHelp(string name)=>name switch
    {
        "Performance"=>"Frame rate and actual frame intervals. GPU-only latency is not measured.",
        "Memory"=>"Managed heap, process working set, Godot static memory and missing texture count are distinct measurements.",
        "World"=>"Generated universe, galaxy, star system, planet and content versions.",
        "Coordinates"=>"Canonical planet frame and the current local surface anchor; the render origin may move.",
        "Surface / streaming"=>"Resident 1 km chunks, geometry, elevation, water and generated decoration counts.",
        "Volume"=>"Edit revision, density spacing, chunk meshes, cache reuse and native seam state.",
        "Physics"=>"Gravity, character state, flight phase, reference frame and retained edits.",
        _=>"Current operation and recent status. Hover on the status value for the complete text."
    };

    public HBoxContainer ButtonRow(Container parent)
    {
        var row=new HBoxContainer();parent.AddChild(row);return row;
    }

    public void Action(Container parent,string text,Action command,Func<bool> enabled,string help)
    {
        var button=new Button {Text=text,TooltipText=help,SizeFlagsHorizontal=SizeFlags.ExpandFill};
        button.Pressed+=command;parent.AddChild(button);_actions.Add((button,enabled));button.Disabled=!enabled();
    }

    public CheckBox Toggle(Container parent,string text,bool value,string help,Action<bool>? changed=null)
    {
        var toggle=new CheckBox {Text=text,ButtonPressed=value,TooltipText=help};
        if(changed is not null)toggle.Toggled+=valueChanged=>changed(valueChanged);parent.AddChild(toggle);return toggle;
    }

    public SpinBox Number(Container parent,string name,double value,double min,double max,double step,string help,bool slider=true)
    {
        var row=ButtonRow(parent);row.AddChild(new Label {Text=name,TooltipText=help});
        var input=new SpinBox {MinValue=min,MaxValue=max,Step=step,Value=value,TooltipText=help,
            CustomMinimumSize=new Vector2(slider?72:65,0),SizeFlagsHorizontal=slider?SizeFlags.ShrinkEnd:SizeFlags.ExpandFill};
        input.GetLineEdit().TooltipText=help;
        if(slider)
        {
            var range=new HSlider {MinValue=min,MaxValue=max,Step=step,Value=value,TooltipText=help,SizeFlagsHorizontal=SizeFlags.ExpandFill};
            range.ValueChanged+=v=>input.SetValueNoSignal(v);input.ValueChanged+=v=>range.SetValueNoSignal(v);row.AddChild(range);
        }
        row.AddChild(input);return input;
    }

    public void SetDiagnostic(string name,string value)
    {
        if(!_values.TryGetValue(name,out var label))
        {
            var box=new VBoxContainer();_diagnostics.AddChild(box);_diagnostics.MoveChild(box,_diagnostics.GetChildCount()-2);
            box.AddChild(new HSeparator());var header=ButtonRow(box);
            header.AddChild(new Label {Text=name.ToUpperInvariant(),SizeFlagsHorizontal=SizeFlags.ExpandFill});
            var help=new Button {Text="?",TooltipText=DiagnosticHelp(name)};help.Pressed+=()=>ShowHelp(name,DiagnosticHelp(name));header.AddChild(help);
            label=new Label {AutowrapMode=TextServer.AutowrapMode.WordSmart,MaxLinesVisible=name=="Status"?3:7};box.AddChild(label);_values.Add(name,label);
        }
        if(label.Text!=value){label.Text=value;label.TooltipText=value;}
    }

    public void NoteStatus(string text)
    {
        if(text.StartsWith("Lab error:")||text.Contains("failed:",StringComparison.OrdinalIgnoreCase))
            _error.Text=text.Split('\n')[0];
    }

    public void UpdateLoading(bool busy,string stage,int done,int total,Action cancel)
    {
        _cancelAction=cancel;
        if(busy&&!_wasBusy)_busySeconds=0;
        _wasBusy=busy;_loading.Visible=busy;
        if(!busy)return;
        _stage.Text=total==0?stage:$"{stage} ({done}/{total})";
        _progress.Indeterminate=total==0;
        _progress.Value=total==0?0:100d*done/total;
        _elapsed.Text=$"Elapsed {_busySeconds:F1} s";
    }

    public override void _Process(double delta)
    {
        FrameMilliseconds=delta*1000;
        if(_wasBusy)_busySeconds+=delta;
        Poll?.Invoke();
        _refreshSeconds+=delta;
        if(_refreshSeconds<.1)return;
        _refreshSeconds=0;
        foreach(var (button,enabled) in _actions)button.Disabled=!enabled();
    }
}
