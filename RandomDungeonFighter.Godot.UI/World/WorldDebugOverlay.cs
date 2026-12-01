using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.World;

/// <summary>Read-only native inspection of the actual physical session.
/// Slice and pose inspection do not mutate collision or animation authority.</summary>
public sealed class WorldDebugOverlay
{
    public PanelContainer Root {get;}=new()
    {
        Name="WorldDiagnostics",MouseFilter=Control.MouseFilterEnum.Stop,
        Visible=false,CustomMinimumSize=new Vector2(420,0),GrowHorizontal=Control.GrowDirection.Begin
    };
    private readonly Label _status=GameControls.Text("",14),_slice=GameControls.Text("",14),_joint=GameControls.Text("",14);
    private readonly TextEdit _log=new(){Editable=false,CustomMinimumSize=new Vector2(400,170),WrapMode=TextEdit.LineWrappingMode.Boundary};
    private readonly OptionButton _limbs=new();
    private readonly CheckButton _info=new(){Text="Info",ButtonPressed=true},_warnings=new(){Text="Warn",ButtonPressed=true},
        _errors=new(){Text="Error",ButtonPressed=true},_showSlice=new(){Text="Voxel slice",ButtonPressed=false};
    private readonly TabContainer _tabs=new();
    public bool LimbPreviewActive=>Root.Visible&&_tabs.CurrentTab==1;
    private readonly List<EntityId> _ids=new();
    private readonly Label _layer=GameControls.Text("Z +0",14);
    private int _offset;
    private bool _showClearance;
    private readonly Label _clearance=GameControls.Text("",14),_cell=GameControls.Text("",14);
    private double _elapsed;
    private EntityId? _selected;

    public WorldDebugOverlay(Action close,Control? inspector=null,WalkTuning? tuning=null)
    {
        Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        Root.OffsetLeft=-436;Root.OffsetRight=-16;Root.OffsetTop=16;Root.OffsetBottom=16;
        var outer=GameControls.Stack(4);Root.AddChild(outer);outer.AddChild(GameControls.ActionButton("Close diagnostics",close));
        outer.AddChild(_tabs);_tabs.CustomMinimumSize=new Vector2(420,540);
        var layout=GameControls.Stack(4);var scroll=GameControls.Scroll(layout);scroll.Name="Live world";_tabs.AddChild(scroll);
        if(inspector is not null){inspector.Name="Limb preview";_tabs.AddChild(inspector);}
        var title=new HBoxContainer();layout.AddChild(title);
        title.AddChild(GameControls.Text("Physical diagnostics",20,GameTheme.Gold));

        layout.AddChild(_status);
        if(tuning is not null)AddWalkTuning(layout,tuning);
        var sliceButtons=new HBoxContainer();layout.AddChild(sliceButtons);sliceButtons.AddChild(_showSlice);
        sliceButtons.AddChild(GameControls.ActionButton("Z -",()=>Adjust(-1)));sliceButtons.AddChild(_layer);
        sliceButtons.AddChild(GameControls.ActionButton("Z +",()=>Adjust(1)));
        sliceButtons.AddChild(GameControls.ActionButton("Reset",()=>{_offset=0;Adjust(0);}));
        layout.AddChild(_slice);_slice.Visible=false;
        layout.AddChild(_cell);_cell.Visible=false;
        layout.AddChild(_clearance);_clearance.Visible=false;
        _slice.AddThemeFontOverride("font",new SystemFont{FontNames=new[]{"Consolas","Courier New","monospace"}});
        _showSlice.Toggled+=v=>{_slice.Visible=v;_cell.Visible=v;_elapsed=1;};
        layout.AddChild(GameControls.Text("Live anatomical pose",16,GameTheme.Gold));layout.AddChild(_limbs);layout.AddChild(_joint);
        _limbs.ItemSelected+=i=>{if(i>=0&&i<_ids.Count)_selected=_ids[(int)i];_elapsed=1;};
        var filters=new HBoxContainer();layout.AddChild(filters);
        filters.AddChild(_info);filters.AddChild(_warnings);filters.AddChild(_errors);
        filters.AddChild(GameControls.ActionButton("Copy log",()=>DisplayServer.ClipboardSet(DebugLog.GetAllText())));
        layout.AddChild(_log);
        foreach(var filter in new[]{_info,_warnings,_errors})filter.Toggled+=_=>_elapsed=1;
    }

