using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Native character editor using the existing Core character selection workflow.
/// All completed operations are observed on the Godot main thread.</summary>
public sealed class CharacterSelectionScreen
{
    public Control Root { get; }
    private readonly CharacterSelectionController _controller;
    private readonly ItemList _list = new();
    private readonly LineEdit _name = new() { PlaceholderText = "Character name" };
    private readonly OptionButton _race = new();
    private readonly OptionButton _class = new();
    private readonly CheckBox _materials = new() { Text = "Start with materials" };
    private readonly Label _status = GameControls.Text("", 15, GameTheme.Muted);
    private readonly Label _details = GameControls.Text("", 16);
    private readonly Label _previewStatus = GameControls.Text("", 14, GameTheme.Muted);
    private readonly VBoxContainer _previewHost = new();
    private readonly Func<Character, Control> _previewFactory;
    private Control? _preview;
    private bool _applyingDraft;
    private readonly Button _create, _save, _current, _delete, _back;
    private readonly global::Godot.Timer _poll = new() { WaitTime = .05, Autostart = true };
    private bool _loaded;
    private Task<bool>? _operation;
    private Action<bool>? _onComplete;

    public CharacterSelectionScreen(CharacterSelectionController controller, Action back, Func<Character, Control> previewFactory)
    {
        _controller = controller;
        _previewFactory = previewFactory;
        var margin = new MarginContainer();
        Root = margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        var stack = GameControls.Stack();
        margin.AddChild(stack);
        stack.AddChild(GameControls.Text("Characters", 32));
        var columns = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        stack.AddChild(columns);
        var left = GameControls.Card(columns);
        left.CustomMinimumSize = new Vector2(280, 0);
        left.AddChild(GameControls.Text("Existing characters", 22));
        _list.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        left.AddChild(_list);
        _list.ItemSelected += index => Select((int)index);
        _create = GameControls.ActionButton("Create new", CreateDraft);
        left.AddChild(_create);
        var rightCard = GameControls.Card(columns);
        var right = GameControls.Stack();
        rightCard.AddChild(GameControls.Scroll(right));
        right.AddChild(GameControls.Text("Character details", 22));
        right.AddChild(GameControls.Text("Name"));
        right.AddChild(_name);
        right.AddChild(GameControls.Text("Race"));
        foreach (var value in Enum.GetValues<CharacterRace>())
            _race.AddItem(value.ToString(), (int)value);
        right.AddChild(_race);
        right.AddChild(GameControls.Text("Class"));
        foreach (var value in Enum.GetValues<CharacterClass>())
            _class.AddItem(value.ToString(), (int)value);
        right.AddChild(_class);
        right.AddChild(_materials);
        right.AddChild(_details);
        _race.ItemSelected += _ => { if (!_applyingDraft) RefreshPreview(); };
        _save = GameControls.ActionButton("Save", Save);
        right.AddChild(_save);
        _current = GameControls.ActionButton("Set current", SetCurrent);
        right.AddChild(_current);
        _delete = GameControls.ActionButton("Delete", ConfirmDelete);
        right.AddChild(_delete);
        right.AddChild(GameControls.Text("3D anatomy", 22));
        right.AddChild(_previewHost);
        _previewStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        right.AddChild(_previewStatus);
        stack.AddChild(_status);
        _back = GameControls.ActionButton("Back", back);
        stack.AddChild(_back);
        Root.AddChild(_poll);
        _poll.Timeout += Poll;
        Start(Load, loaded =>
        {
            _loaded = loaded;
            if (!loaded)
            {
                _status.Text = "Could not load characters. Return to the menu and retry.";
                return;
            }
            RebuildList();
            if (_controller.Characters.Count == 0) CreateDraft();
            else Select(Math.Max(0, FindCurrentIndex()));
        });
    }

    private async Task<bool> Load()
    {
        await _controller.LoadCharactersAsync();
        return _controller.LoadError is null;
    }

    private int FindCurrentIndex()
    {
        for (var i = 0; i < _controller.Characters.Count; i++)
            if (_controller.Characters[i].Id == _controller.CurrentCharacter?.Id) return i;
        return -1;
    }

    private void RebuildList()
    {
        _list.Clear();
        foreach (var character in _controller.Characters)
        {
            var current = character.Id == _controller.CurrentCharacter?.Id ? " (current)" : "";
            var dead = character.IsDead ? " (dead)" : "";
            _list.AddItem(character.Name + current + dead);
        }
        if (_controller.SelectedCharacterIndex >= 0)
            _list.Select(_controller.SelectedCharacterIndex);
    }

    private void CreateDraft()
    {
        if (!_loaded || _operation is not null) return;
        _list.DeselectAll();
        ApplyDraft(_controller.CreateNewCharacter());
        _name.GrabFocus();
        _status.Text = "";
    }

    private void Select(int index)
    {
        if (!_loaded || _operation is not null || index < 0 || index >= _controller.Characters.Count) return;
        ApplyDraft(_controller.SelectCharacter(index));
        _list.Select(index);
        _status.Text = "";
    }

