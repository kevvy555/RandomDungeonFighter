using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.World;

public enum LimbInspectionCommand
{
    RotateLeft,RotateRight,PitchUp,PitchDown,RollLeft,RollRight,
    ResetSelected,ResetAll,ToggleSelected,ToggleHeadTorso
}

/// <summary>Native transient inspector controls. Delegates drive the isolated
/// graphics preview; no player/anatomy mutations are performed here.</summary>
public static class LimbInspectorPanel
{
    public static Control Create(Control preview,IReadOnlyList<RigPart> parts,
        Action<EntityId?> select,Action<LimbInspectionCommand> command,
        Action<string> playback,Action<float> speed)
    {
        var layout=GameControls.Stack(5);
        var list=new OptionButton();layout.AddChild(list);
        foreach(var part in parts)list.AddItem($"{part.Part.PartType} [{part.PoseIndex}]");
        list.ItemSelected+=i=>{if(i>=0&&i<parts.Count)select(parts[(int)i].Part.ComponentId);};
        if(parts.Count>0){list.Select(0);select(parts[0].Part.ComponentId);}
        else{list.Disabled=true;select(null);}
        layout.AddChild(preview);
        var grid=new GridContainer{Columns=2};layout.AddChild(grid);
        foreach(var (label,intent) in new[]
        {
            ("Rotation -5",LimbInspectionCommand.RotateLeft),("Rotation +5",LimbInspectionCommand.RotateRight),
            ("Pitch +5",LimbInspectionCommand.PitchUp),("Pitch -5",LimbInspectionCommand.PitchDown),
            ("Roll -5",LimbInspectionCommand.RollLeft),("Roll +5",LimbInspectionCommand.RollRight),
            ("Toggle selected",LimbInspectionCommand.ToggleSelected),("Toggle head/torso",LimbInspectionCommand.ToggleHeadTorso),
            ("Reset selected",LimbInspectionCommand.ResetSelected),("Reset all",LimbInspectionCommand.ResetAll)
        })grid.AddChild(GameControls.ActionButton(label,()=>command(intent)));
        var animations=new OptionButton();
        foreach(var name in new[]{"Rest","Idle","Walk","Jump","Swing","Nod","Kick left","Kick right"})animations.AddItem(name);
        animations.Select(0);animations.ItemSelected+=i=>playback(animations.GetItemText((int)i));
        layout.AddChild(animations);
        var speedLabel=GameControls.Text("Preview walk speed: 9.0 tiles/s",14);
        layout.AddChild(speedLabel);
        var slider=new HSlider{MinValue=1,MaxValue=20,Step=.1,Value=9,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        slider.ValueChanged+=v=>{speed((float)v);speedLabel.Text=$"Preview walk speed: {v:F1} tiles/s";};
        layout.AddChild(slider);
        layout.AddChild(GameControls.Text("Drag to orbit. Preview only; actual combat pose and collision are unchanged.",13,GameTheme.Muted));
        return GameControls.Scroll(layout);
    }
}