    private static void AddWalkTuning(VBoxContainer layout,WalkTuning tuning)
    {
        layout.AddChild(GameControls.Text("Live walk tuning",16,GameTheme.Gold));
        var sliders=new List<(HSlider Slider,Label Value,Func<float> Read)>();
        void Add(string label,float min,float max,float step,Func<float> read,Action<float> write)
        {
            var row=new HBoxContainer();layout.AddChild(row);
            var title=GameControls.Text(label,14);title.CustomMinimumSize=new Vector2(120,0);row.AddChild(title);
            var slider=new HSlider{MinValue=min,MaxValue=max,Step=step,Value=read(),
                SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            row.AddChild(slider);
            var value=GameControls.Text(read().ToString("0.000"),14);row.AddChild(value);
            slider.ValueChanged+=v=>{write((float)v);value.Text=read().ToString("0.000");};
            sliders.Add((slider,value,read));
        }
        Add("Reference speed",1,20,.1f,()=>tuning.ReferenceSpeed,v=>tuning.ReferenceSpeed=v);
        Add("Stride amplitude",0,1,.01f,()=>tuning.StrideAmplitude,v=>tuning.StrideAmplitude=v);
        Add("Bob amplitude",0,1,.01f,()=>tuning.BobAmplitude,v=>tuning.BobAmplitude=v);
        layout.AddChild(GameControls.ActionButton("Reset walk tuning",()=>
        {
            tuning.Reset();
            foreach(var (slider,value,read) in sliders)
            {
                slider.SetValueNoSignal(read());
                value.Text=read().ToString("0.000");
            }
        }));
    }

    public void SetCoordinateInspection(bool visible)
    {
        // Native read-only slice includes the canonical XYZ status. Unlike the
        // old projected map, this never changes the player's physical level.
        _showSlice.ButtonPressed=visible;
        if(visible){Root.Visible=true;_tabs.CurrentTab=0;}
        _elapsed=1;
    }

    public void SetClearanceInspection(bool visible)
    {
        _showClearance=visible;_clearance.Visible=visible;
        if(visible){Root.Visible=true;_tabs.CurrentTab=0;}
        _elapsed=1;
    }

    private void Adjust(int step)
    {
        _offset=Math.Clamp(_offset+step,-32,32);_layer.Text=$"Z {_offset:+0;-0;0}";_elapsed=1;
    }

    public void Update(PhysicalPlayerView view,SpatialVolumeStream stream,float fov,PhysicalRigSnapshot? rig,
        bool grounded,double speed,double seconds,CelestialBodyState? body=null)
    {
        if(!Root.Visible)return;
        var p=view.Position;var v=view.SpaceVelocityTilesPerSecond;
        _status.Text=(
            $"{view.Context} | Body {view.BodyId?.ToString()??"None"}\nSegment {p.Segment}\nLocal ({p.Local.X:F2}, {p.Local.Y:F2}, {p.Local.Z:F2})\n"+
            $"Heading {view.FacingAngle:F2} | FOV {fov:F0} | Grounded {grounded}\nSpeed {speed:F2} | Velocity ({v.X:F2}, {v.Y:F2}, {v.Z:F2})\nResident volumes {stream.ResidentCount}\nF12 diagnostics; U/J/N/K look; Y/G zoom; R reset");
        _elapsed+=seconds;
        if(_elapsed<.25)return;
        _elapsed=0;
        if(_showSlice.ButtonPressed)
        {
            var addresses=stream.ResidentAddresses.ToHashSet();
            var volumes=new Dictionary<SegmentAddress,ISegmentVolume>();
            ISegmentVolume? Resident(SegmentAddress address)
            {
                if(!addresses.Contains(address))return null;
                if(!volumes.TryGetValue(address,out var volume))volumes[address]=volume=stream.GetVolume(address);
                return volume;
            }
            var size=stream.Queries.SegmentSize;
            _slice.Text=PhysicalVoxelInspection.Read(p,size,_offset,5,Resident)+"# rock | . open | space | ? nonresident";
            var cell=VoxelAddress.FromPosition(p,size).Offset(0,0,_offset,size);
            var info=PhysicalVoxelInspection.ReadCell(cell,size,Resident,body);
            _cell.Text=info is null?"Center cell: nonresident":
                $"Center cell {info.Cell.ToAbsolute(size)} | {info.Type}\nMaterial {info.Material?.Value??"None"} | Structure {info.StructureId?.ToString()??"None"}\n"+
                $"Direction {info.Direction?.ToString()??"None"} | Marker {info.Marker?.ToString()??"None"}\n"+
                (info.PartialDamage is { } damage?$"Partial durability {damage.Remaining:F1}/{damage.Maximum:F1}":"No recorded partial damage");
        }
        if(_showClearance)
            _clearance.Text=$"Terrain clearance radius: {PhysicalVoxelInspection.ClearanceRadius(stream.Queries,p):F2} tiles (cap 3)";
        UpdateRig(rig);
        var entries=DebugLog.GetSnapshot().Where(e=>e.Severity switch
        {
            DebugLogSeverity.Information=>_info.ButtonPressed,DebugLogSeverity.Warning=>_warnings.ButtonPressed,
            DebugLogSeverity.Error=>_errors.ButtonPressed,_=>false
        }).TakeLast(100);
        var text=string.Join("\n",entries.Select(e=>e.ToSingleLineString()));
        if(_log.Text!=text)_log.Text=text;
    }

    private void UpdateRig(PhysicalRigSnapshot? rig)
    {
        var joints=rig?.Joints??Array.Empty<PhysicalRigJoint>();
        var ids=joints.Select(j=>j.Layout.Part.ComponentId).ToArray();
        if(!ids.SequenceEqual(_ids))
        {
            _ids.Clear();_ids.AddRange(ids);_limbs.Clear();
            foreach(var j in joints)_limbs.AddItem($"{j.Layout.Part.PartType} [{j.Layout.PoseIndex}]");
            var i=_selected.HasValue?_ids.IndexOf(_selected.Value):-1;
            if(i<0&&_ids.Count>0)i=0;
            if(i>=0){_limbs.Select(i);_selected=_ids[i];}else _selected=null;
        }
        var sample=joints.FirstOrDefault(j=>j.Layout.Part.ComponentId==_selected);
        if(sample is null){_joint.Text="No sampled anatomy.";return;}
        var r=sample.Local.Rotation;var t=sample.Local.Translation;
        _joint.Text=$"ID {sample.Layout.Part.ComponentId.Value}\nParent {sample.Layout.ParentId?.Value.ToString()??"None"}\n"+
            $"Visible {sample.Visible} | Severed {sample.Layout.Part.IsSevered}\nRotation XYZ ({r.X:F3}, {r.Y:F3}, {r.Z:F3}) rad\n"+
            $"Translation XYZ ({t.X:F3}, {t.Y:F3}, {t.Z:F3})";
    }
}
