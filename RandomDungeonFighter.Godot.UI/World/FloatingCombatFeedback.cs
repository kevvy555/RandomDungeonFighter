using Godot;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.World;

/// <summary>Short-lived native labels projected from committed world events.
/// Visual elapsed time never drives a gameplay action.</summary>
public sealed class FloatingCombatFeedback
{
    private sealed class Entry(Label label,PhysicalCombatFeedback feedback,float lifetime,int lane)
    {
        public Label Label=label;
        public PhysicalCombatFeedback Feedback=feedback;
        public float Lifetime=lifetime;
        public float Age;
        public int Lane=lane;
    }
    private readonly List<Entry> _entries=new();
    public Control Root {get;}=new(){MouseFilter=Control.MouseFilterEnum.Ignore};
    public FloatingCombatFeedback()
    {
        Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }
    public void Show(IEnumerable<PhysicalCombatFeedback> feedback)
    {
        foreach(var cue in feedback)
        {
            if(string.IsNullOrWhiteSpace(cue.Text))continue;
            if(_entries.Count>=24)Remove(_entries[0]);
            var color=cue.Kind switch
            {
                PhysicalFeedbackKind.Damage=>GameTheme.Red,
                PhysicalFeedbackKind.Hit=>GameTheme.Green,
                PhysicalFeedbackKind.Severance=>GameTheme.Amber,
                _=>GameTheme.Ink
            };
            var label=GameControls.Text(cue.Text,20,color);
            label.MouseFilter=Control.MouseFilterEnum.Ignore;
            label.AddThemeColorOverride("font_outline_color",Colors.Black);
            label.AddThemeConstantOverride("outline_size",5);
            Root.AddChild(label);
            _entries.Add(new(label,cue,cue.Kind==PhysicalFeedbackKind.Severance?1.5f:
                cue.Kind==PhysicalFeedbackKind.Miss?1f:1.2f,_entries.Count%4));
        }
    }
    public void Advance(float seconds,Func<SpatialCoordinate,Vector2?> project)
    {
        foreach(var entry in _entries.ToArray())
        {
            entry.Age+=Math.Max(0,seconds);
            if(entry.Age>=entry.Lifetime){Remove(entry);continue;}
            Vector2? point=entry.Feedback.Position is { } position?project(position):Root.Size*new Vector2(.5f,.35f);
            entry.Label.Visible=point.HasValue;
            if(point is not { } anchor)continue;
            entry.Label.Position=anchor-new Vector2(entry.Label.Size.X/2,entry.Lane*22+entry.Age*38);
            entry.Label.Modulate=new Color(1,1,1,Math.Clamp((entry.Lifetime-entry.Age)/.35f,0,1));
        }
    }
    private void Remove(Entry entry)
    {
        _entries.Remove(entry);entry.Label.QueueFree();
    }
}
