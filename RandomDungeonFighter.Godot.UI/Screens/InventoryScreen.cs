using Godot;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Paused inventory inspection and canonical hand equipment commands. No copied inventory.</summary>
public sealed class InventoryScreen
{
    private readonly CharacterService _characters;
    private readonly IDefinitionStore? _definitions;
    private readonly Character _character;
    private readonly ItemList _items = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly ItemList _materials = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly VBoxContainer _details = GameControls.Stack(8);
    private readonly Label _status = GameControls.Text("", 15, GameTheme.Muted);
    private readonly Button _equip, _release, _drop, _back;
    private readonly Func<EntityId,(bool Success,string Message)>? _dropObject;
    private readonly Func<Task>? _saveWorld;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly List<EntityId> _itemIds = new(), _chunkIds = new();
    private EntityId? _selectedItem, _selectedChunk;
    private Task? _saving;
    public Control Root { get; }

    public InventoryScreen(CharacterService characters, IDefinitionStore? definitions, Action back,
        Func<EntityId,(bool Success,string Message)>? dropObject=null, Func<Task>? saveWorld=null)
    {
        _characters = characters;
        _dropObject = dropObject;
        _saveWorld = saveWorld;
        _definitions = definitions;
        _character = characters.CurrentCharacter ?? throw new InvalidOperationException("No current character.");
        var margin = new MarginContainer();
        Root = margin;
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        var stack = GameControls.Stack();
        margin.AddChild(stack);
        stack.AddChild(GameControls.Text($"{_character.Name} / Inventory", 32));
        var columns = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        stack.AddChild(columns);
        var left = GameControls.Card(columns);
        left.CustomMinimumSize = new Vector2(420, 0);
        left.AddChild(_tabs);
        _items.Name = "Items";
        _materials.Name = "Materials";
        _tabs.AddChild(_items);
        _tabs.AddChild(_materials);
        var right = GameControls.Card(columns);
        right.AddChild(GameControls.Text("Inspection", 22));
        right.AddChild(GameControls.Scroll(_details));
        _equip = GameControls.ActionButton("Equip in main hand", Equip);
        _release = GameControls.ActionButton("Unequip main hand", Release);
        right.AddChild(_equip);
        right.AddChild(_release);
        _drop = GameControls.ActionButton("Drop selected object", Drop);
        right.AddChild(_drop);
        stack.AddChild(_status);
        _back = GameControls.ActionButton("Back to game", back);
        stack.AddChild(_back);
        _items.ItemSelected += index =>
        {
            if (_saving is not null || index < 0 || index >= _itemIds.Count) return;
            _selectedItem = _itemIds[(int)index];
            ShowSelection();
        };
        _materials.ItemSelected += index =>
        {
            if (_saving is not null || index < 0 || index >= _chunkIds.Count) return;
            _selectedChunk = _chunkIds[(int)index];
            ShowSelection();
        };
        _tabs.TabChanged += _ => ShowSelection();
        var timer = new Godot.Timer { Autostart = true, WaitTime = .05 };
        Root.AddChild(timer);
        timer.Timeout += Poll;
        Refresh();
    }

    private void Refresh()
    {
        _items.Clear();
        _itemIds.Clear();
        foreach (var item in _characters.GetInventoryItems(_character))
        {
            _itemIds.Add(item.ItemId);
            _items.AddItem(ItemName(item) + (_character.MainHandItemId == item.ItemId ? " (equipped)" : ""));
        }
        foreach (var limb in _character.HeldBodyParts.Values)
        {
            _itemIds.Add(limb.ObjectId);
            _items.AddItem(limb.DisplayName + " (held)");
        }
        _materials.Clear();
        _chunkIds.Clear();
        foreach (var chunk in _character.ResourceChunks.Values)
        {
            _chunkIds.Add(chunk.Id);
            _materials.AddItem($"{MaterialName(chunk.MaterialId)} - {chunk.Mass:F2} kg");
        }
        var itemIndex = _selectedItem.HasValue ? _itemIds.IndexOf(_selectedItem.Value) : -1;
        var chunkIndex = _selectedChunk.HasValue ? _chunkIds.IndexOf(_selectedChunk.Value) : -1;
        if (itemIndex >= 0) _items.Select(itemIndex);
        else _selectedItem = null;
        if (chunkIndex >= 0) _materials.Select(chunkIndex);
        else _selectedChunk = null;
        ShowSelection();
    }

    private string ItemName(ItemInstance item) => string.IsNullOrWhiteSpace(item.Name)
        ? $"Item {item.ItemId.Value.ToString()[..8]}" : item.Name;
    private string MaterialName(DefinitionId id) =>
        _definitions is not null && _definitions.TryGetMaterial(id, out var definition) ? definition.DisplayName : id.Value;

