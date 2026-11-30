using Godot;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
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
    private readonly IDerivedStatsService? _derived;
    private readonly Action<ItemInstance?,ResourceChunkEntity?,HeldBodyPart?>? _preview;
    private readonly ItemList _items = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly ItemList _materials = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly ItemList _limbs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly OptionButton _wearBody = new(), _wearPart = new(), _chunkChoice=new();
    private readonly List<DefinitionId> _materialIds=new();
    private DefinitionId? _selectedMaterial;
    private readonly List<EntityId> _limbIds = new(), _wearBodyIds = new(), _wearPartIds = new();
    private EntityId? _selectedLimb;
    private readonly VBoxContainer _details = GameControls.Stack(8);
    private readonly Label _status = GameControls.Text("", 15, GameTheme.Muted);
    private readonly Button _equip, _release, _drop, _back, _wear, _unwear, _delete, _map, _applyMapping, _unwearAll;
    private readonly Label _mappingStatus=GameControls.Text("",14);
    private readonly Dictionary<EntityId,EntityId> _mapping=new();
    private EntityId? _mappingItem;
    private readonly ConfirmationDialog _confirm = new();
    private EntityId? _pendingDelete;
    private DefinitionId? _pendingMaterial;
    private readonly Func<EntityId,(bool Success,string Message)>? _dropObject;
    private readonly Func<Task>? _saveWorld;
    private readonly TabContainer _tabs = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    private readonly List<EntityId> _itemIds = new(), _chunkIds = new();
    private EntityId? _selectedItem, _selectedChunk;
    private Task? _saving;
    public Control Root { get; }

    public InventoryScreen(CharacterService characters, IDefinitionStore? definitions, Action back,
        Func<EntityId,(bool Success,string Message)>? dropObject=null, Func<Task>? saveWorld=null,
        IDerivedStatsService? derived=null,Control? previewControl=null,
        Action<ItemInstance?,ResourceChunkEntity?,HeldBodyPart?>? preview=null)
    {
        _characters = characters;
        _dropObject = dropObject;
        _saveWorld = saveWorld;
        _definitions = definitions;
        _derived=derived;_preview=preview;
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
        var materialsPanel=GameControls.Stack(4);materialsPanel.Name="Materials";
        _materials.Name="Material groups";
        materialsPanel.AddChild(_materials);
        materialsPanel.AddChild(GameControls.Text("Physical chunk for inspection or drop",14));
        materialsPanel.AddChild(_chunkChoice);
        _tabs.AddChild(materialsPanel);
        _limbs.Name = "Body parts";
        _tabs.AddChild(_limbs);
        var right = GameControls.Card(columns);
        right.AddChild(GameControls.Text("Inspection", 22));
        if(previewControl is not null)left.AddChild(previewControl);
        right.AddChild(GameControls.Scroll(_details));
        _equip = GameControls.ActionButton("Equip in main hand", Equip);
        _release = GameControls.ActionButton("Unequip main hand", Release);
        var handActions=new HBoxContainer();right.AddChild(handActions);
        handActions.AddChild(_equip);
        handActions.AddChild(_release);
        _drop = GameControls.ActionButton("Drop selected object", Drop);
        right.AddChild(_drop);
        right.AddChild(GameControls.Text("Wear equipment",18));
        var wearSelectors=new HBoxContainer();right.AddChild(wearSelectors);
        _wearPart.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        _wearBody.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        wearSelectors.AddChild(_wearPart);wearSelectors.AddChild(_wearBody);
        _wear=GameControls.ActionButton("Wear selected component",Wear);
        _unwear=GameControls.ActionButton("Remove worn item",Unwear);
        var wearActions=new HBoxContainer();right.AddChild(wearActions);
        wearActions.AddChild(_wear);wearActions.AddChild(_unwear);
        _map=GameControls.ActionButton("Map component to body part",MapComponent);
        _applyMapping=GameControls.ActionButton("Wear mapped item",ApplyMapping);
        _unwearAll=GameControls.ActionButton("Remove whole worn item",UnwearAll);
        right.AddChild(_map);
        right.AddChild(_mappingStatus);
        right.AddChild(_applyMapping);
        right.AddChild(_unwearAll);
        _delete=GameControls.ActionButton("Delete selected",ConfirmDelete);
        right.AddChild(_delete);
        _confirm.Title="Confirm deletion";
        Root.AddChild(_confirm);
        _confirm.Confirmed+=DeleteConfirmed;
        _limbs.ItemSelected+=index=>
        {
            if(_saving is not null||index<0||index>=_limbIds.Count)return;
            _selectedLimb=_limbIds[(int)index];ShowSelection();
        };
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
            if(_saving is not null||index<0||index>=_materialIds.Count)return;
            _selectedMaterial=_materialIds[(int)index];
            RefreshChunks();ShowSelection();
        };
        _chunkChoice.ItemSelected+=index=>
        {
            if(_saving is not null||index<0||index>=_chunkIds.Count)return;
            _selectedChunk=_chunkIds[(int)index];ShowSelection();
        };
        _tabs.TabChanged += _ => ShowSelection();
        var timer = new global::Godot.Timer { Autostart = true, WaitTime = .05 };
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
            _items.AddItem(ItemName(item) + (_character.MainHandItemId == item.ItemId ? " (held)" : _character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId))?" (worn)":""));
        }
        _limbs.Clear();_limbIds.Clear();
        foreach(var limb in _character.HeldBodyParts.Values)
        {
            _limbIds.Add(limb.ObjectId);_limbs.AddItem(limb.DisplayName+" (held)");
        }
        var limbIndex=_selectedLimb.HasValue?_limbIds.IndexOf(_selectedLimb.Value):-1;
        if(limbIndex>=0)_limbs.Select(limbIndex);else _selectedLimb=null;
        _materials.Clear();_materialIds.Clear();
        foreach(var summary in _character.GetMaterialSummaries().OrderBy(s=>s.MaterialId.Value))
        {
            _materialIds.Add(summary.MaterialId);
            _materials.AddItem($"{MaterialName(summary.MaterialId)} - {summary.TotalMass:F2} kg");
        }
        var itemIndex=_selectedItem.HasValue?_itemIds.IndexOf(_selectedItem.Value):-1;
        if(itemIndex>=0)_items.Select(itemIndex);else _selectedItem=null;
        var materialIndex=_selectedMaterial.HasValue?_materialIds.IndexOf(_selectedMaterial.Value):-1;
        if(materialIndex>=0)_materials.Select(materialIndex);else _selectedMaterial=null;
        RefreshChunks();
        ShowSelection();
    }

    private void RefreshChunks()
    {
        _chunkChoice.Clear();_chunkIds.Clear();
        if(_selectedMaterial is { } material)
            foreach(var chunk in _character.GetChunksByMaterial(material).OrderBy(c=>c.Id.Value))
            {
                _chunkIds.Add(chunk.Id);
                _chunkChoice.AddItem($"{chunk.Mass:F3} kg | Purity {chunk.Purity:P0}");
            }
        var index=_selectedChunk.HasValue?_chunkIds.IndexOf(_selectedChunk.Value):-1;
        if(_chunkIds.Count>0)
        {
            index=Math.Max(0,index);_chunkChoice.Select(index);_selectedChunk=_chunkIds[index];
        }
        else _selectedChunk=null;
        _chunkChoice.Disabled=_saving is not null||_chunkIds.Count==0;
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
        var limb = _tabs.CurrentTab == 2 && _selectedLimb is { } limbId &&
            _character.HeldBodyParts.TryGetValue(limbId,out var held) ? held : null;
        _preview?.Invoke(item,chunk,limb);
        if (limb is not null)
            ShowLimb(limb);
        else if (item is not null)
            ShowItem(item);
        else if (chunk is not null)
            ShowChunk(chunk);
        else
            _details.AddChild(GameControls.Text("Select a recorded inventory item or resource chunk.", 16, GameTheme.Muted));
        _equip.Disabled = _saving is not null || item is null || _character.MainHandItemId == item.ItemId ||
            _character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId));
        _release.Disabled = _saving is not null || item is null || !_character.BodyParts.Any(p=>p.HeldItemId==item.ItemId);
        _drop.Disabled = _saving is not null || (item is not null&&_character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId))) || (limb is null && item is null && chunk is null) || _dropObject is null || _saveWorld is null;
        _delete.Disabled=_saving is not null||(item is null&&chunk is null);
        _chunkChoice.Disabled=_saving is not null||_chunkIds.Count==0;
        RefreshWearSelectors(item);
        _items.MouseFilter=_materials.MouseFilter=_limbs.MouseFilter=_saving is not null?Control.MouseFilterEnum.Ignore:Control.MouseFilterEnum.Stop;
        _back.Disabled = _saving is not null;
    }

    private void ShowItem(ItemInstance item)
    {
        _details.AddChild(GameControls.Text(ItemName(item), 24, GameTheme.Gold));
        _details.AddChild(GameControls.Text($"Condition: {item.PhysicalLifecycleState}"));
        if(_derived is not null&&_definitions is not null&&item.Parts.Count>0)
        {
            var stats=_derived.ComputeItem(item,_character,_definitions);
            _details.AddChild(GameControls.Text($"Damage: {stats.DamagePotential:F1} | Attack speed: {stats.AttackSpeedFactor:F2} | Mass: {stats.TotalMass:F2} kg"));
        }
        var massText=_characters.TryGetItemLoad(item,out var volume,out var mass)?$"{mass:F2} kg | {volume:F2} L":"Unavailable";
        _details.AddChild(GameControls.Text($"Parts: {item.Parts.Count} | Loaded mass / volume: {massText}"));
        if(item.ArmourCoverage is { } coverage)
            foreach(var c in coverage.Where(c=>item.Parts.ContainsKey(c.ItemPartId)))
                _details.AddChild(GameControls.Text($"Armour: {c.CoveragePercent:P0} coverage | {c.Durability:F2}/{c.MaxDurability:F2} durability"));
        foreach (var part in item.Parts.Values)
        {
            _details.AddChild(new HSeparator());
            var name = _definitions is not null && _definitions.TryGetPart(part.DefinitionId, out var definition)
                ? definition.DisplayName : part.DefinitionId.Value;
            _details.AddChild(GameControls.Text(name, 18, GameTheme.Gold));
            _details.AddChild(GameControls.Text($"{MaterialName(part.MaterialId)} | MQ {part.MQ} | AQ {part.AQ}"));
            _details.AddChild(GameControls.Text($"Condition: {part.Durability.Current01:P0}"));
            if(part.Compartment is { } compartment)
                _details.AddChild(GameControls.Text($"Storage: {compartment.CurrentVolume:F2}/{compartment.MaxVolume:F2} L | {compartment.CurrentWeight:F2}/{compartment.MaxWeight:F2} kg | {compartment.Contents.Count} items"));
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
        var selected = _tabs.CurrentTab switch {0=>_selectedItem,1=>_selectedChunk,2=>_selectedLimb,_=>null};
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
        var summary=_character.GetMaterialSummaries().FirstOrDefault(s=>s.MaterialId==chunk.MaterialId);
        if(summary is not null)_details.AddChild(GameControls.Text($"All carried: {summary.TotalMass:F3} kg | Purity {summary.AveragePurity:P0} | Yield {summary.AverageYield:P0} | MQ {summary.MQ}"));
        if(_definitions is not null&&_definitions.TryGetMaterial(chunk.MaterialId,out var material))
        {
            var p=material.BaseProps;
            _details.AddChild(GameControls.Text($"Density: {p.Density:F1} | Durability: {p.Durability:F1} | Strength: {p.StructuralStrength:F1}\nFlexibility: {p.Flexibility:F1} | Stability: {p.Stability:F1}\nAffinity: {p.MagicalAffinity:F2} | Conductivity: {p.MagicalConductivity:F2} | Essence: {p.InherentEssence:F1}"));
        }
        _details.AddChild(GameControls.Text($"Mass: {chunk.Mass:F3} kg\nVolume: {chunk.Volume:F5} m3\nPurity: {chunk.Purity:P1}\nYield: {chunk.Yield:P1}"));
    }

    private void Equip()
    {
        if (_tabs.CurrentTab!=0 || _saving is not null || _selectedItem is not { } id || !_character.OwnsItem(id) || _characters.GetItem(id) is null)
            return;
        Execute(new EquipItemCommand(_character.Id, id));
    }

    private void Release()
    {
        if (_saving is null&&_tabs.CurrentTab==0&&_selectedItem is { } id)
            Execute(new UnequipItemCommand(_character.Id,ItemId:id));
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
            _saving = _saveWorld?.Invoke() ?? SaveInventoryAsync();
            _status.Text = "Saving equipment...";
            Refresh();
        }
        catch (Exception error) { GD.PushError(error.ToString()); _status.Text = error.Message; }
    }

    private async Task SaveInventoryAsync()
    {
        await _characters.ItemStorage.FlushToDiskAsync();
        await _characters.SaveCurrentCharacterAsync();
    }

    private void RefreshWearSelectors(ItemInstance? item)
    {
        var priorBody=_wearBody.Selected>=0&&_wearBody.Selected<_wearBodyIds.Count?(EntityId?)_wearBodyIds[_wearBody.Selected]:null;
        var priorPart=_wearPart.Selected>=0&&_wearPart.Selected<_wearPartIds.Count?(EntityId?)_wearPartIds[_wearPart.Selected]:null;
        _wearBody.Clear();_wearPart.Clear();_wearBodyIds.Clear();_wearPartIds.Clear();
        if(item is not null)
        {
            foreach(var part in item.Parts.Values.OrderBy(p=>p.PartId.Value))
            {
                _wearPartIds.Add(part.PartId);
                _wearPart.AddItem(part.DefinitionId.Value+(_mapping.TryGetValue(part.PartId,out var mapped)&&_mappingItem==item.ItemId?" -> "+_character.BodyParts.FirstOrDefault(p=>p.ComponentId==mapped)?.PartType:""));
            }
            foreach(var body in _character.BodyParts.Where(p=>!p.IsOrgan&&(!p.IsSevered||item.EquipMode==EquipMode.Inseparable)))
            {
                _wearBodyIds.Add(body.ComponentId);
                _wearBody.AddItem($"{body.PartType} (side {body.SideIndex+1})"+(body.IsSevered?" [missing]":body.WornItems.Any(w=>w.ItemId==item.ItemId)?" [worn]":""));
            }
        }
        var bodyIndex=priorBody.HasValue?_wearBodyIds.IndexOf(priorBody.Value):-1;
        var partIndex=priorPart.HasValue?_wearPartIds.IndexOf(priorPart.Value):-1;
        if(_wearBodyIds.Count>0)_wearBody.Select(Math.Max(0,bodyIndex));
        if(_wearPartIds.Count>0)_wearPart.Select(Math.Max(0,partIndex));
        if(_mappingItem!=item?.ItemId){_mapping.Clear();_mappingItem=item?.ItemId;}
        var multi=item is {IsWearable:true,EquipMode:not EquipMode.Individual,Parts.Count:>1};
        _wear.Disabled=_saving is not null||item is not {IsWearable:true}||multi||_wearPartIds.Count==0||_wearBodyIds.Count==0;
        _map.Visible=_applyMapping.Visible=_mappingStatus.Visible=multi;
        _map.Disabled=_saving is not null||!multi||_wearPartIds.Count==0||_wearBodyIds.Count==0;
        _applyMapping.Disabled=_saving is not null||!multi||item!.Parts.Values.Any(p=>p.Durability.Current01>0&&!_mapping.ContainsKey(p.PartId));
        _mappingStatus.Text=multi?$"Mapped {_mapping.Count} of {item!.Parts.Values.Count(p=>p.Durability.Current01>0)} surviving components":"";
        _unwearAll.Disabled=_saving is not null||item is null||!_character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId));
        _unwear.Disabled=_saving is not null||item is null||!_character.BodyParts.Any(p=>p.WornItems.Any(w=>w.ItemId==item.ItemId));
        _wearBody.Disabled=_saving is not null||_wearBodyIds.Count==0;
        _wearPart.Disabled=_saving is not null||_wearPartIds.Count==0;
    }

    private void Wear()
    {
        if(_saving is not null||_tabs.CurrentTab!=0||_selectedItem is not { } id||
            _wearBody.Selected<0||_wearBody.Selected>=_wearBodyIds.Count||
            _wearPart.Selected<0||_wearPart.Selected>=_wearPartIds.Count)return;
        Execute(new EquipItemCommand(_character.Id,id,_wearBodyIds[_wearBody.Selected].Value,_wearPartIds[_wearPart.Selected]));
    }

    private void MapComponent()
    {
        if(_saving is not null||_selectedItem is not { } id||_mappingItem!=id||
            _wearPart.Selected<0||_wearPart.Selected>=_wearPartIds.Count||
            _wearBody.Selected<0||_wearBody.Selected>=_wearBodyIds.Count)return;
        _mapping[_wearPartIds[_wearPart.Selected]]=_wearBodyIds[_wearBody.Selected];
        ShowSelection();
    }

    private void ApplyMapping()
    {
        if(_saving is not null||_selectedItem is not { } id||_mappingItem!=id)return;
        Execute(new EquipItemCommand(_character.Id,id,ComponentMappings:new Dictionary<EntityId,EntityId>(_mapping)));
    }

    private void UnwearAll()
    {
        if(_saving is null&&_tabs.CurrentTab==0&&_selectedItem is { } id)
            Execute(new UnequipItemCommand(_character.Id,ItemId:id,WholeItem:true));
    }

    private void Unwear()
    {
        if(_saving is not null||_tabs.CurrentTab!=0||_selectedItem is not { } id||
            _wearBody.Selected<0||_wearBody.Selected>=_wearBodyIds.Count)return;
        Execute(new UnequipItemCommand(_character.Id,_wearBodyIds[_wearBody.Selected].Value,id));
    }

    private void ConfirmDelete()
    {
        if(_saving is not null)return;
        _pendingDelete=null;_pendingMaterial=null;
        if(_tabs.CurrentTab==0&&_selectedItem is { } id&&_characters.GetItem(id) is { } item)
        {
            _pendingDelete=id;_confirm.DialogText="Permanently delete "+ItemName(item)+"?";
        }
        else if(_tabs.CurrentTab==1&&_selectedChunk is { } chunkId&&_character.GetResourceChunk(chunkId) is { } chunk)
        {
            _pendingMaterial=chunk.MaterialId;
            _confirm.DialogText="Permanently delete all carried "+MaterialName(chunk.MaterialId)+"?";
        }
        else return;
        _confirm.PopupCentered();
    }

    private void DeleteConfirmed()
    {
        if(_saving is not null||!ReferenceEquals(_characters.CurrentCharacter,_character))return;
        try
        {
            var success=_pendingDelete is { } id?_characters.TryDeleteInventoryObject(id):
                _pendingMaterial is { } material&&_characters.TryDeleteMaterial(material);
            if(!success){_status.Text="Cannot delete selected object. Remove worn gear or empty containers first.";return;}
            _saving=_saveWorld?.Invoke()??SaveInventoryAsync();
            Refresh();
        }
        catch(Exception error){GD.PushError(error.ToString());_status.Text=error.Message;}
        finally{_pendingDelete=null;_pendingMaterial=null;}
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
