using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System.Threading.Tasks;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>
/// Full-screen inventory popup panel for use in the dungeon game HUD.
/// Add to a Stage via <see cref="AddToStage"/>, then toggle with <see cref="Show"/> / <see cref="Hide"/>.
/// </summary>
public sealed class InventoryPopupPanel
{
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly LabelStyle _fontSmallStyle;
    private readonly LabelStyle _fontMedStyle;
    private readonly Nez.Sprites.SpriteAtlas? _forgeAtlas;
    private readonly Skin _skin;

    private Table? _root;
    private Table? _itemsTable;

    public bool IsVisible => _root?.IsVisible() ?? false;

    public InventoryPopupPanel(
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        LabelStyle fontSmallStyle,
        LabelStyle fontMedStyle,
        Nez.Sprites.SpriteAtlas? forgeAtlas,
        Skin skin)
    {
        _characterService = characterService;
        _definitionStore = definitionStore;
        _fontSmallStyle = fontSmallStyle;
        _fontMedStyle = fontMedStyle;
        _forgeAtlas = forgeAtlas;
        _skin = skin;
    }

    /// <summary>Builds the popup UI and adds it to the provided stage (hidden by default).</summary>
    public void AddToStage(Stage stage)
    {
        _root = stage.AddElement(new Table());
        _root.SetFillParent(true);
        _root.SetTouchable(Touchable.Enabled);
        _root.SetVisible(false);

        _root.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 160)));

        var panel = new Table();
        var border = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (border != null) panel.SetBackground(border);
        panel.Pad(20).PadTop(30);

        var titleLabel = new Label("INVENTORY", _fontMedStyle);
        titleLabel.SetFontColor(Color.Gold);
        panel.Add(titleLabel).Center().SetExpandX();
        panel.Row().SetPadTop(8);

        var hint = new Label("Press I to close", _fontSmallStyle);
        hint.SetFontColor(Color.Gray);
        panel.Add(hint).Center();
        panel.Row().SetPadTop(12);

        _itemsTable = new Table();
        _itemsTable.Top().Left();

        var scrollPane = new ScrollPane(_itemsTable, _skin);
        scrollPane.SetFadeScrollBars(false);
        panel.Add(scrollPane).SetMinWidth(500).SetMinHeight(400).Expand().Fill();

        _root.Add(panel).SetMinWidth(560).SetMinHeight(500);
    }

    public void Show()
    {
        Refresh();
        _root?.SetVisible(true);
    }

    public void Hide()
    {
        _root?.SetVisible(false);
    }

    public void Toggle()
    {
        if (IsVisible) Hide(); else Show();
    }

    /// <summary>Repopulates the item list from the current character's inventory.</summary>
    public void Refresh()
    {
        if (_itemsTable == null) return;
        _itemsTable.Clear();

        var character = _characterService.GetCurrentCharacter();
        if (character == null || character.Inventory.Count == 0)
        {
            AddEmptyLabel();
            return;
        }

        var items = _characterService.GetInventoryItems(character);
        if (items.Count == 0)
        {
            AddEmptyLabel();
            return;
        }

        var equippedMainHand = character.Equipment.GetSlot(EquipmentSlot.MainHand);

        foreach (var item in items)
        {
            var displayName = BuildItemName(item);
            var isEquipped = equippedMainHand.HasValue && equippedMainHand.Value == item.ItemId;

            var row = new Table();
            row.Left();

            var nameText = isEquipped ? $"[MainHand] {displayName}" : displayName;
            var nameLabel = new Label(nameText, _fontSmallStyle);
            nameLabel.SetFontColor(isEquipped ? Color.LimeGreen : Color.White);
            row.Add(nameLabel).Left().SetExpandX();

            var capturedItem = item;
            if (isEquipped)
            {
                var btn = MakeButton("Unequip");
                btn.OnClicked += async _ => await UnequipMainHandAsync();
                row.Add(btn).SetMinWidth(90).SetMinHeight(30).SetPadLeft(10).Right();
            }
            else
            {
                var btn = MakeButton("Equip");
                btn.OnClicked += async _ => await EquipToMainHandAsync(capturedItem.ItemId);
                row.Add(btn).SetMinWidth(90).SetMinHeight(30).SetPadLeft(10).Right();
            }

            _itemsTable.Add(row).Left().SetExpandX().Fill().SetPadBottom(6);
            _itemsTable.Row();
        }
    }

    private void AddEmptyLabel()
    {
        var label = new Label("No items in inventory", _fontSmallStyle);
        label.SetFontColor(Color.Gray);
        _itemsTable!.Add(label).Left();
    }

    private string BuildItemName(ItemInstance item)
    {
        if (_definitionStore != null &&
            _definitionStore.TryGetPart(item.Parts[item.RootPartId].DefinitionId, out var rootDef))
        {
            var rootPart = item.Parts[item.RootPartId];
            if (!string.IsNullOrEmpty(rootPart.MaterialId.Value) &&
                _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
            {
                return $"{rootDef.DisplayName} ({matDef.DisplayName})";
            }
            return rootDef.DisplayName;
        }
        return $"Item {item.ItemId.Value.ToString()[..8]}...";
    }

    private AtlasTextButton MakeButton(string text)
    {
        var style = new TextButtonStyle
        {
            Font = _fontSmallStyle.Font,
            FontColor = new Color(230, 215, 181)
        };

        if (_forgeAtlas != null)
        {
            style.Up   = UIDrawableManager.GetNineSlice(_forgeAtlas, "NotClickedButton2", 20, 20, 15, 15);
            style.Over = UIDrawableManager.GetNineSlice(_forgeAtlas, "ButtonHover2",      20, 20, 15, 15);
            style.Down = UIDrawableManager.GetNineSlice(_forgeAtlas, "ClickedButton2",    20, 20, 15, 15);
        }

        return new AtlasTextButton(text, style, Color.Black, new Vector2(2f, 2f), enableChecked: false);
    }

    private async Task EquipToMainHandAsync(EntityId itemId)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null) return;

        var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
            new EquipItemCommand(character.Id, itemId, EquipmentSlot.MainHand));

        if (result.Success)
        {
            await _characterService.SaveCurrentCharacterAsync();
            Refresh();
        }
    }

    private async Task UnequipMainHandAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null) return;

        var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
            new UnequipItemCommand(character.Id, EquipmentSlot.MainHand));

        if (result.Success)
        {
            await _characterService.SaveCurrentCharacterAsync();
            Refresh();
        }
    }
}