    private void ShowSelection()
    {
        foreach (var child in _details.GetChildren())
        {
            _details.RemoveChild(child);
            child.QueueFree();
        }
        _details.AddChild(GameControls.Text($"Carry mass: {_character.CurrentCarryMass:F1} / {_character.MaxCarryMass:F1} kg"));
        var item = _tabs.CurrentTab == 0 && _selectedItem is { } id && _character.OwnsItem(id) ? _characters.GetItem(id) : null;
        var chunk = _tabs.CurrentTab == 1 && _selectedChunk is { } chunkId ? _character.GetResourceChunk(chunkId) : null;
        var limb = _tabs.CurrentTab == 0 && _selectedItem is { } limbId &&
            _character.HeldBodyParts.TryGetValue(limbId,out var held) ? held : null;
        if (limb is not null)
            ShowLimb(limb);
        else if (item is not null)
            ShowItem(item);
        else if (chunk is not null)
            ShowChunk(chunk);
        else
            _details.AddChild(GameControls.Text("Select a recorded inventory item or resource chunk.", 16, GameTheme.Muted));
        _equip.Disabled = _saving is not null || item is null || _character.MainHandItemId == item.ItemId;
        _release.Disabled = _saving is not null || !_character.MainHandItemId.HasValue;
        _drop.Disabled = _saving is not null || (limb is null && item is null && chunk is null) || _dropObject is null || _saveWorld is null;
        _back.Disabled = _saving is not null;
    }

    private void ShowItem(ItemInstance item)
    {
        _details.AddChild(GameControls.Text(ItemName(item), 24, GameTheme.Gold));
        _details.AddChild(GameControls.Text($"Condition: {item.PhysicalLifecycleState}"));
        _details.AddChild(GameControls.Text($"Parts: {item.Parts.Count} | Mass: {item.Parts.Values.Sum(p => p.Mass):F2} kg"));
        foreach (var part in item.Parts.Values)
        {
            _details.AddChild(new HSeparator());
            var name = _definitions is not null && _definitions.TryGetPart(part.DefinitionId, out var definition)
                ? definition.DisplayName : part.DefinitionId.Value;
            _details.AddChild(GameControls.Text(name, 18, GameTheme.Gold));
            _details.AddChild(GameControls.Text($"{MaterialName(part.MaterialId)} | MQ {part.MQ} | AQ {part.AQ}"));
            _details.AddChild(GameControls.Text($"Condition: {part.Durability.Current01:P0}"));
        }
    }

    private void ShowLimb(HeldBodyPart limb)
    {
        _details.AddChild(GameControls.Text(limb.DisplayName,24,GameTheme.Gold));
        _details.AddChild(GameControls.Text($"Species: {limb.SpeciesId} | Part: {limb.PartType}"));
        _details.AddChild(GameControls.Text($"{MaterialName(limb.PrimaryMaterialId)} | Mass: {limb.Mass:F3} kg"));
        _details.AddChild(GameControls.Text($"Dimensions: {limb.Width:F3} x {limb.Height:F3} x {limb.Depth:F3} m"));
    }

    private void Drop()
    {
        var selected = _tabs.CurrentTab == 0 ? _selectedItem : _selectedChunk;
        if (_saving is not null || selected is not { } id ||
            !_character.OwnsItem(id) || _dropObject is null || _saveWorld is null) return;
        try
        {
            if (!ReferenceEquals(_characters.CurrentCharacter,_character))
                throw new InvalidOperationException("Current character changed.");
            var result=_dropObject(id);
            _status.Text=result.Message;
            if (!result.Success) return;
            _saving=_saveWorld();
            Refresh();
        }
        catch (Exception error) { GD.PushError(error.ToString()); _status.Text=error.Message; }
    }

    private void ShowChunk(ResourceChunkEntity chunk)
    {
        _details.AddChild(GameControls.Text(MaterialName(chunk.MaterialId), 24, GameTheme.Gold));
        _details.AddChild(GameControls.Text($"Mass: {chunk.Mass:F3} kg\nVolume: {chunk.Volume:F5} m3\nPurity: {chunk.Purity:P1}\nYield: {chunk.Yield:P1}"));
    }

    private void Equip()
    {
        if (_saving is not null || _selectedItem is not { } id || !_character.OwnsItem(id) || _characters.GetItem(id) is null)
            return;
        Execute(new EquipItemCommand(_character.Id, id));
    }

    private void Release()
    {
        if (_saving is null)
            Execute(new UnequipItemCommand(_character.Id));
    }

    private void Execute(ICommand command)
    {
        try
        {
            if (!ReferenceEquals(_characters.CurrentCharacter, _character))
                throw new InvalidOperationException("Current character changed.");
            var result = _characters.Dispatcher.Dispatch<EquipmentCommandResult>(command);
            if (!result.Success)
            {
                _status.Text = result.Error ?? "Equipment action failed.";
                return;
            }
            _saving = _characters.SaveCurrentCharacterAsync();
            _status.Text = "Saving equipment...";
            Refresh();
        }
        catch (Exception error) { GD.PushError(error.ToString()); _status.Text = error.Message; }
    }

    private void Poll()
    {
        if (_saving is not { IsCompleted: true } task) return;
        _saving = null;
        _status.Text = task.IsCompletedSuccessfully ? "Inventory saved." : "Inventory changed in memory; save failed. Use Save Game to retry.";
        if (task.Exception is { } error) GD.PushError(error.GetBaseException().ToString());
        Refresh();
    }
}