    private void ApplyDraft(CharacterDraft draft)
    {
        _applyingDraft = true;
        try
        {
            _name.Text = draft.Name;
            _race.Select(_race.GetItemIndex((int)draft.Race));
            _class.Select(_class.GetItemIndex((int)draft.Class));
            _materials.ButtonPressed = false;
        }
        finally { _applyingDraft = false; }
        RefreshControls();
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        if (_preview is not null)
        {
            _previewHost.RemoveChild(_preview);
            _preview.QueueFree();
            _preview = null;
        }
        if (!_loaded || _race.Selected < 0) return;
        try
        {
            var race = (CharacterRace)_race.GetSelectedId();
            var selected = _controller.SelectedCharacter;
            var actual = selected is not null && selected.Race == race;
            var character = actual ? selected! : _controller.CreateAnatomyPreview(race);
            _preview = _previewFactory(character);
            _previewHost.AddChild(_preview);
            _previewStatus.Text = actual ? "Existing anatomy and equipment. Drag to orbit."
                : "Example anatomy for this race. Drag to orbit.";
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            _previewStatus.Text = "Anatomy preview unavailable.";
        }
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_name.Text)) { _status.Text = "Enter a character name."; return; }
        var name = _name.Text;
        var race = (CharacterRace)_race.GetSelectedId();
        var characterClass = (CharacterClass)_class.GetSelectedId();
        var creating = _controller.Mode == CharacterSelectionMode.Create;
        var materials = _materials.ButtonPressed;
        Start(() => creating
            ? _controller.CreateCharacterAsync(name, race, characterClass, materials)
            : _controller.UpdateSelectedCharacterAsync(name, race, characterClass),
            ok =>
            {
                RebuildList();
                if (ok) ApplyDraft(_controller.GetDraftForSelection());
                _status.Text = ok ? "Character saved." : "Character could not be saved.";
            });
    }

    private void SetCurrent()
    {
        if (_controller.SelectedCharacter is not { IsDead: false }) return;
        Start(_controller.SetCurrentCharacterAsync, ok =>
        {
            RebuildList();
            _status.Text = ok ? "Current character selected." : "Selection could not be saved.";
        });
    }

    private void ConfirmDelete()
    {
        if (_controller.SelectedCharacter is not { } selected) return;
        var dialog = new ConfirmationDialog { Title = "Delete character",
            DialogText = $"Delete {selected.Name}?", Exclusive = true };
        Root.AddChild(dialog);
        dialog.Confirmed += () =>
        {
            dialog.QueueFree();
            Start(_controller.DeleteSelectedCharacterAsync, ok =>
            {
                RebuildList();
                if (ok && _controller.Characters.Count > 0)
                    Select(Math.Max(0, FindCurrentIndex()));
                _status.Text = ok ? "Character deleted." : "Character could not be deleted.";
            });
        };
        dialog.Canceled += dialog.QueueFree;
        dialog.PopupCentered();
    }

    private void Start(Func<Task<bool>> operation, Action<bool> onComplete)
    {
        if (_operation is not null) return;
        try { _operation = operation(); _onComplete = onComplete; _status.Text = "Working..."; }
        catch (Exception error) { GD.PushError(error.ToString()); _status.Text = "Operation failed."; }
        RefreshControls();
    }

    private void Poll()
    {
        if (_operation is not { IsCompleted: true } operation) return;
        var onComplete = _onComplete;
        _operation = null;
        _onComplete = null;
        if (operation.IsCompletedSuccessfully)
            onComplete?.Invoke(operation.Result);
        else
        {
            GD.PushError(operation.Exception?.GetBaseException().ToString() ?? "Character operation cancelled.");
            _status.Text = "Character operation failed.";
        }
        RefreshControls();
    }

    private void RefreshControls()
    {
        var busy = _operation is not null;
        var blocked = busy || !_loaded;
        var selected = _controller.SelectedCharacter;
        var creating = _controller.Mode == CharacterSelectionMode.Create;
        _list.MouseFilter = blocked ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
        _list.FocusMode = blocked ? Control.FocusModeEnum.None : Control.FocusModeEnum.All;
        _name.Editable = !blocked;
        _race.Disabled = blocked;
        _class.Disabled = blocked;
        _materials.Visible = creating && _loaded;
        _materials.Disabled = blocked;
        _create.Disabled = blocked;
        _save.Text = creating ? "Create" : "Update";
        _save.Disabled = blocked || (!creating && selected is null);
        _current.Disabled = blocked || selected is null || selected.IsDead || selected.Id == _controller.CurrentCharacter?.Id;
        _delete.Disabled = blocked || selected is null || _controller.Characters.Count <= 1;
        _back.Disabled = busy;
        _details.Text = selected is null ? "" : $"Health: {selected.Health:F0} / {selected.MaxHealth:F0}";
    }
}
