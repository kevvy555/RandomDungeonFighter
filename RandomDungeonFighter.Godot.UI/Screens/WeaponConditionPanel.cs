using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Updates status controls by actual part ID; no gameplay rule lives here.</summary>
public sealed class WeaponConditionPanel
{
    public VBoxContainer Root { get; } = GameControls.Stack(4);
    private readonly Label _title = GameControls.Text("", 14);
    private readonly ConditionRow _overall = new();
    private readonly VBoxContainer _parts = GameControls.Stack(3);
    private readonly Dictionary<EntityId, ConditionRow> _rows = new();

    public WeaponConditionPanel()
    {
        Root.MouseFilter = Control.MouseFilterEnum.Ignore;
        _parts.MouseFilter = Control.MouseFilterEnum.Ignore;
        _title.MouseFilter = Control.MouseFilterEnum.Ignore;
        Root.AddChild(_title);
        Root.AddChild(_overall.Root);
        Root.AddChild(_parts);
    }

    public void Refresh(WeaponConditionSnapshot snapshot)
    {
        _title.Text = snapshot.Heading;
        _title.AddThemeColorOverride("font_color", snapshot.Broken ? GameTheme.Red : GameTheme.Ink);
        _overall.Set("Overall", snapshot.Overall, snapshot.Broken);
        var ids = snapshot.Parts.Select(p => p.Id).ToHashSet();
        foreach (var id in _rows.Keys.Where(id => !ids.Contains(id)).ToArray())
        {
            var row = _rows[id];
            _parts.RemoveChild(row.Root);
            row.Root.QueueFree();
            _rows.Remove(id);
        }
        for (var i = 0; i < snapshot.Parts.Count; i++)
        {
            var part = snapshot.Parts[i];
            if (!_rows.TryGetValue(part.Id, out var row))
            {
                row = new ConditionRow();
                _parts.AddChild(row.Root);
                _rows.Add(part.Id, row);
            }
            if (row.Root.GetIndex() != i) _parts.MoveChild(row.Root, i);
            row.Set(part.Name, part.Condition, part.Condition is <= 0);
        }
    }

    private sealed class ConditionRow
    {
        public VBoxContainer Root { get; } = GameControls.Stack(2);
        private readonly Label _label = GameControls.Text("", 13);
        private readonly ProgressBar _bar = GameControls.StatusBar(GameTheme.Green);
        private Color? _lastTone;

        public ConditionRow()
        {
            Root.MouseFilter = Control.MouseFilterEnum.Ignore;
            _label.MouseFilter = Control.MouseFilterEnum.Ignore;
            _label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            Root.AddChild(_label);
            Root.AddChild(_bar);
        }

        public void Set(string name, double? value, bool broken)
        {
            var condition = value.HasValue ? Math.Clamp(value.Value, 0, 1) : 0;
            _label.Text = value.HasValue ? $"{name}: {condition:P0}" + (broken ? " - Broken" : "") : $"{name}: unavailable";
            _bar.Value = condition * 100;
            var tone = !value.HasValue ? GameTheme.Muted :
                broken || condition <= .25 ? GameTheme.Red :
                condition <= .5 ? GameTheme.Amber :
                condition <= .75 ? GameTheme.Gold : GameTheme.Green;
            if (_lastTone != tone)
            {
                _bar.AddThemeStyleboxOverride("fill", GameTheme.Surface(tone, tone, 0));
                _lastTone = tone;
            }
        }
    }
}
