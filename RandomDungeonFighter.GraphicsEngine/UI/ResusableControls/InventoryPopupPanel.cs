using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>
/// Fixed-size inventory popup with filter tabs (Materials / Items),
/// a left summary panel with item/material preview image, a right
/// scrollable inventory grid, and action buttons below the grid.
/// </summary>
public sealed class InventoryPopupPanel
{
    // ── Dependencies ────────────────────────────────────────────────
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore? _definitionStore;
    private readonly IDerivedStatsService? _derivedStatsService;
    private readonly LabelStyle _fontSmallStyle;
    private readonly LabelStyle _fontMedStyle;
    private readonly SpriteAtlas? _forgeAtlas;
    private readonly GameSkin _skin;

    // ── Layout constants ────────────────────────────────────────────
    private const float PopupWidthPct = 0.70f;
    private const float PopupHeightPct = 0.70f;
    private const float SummaryWidthPct = 0.32f;
    private const float ListWidthPct = 0.68f;
    private const float Pad = 16f;
    private const float SectionGap = 10f;
    private const float IconSize = 64f;
    private const float RowHeight = 36f;
    private const float AttrIconSize = 14f;

    // ── UI roots ────────────────────────────────────────────────────
    private Table? _root;
    private Table? _popupPanel;

    // Filter
    private ItemCategory _activeFilter = ItemCategory.Material; // default to materials
    private AtlasTextButton? _filterMaterials;
    private AtlasTextButton? _filterItems;

    // Content panels
    private Table? _summaryPanel;
    private Table? _listTable;
    private ScrollPane? _listScroll;

    // Right column (list + buttons) outer container
    private Table? _rightColumn;

    // Summary labels
    private Image? _previewImage;
    private Table? _iconArea;
    private FancyLabel? _summaryName;
    private FancyLabel? _summaryCategory;
    private FancyLabel? _summaryEquipped;
    private readonly FancyLabel?[] _attrValues = new FancyLabel?[10];

    // Action buttons
    private AtlasTextButton? _btnDelete;
    private AtlasTextButton? _btnEquip;
    private AtlasTextButton? _btnUnequip;

    // ── Selection state ─────────────────────────────────────────────
    private EntityId? _selectedItemId;
    private int _selectedMaterialIndex = -1;
    private ItemCategory? _selectedCategory;
    private Button? _selectedRow;

    // Cached data
    private IReadOnlyList<ItemInstance> _cachedItems = Array.Empty<ItemInstance>();
    private IReadOnlyList<MaterialStack> _cachedMaterials = Array.Empty<MaterialStack>();
    private EntityId? _equippedMainHand;

    // ── Colours ─────────────────────────────────────────────────────
    private static readonly Color GoldColor = new(255, 215, 0);
    private static readonly Color ActiveFilterBg = new(80, 70, 50);
    private static readonly Color SelectedRowBg = new(70, 60, 45);
    private static readonly Color HoverRowBg = new(55, 48, 38);
    private static readonly Color EquippedColor = Color.LimeGreen;
    private static readonly Color DimText = new(160, 155, 140);
    private static readonly Color AttrLabelColor = new(180, 175, 160);
    private static readonly Color AttrValueColor = Color.White;
    private static readonly Color IconPlaceholderColor = new(60, 55, 45);

    // Attribute display order + unique color icons
    private static readonly (string Label, Color IconColor)[] AttrDefs =
    {
        ("Durability",          new Color(180, 60, 60)),
        ("Density",             new Color(120, 100, 70)),
        ("Structural Strength", new Color(90, 140, 200)),
        ("Flexibility",         new Color(100, 200, 120)),
        ("Damage Potential",    new Color(220, 80, 40)),
        ("Attack Speed",        new Color(200, 200, 60)),
        ("Assembly Quality",    new Color(160, 120, 200)),
        ("Material Quality",    new Color(80, 180, 180)),
        ("Instability",         new Color(200, 60, 180)),
        ("Weight",              new Color(140, 140, 140)),
    };

    // Row background drawable (same as ProcessingScene)
    private NinePatchDrawable? _headerBackground;
    private SpriteDrawable? _rowBackground;

    // Sprite cache for item part textures
    private readonly Dictionary<string, Texture2D> _spriteTextureCache = new();

    public bool IsVisible => _root?.IsVisible() ?? false;

    public InventoryPopupPanel(
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        IDerivedStatsService? derivedStatsService,
        LabelStyle fontSmallStyle,
        LabelStyle fontMedStyle,
        SpriteAtlas? forgeAtlas,
        GameSkin skin)
    {
        _characterService = characterService;
        _definitionStore = definitionStore;
        _derivedStatsService = derivedStatsService;
        _fontSmallStyle = fontSmallStyle;
        _fontMedStyle = fontMedStyle;
        _forgeAtlas = forgeAtlas;
        _skin = skin;
    }

    // ════════════════════════════════════════════════════════════════
    //  PUBLIC API
    // ════════════════════════════════════════════════════════════════

    public void AddToStage(Stage stage)
    {
        _headerBackground = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "SelectionRowBar84px", 3, 3, 3, 3);
        _rowBackground = UIDrawableManager.GetSpriteDrawable(
            "Content/Images/UI/ForgeAtlas.atlas", "SelectionRowBarNoBorder");

        var screenW = Screen.Width;
        var screenH = Screen.Height;
        var popupW = screenW * PopupWidthPct;
        var popupH = screenH * PopupHeightPct;

        // Full-screen dimmed overlay
        _root = stage.AddElement(new Table());
        _root.SetFillParent(true);
        _root.SetTouchable(Touchable.Enabled);
        _root.SetVisible(false);
        _root.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 160)));

        // Centred popup panel
        _popupPanel = new Table();
        var border = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (border != null) _popupPanel.SetBackground(border);
        _popupPanel.Pad(Pad).PadTop(Pad + 8);
        _popupPanel.Top();

        // ── HEADER (title only, no hint) ──
        BuildHeader(_popupPanel);
        _popupPanel.Row().SetPadTop(SectionGap);

        // ── MAIN CONTENT AREA (left summary + right list with filters and buttons) ──
        BuildContentArea(_popupPanel, popupW, popupH);

        _root.Add(_popupPanel).SetMinWidth(popupW).SetMinHeight(popupH)
            .SetMaxWidth(popupW).SetMaxHeight(popupH);
    }

    public void Show()
    {
        RefreshData();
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

    public void Refresh()
    {
        RefreshData();
        RefreshList();
        RefreshSummary();
        RefreshButtonStates();
    }

    // ════════════════════════════════════════════════════════════════
    //  LAYOUT BUILDERS
    // ════════════════════════════════════════════════════════════════

    private void BuildHeader(Table parent)
    {
        var header = new FancyLabel("INVENTORY", _skin);
        header.SetFontColor(GoldColor);
        parent.Add(header).Center().SetExpandX().SetColspan(2);
    }

    private void BuildContentArea(Table parent, float popupW, float popupH)
    {
        var contentW = popupW - (Pad * 2) - 40;
        var summaryW = contentW * SummaryWidthPct;
        var listW = contentW * ListWidthPct;

        // ── LEFT: Summary panel with WrapWithHeader ──
        _summaryPanel = new Table();
        _summaryPanel.Top().Left();
        _summaryPanel.Pad(Pad).PadTop(Pad + 16);

        var summaryBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (summaryBorder != null)
        {
            summaryBorder.MinWidth = 0;
            summaryBorder.MinHeight = 0;
            _summaryPanel.SetBackground(summaryBorder);
        }
        else
        {
            _summaryPanel.SetBackground(new PrimitiveDrawable(new Color(30, 27, 22)));
        }

        BuildSummaryContent(_summaryPanel);

        // Wrap summary with overlapping header bar
        var summaryStack = WrapWithHeader(_summaryPanel, "Item Summary");

        var summaryScroll = new ScrollPane(summaryStack, _skin);
        summaryScroll.SetFadeScrollBars(true);
        summaryScroll.SetScrollingDisabled(true, false);

        // ── RIGHT: Filter row + Item list + Action buttons ──
        _rightColumn = new Table();
        _rightColumn.Top().Left();

        // Filter row at top of right column
        BuildFilterRow(_rightColumn);
        _rightColumn.Row().SetPadTop(SectionGap);

        // List area with 9-slice border
        var listOuter = new Table();
        listOuter.Top().Left();
        listOuter.Pad(Pad / 2);

        var listBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (listBorder != null)
        {
            listBorder.MinWidth = 0;
            listBorder.MinHeight = 0;
            listOuter.SetBackground(listBorder);
        }
        else
        {
            listOuter.SetBackground(new PrimitiveDrawable(new Color(30, 27, 22)));
        }

        _listTable = new Table();
        _listTable.Top().Left();

        _listScroll = new ScrollPane(_listTable, _skin);
        _listScroll.SetFadeScrollBars(false);
        _listScroll.SetScrollingDisabled(true, false);

        listOuter.Add(_listScroll).Expand().Fill().Top();
        _rightColumn.Add(listOuter).Expand().Fill().Top();
        _rightColumn.Row().SetPadTop(SectionGap);

        // Action buttons below the list
        BuildActionButtons(_rightColumn);

        parent.Add(summaryScroll).SetMinWidth(summaryW).SetMaxWidth(summaryW).Expand().Fill().Top();
        parent.Add(_rightColumn).SetMinWidth(listW).Expand().Fill().Top().SetPadLeft(SectionGap);
    }

    private void BuildSummaryContent(Table panel)
    {
        // Preview image area
        _iconArea = new Table();
        _iconArea.SetBackground(new PrimitiveDrawable(IconPlaceholderColor));

        _previewImage = new Image((Nez.UI.IDrawable)null, Scaling.Fit);
        _iconArea.Add(_previewImage).SetMinWidth(IconSize).SetMinHeight(IconSize)
            .SetMaxWidth(IconSize).SetMaxHeight(IconSize).Center().Expand();

        panel.Add(_iconArea).SetMinWidth(IconSize + 8).SetMinHeight(IconSize + 8)
            .SetMaxWidth(IconSize + 8).SetMaxHeight(IconSize + 8).Center();
        panel.Row().SetPadTop(8);

        // Item name
        _summaryName = new FancyLabel("No item selected", _skin);
        _summaryName.SetFontColor(DimText);
        panel.Add(_summaryName).SetExpandX().Left().SetPadRight(Pad);
        panel.Row().SetPadTop(4);

        // Category
        _summaryCategory = new FancyLabel("", _skin);
        _summaryCategory.SetFontColor(DimText);
        panel.Add(_summaryCategory).Left().SetExpandX().SetPadRight(Pad);
        panel.Row().SetPadTop(4);

        // Equipped state
        _summaryEquipped = new FancyLabel("", _skin);
        _summaryEquipped.SetFontColor(DimText);
        panel.Add(_summaryEquipped).Left().SetExpandX().SetPadRight(Pad);
        panel.Row().SetPadTop(SectionGap);

        // Attribute rows with colored icon square + label + value
        for (var i = 0; i < AttrDefs.Length; i++)
        {
            var (attrLabel, iconColor) = AttrDefs[i];

            var row = new Table();
            row.Left();

            var iconSquare = new Table();
            iconSquare.SetBackground(new PrimitiveDrawable(iconColor));
            row.Add(iconSquare).SetMinWidth(AttrIconSize).SetMinHeight(AttrIconSize)
                .SetMaxWidth(AttrIconSize).SetMaxHeight(AttrIconSize).SetPadRight(6);

            var lbl = new FancyLabel(attrLabel, _skin);
            lbl.SetFontColor(AttrLabelColor);
            row.Add(lbl).Left().SetExpandX();

            var val = new FancyLabel("N/A", _skin);
            val.SetFontColor(AttrValueColor);
            _attrValues[i] = val;
            row.Add(val).Right().SetPadRight(Pad);

            panel.Add(row).SetExpandX().SetFillX().SetPadRight(Pad / 2);
            panel.Row().SetPadTop(3);
        }
    }

    private void BuildFilterRow(Table parent)
    {
        var filterRow = new Table();
        filterRow.Left();

        _filterMaterials = MakeButton("Materials");
        _filterItems = MakeButton("Items");

        _filterMaterials.OnClicked += _ => SetFilter(ItemCategory.Material);
        _filterItems.OnClicked += _ => SetFilter(ItemCategory.Item);

        filterRow.Add(_filterMaterials).SetMinWidth(110).SetMinHeight(32).SetPadRight(6);
        filterRow.Add(_filterItems).SetMinWidth(90).SetMinHeight(32);

        parent.Add(filterRow).Left().SetExpandX();
    }

    private void BuildActionButtons(Table parent)
    {
        var row = new Table();
        row.Center();

        _btnDelete = MakeButton("Delete");
        _btnEquip = MakeButton("Equip");
        _btnUnequip = MakeButton("Unequip");

        _btnDelete.OnClicked += async _ => await DeleteSelectedAsync();
        _btnEquip.OnClicked += async _ => await EquipSelectedAsync();
        _btnUnequip.OnClicked += async _ => await UnequipSelectedAsync();

        row.Add(_btnDelete).SetMinWidth(70).SetMinHeight(26).SetPadRight(8);
        row.Add(_btnEquip).SetMinWidth(70).SetMinHeight(26).SetPadRight(8);
        row.Add(_btnUnequip).SetMinWidth(70).SetMinHeight(26);

        parent.Add(row).Center().SetExpandX();
    }

    /// <summary>
    /// Wraps a panel in a Stack with an overlapping header bar (same pattern as ProcessingScene).
    /// </summary>
    private Stack WrapWithHeader(Table panel, string title)
    {
        var stack = new Stack();
        stack.Add(panel);

        var headerOverlay = new Table();
        headerOverlay.Top();

        for (var i = 0; i < 8; i++)
            headerOverlay.Add(new Table()).SetExpandX().SetMinHeight(0).SetMaxHeight(0);
        headerOverlay.Row();

        var bg = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
        if (bg != null) bg.MinHeight = 30;

        var headerBar = new Table();
        if (bg != null) headerBar.SetBackground(bg);

        var headerLabel = new FancyLabel(title, _skin);
        headerLabel.SetFontColor(GoldColor);
        headerBar.Add(headerLabel).Center().Expand();

        headerOverlay.Add(new Table()).SetMinHeight(30);
        headerOverlay.Add(headerBar).SetColspan(6).SetMinHeight(30).SetMaxHeight(30).Fill();
        headerOverlay.Add(new Table()).SetMinHeight(30);

        stack.Add(headerOverlay);

        return stack;
    }

    // ════════════════════════════════════════════════════════════════
    //  FILTER
    // ════════════════════════════════════════════════════════════════

    private void SetFilter(ItemCategory category)
    {
        _activeFilter = category;
        UpdateFilterVisuals();

        if (!IsSelectionInFilter())
            ClearSelection();

        RefreshList();
        RefreshSummary();
        RefreshButtonStates();
    }

    private bool IsSelectionInFilter()
    {
        if (_selectedCategory == null) return false;
        return _selectedCategory == _activeFilter;
    }

    private void UpdateFilterVisuals()
    {
        StyleFilterButton(_filterMaterials, _activeFilter == ItemCategory.Material);
        StyleFilterButton(_filterItems, _activeFilter == ItemCategory.Item);
    }

    private void StyleFilterButton(AtlasTextButton? btn, bool active)
    {
        if (btn == null) return;
        var style = btn.GetStyle();
        if (active)
        {
            var activeBg = new PrimitiveDrawable(ActiveFilterBg);
            activeBg.MinWidth = 0;
            activeBg.MinHeight = 0;
            style.Over = activeBg;
        }
        else
        {
            style.Over = UIDrawableManager.GetNineSlice(_forgeAtlas, "ButtonHover2", 20, 20, 15, 15);
        }
        btn.SetStyle(style);
    }

    // ════════════════════════════════════════════════════════════════
    //  DATA
    // ════════════════════════════════════════════════════════════════

    private void RefreshData()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null)
        {
            _cachedItems = Array.Empty<ItemInstance>();
            _cachedMaterials = Array.Empty<MaterialStack>();
            _equippedMainHand = null;
            return;
        }

        _cachedItems = _characterService.GetInventoryItems(character);
        _cachedMaterials = character.MaterialBag;
        _equippedMainHand = character.Equipment.GetSlot(EquipmentSlot.MainHand);
    }

    // ════════════════════════════════════════════════════════════════
    //  LIST
    // ════════════════════════════════════════════════════════════════

    private void RefreshList()
    {
        if (_listTable == null) return;
        _listTable.Clear();
        _selectedRow = null;

        if (_activeFilter == ItemCategory.Material)
        {
            if (_cachedMaterials.Count > 0)
            {
                AddMaterialColumnHeaders();

                for (var i = 0; i < _cachedMaterials.Count; i++)
                {
                    AddMaterialRow(_cachedMaterials[i], i);
                    AddRowSeparator();
                }
            }
            else
            {
                AddEmptyMessage("No materials in inventory");
            }
        }
        else
        {
            if (_cachedItems.Count > 0)
            {
                AddItemColumnHeaders();

                foreach (var item in _cachedItems)
                {
                    AddItemRow(item);
                    AddRowSeparator();
                }
            }
            else
            {
                AddEmptyMessage("No items in inventory");
            }
        }
    }

    private void AddEmptyMessage(string text)
    {
        var emptyLabel = new FancyLabel(text, _skin);
        emptyLabel.SetFontColor(DimText);
        _listTable!.Add(emptyLabel).Left().SetPadTop(20).SetPadLeft(8);
        _listTable.Row();
    }

    /// <summary>
    /// Material columns: Name | Weight | Amount
    /// </summary>
    private void AddMaterialColumnHeaders()
    {
        var headerRow = new Table();
        headerRow.SetHeight(15);
        if (_headerBackground != null)
            headerRow.SetBackground(_headerBackground);

        AddHeaderCell(headerRow, "Name", 0.50f);
        AddVerticalSeparator(headerRow);
        AddHeaderCell(headerRow, "Weight", 0.25f);
        AddVerticalSeparator(headerRow);
        AddHeaderCell(headerRow, "Amount", 0.25f);

        _listTable!.Add(headerRow).Fill().SetExpandX();
        _listTable.Row();

        var sep = new Table();
        sep.SetBackground(new PrimitiveDrawable(Color.Black));
        _listTable.Add(sep).Fill().SetExpandX();
        _listTable.Row().SetMinHeight(2);
    }

    /// <summary>
    /// Item columns: Name | Weight
    /// </summary>
    private void AddItemColumnHeaders()
    {
        var headerRow = new Table();
        headerRow.SetHeight(15);
        if (_headerBackground != null)
            headerRow.SetBackground(_headerBackground);

        AddHeaderCell(headerRow, "Name", 0.65f);
        AddVerticalSeparator(headerRow);
        AddHeaderCell(headerRow, "Weight", 0.35f);

        _listTable!.Add(headerRow).Fill().SetExpandX();
        _listTable.Row();

        var sep = new Table();
        sep.SetBackground(new PrimitiveDrawable(Color.Black));
        _listTable.Add(sep).Fill().SetExpandX();
        _listTable.Row().SetMinHeight(2);
    }

    private void AddHeaderCell(Table row, string label, float widthPct)
    {
        var cellTable = new Table();
        var headerLabel = new FancyLabel(label, _skin);
        headerLabel.SetFontColor(GoldColor);
        cellTable.Add(headerLabel).Expand().Fill();
        row.Add(cellTable).Expand().Fill().SetMinHeight(15);
    }

    private static void AddVerticalSeparator(Table row)
    {
        var separator = new Table();
        separator.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
        row.Add(separator).Width(1);
    }

    private void AddRowSeparator()
    {
        var separatorRow = new Table();
        separatorRow.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
        _listTable!.Add(separatorRow).Fill().SetMinHeight(1).SetMaxHeight(1).SetExpandX();
        _listTable.Row().SetMinHeight(1).SetMaxHeight(1).SetPadTop(0).SetPadBottom(0);
    }

    private void AddMaterialRow(MaterialStack stack, int index)
    {
        var isSelected = _selectedCategory == ItemCategory.Material && _selectedMaterialIndex == index;
        var rowStyle = new ButtonStyle
        {
            Up = isSelected && _rowBackground != null ? (Nez.UI.IDrawable)_rowBackground : new PrimitiveDrawable(Color.Transparent),
            Over = new PrimitiveDrawable(HoverRowBg)
        };
        var row = new Button(rowStyle);
        row.Left();

        // Name column
        var matName = GetMaterialDisplayName(stack.MaterialId);
        var nameLabel = new FancyLabel(matName, _skin);
        nameLabel.SetFontColor(Color.White);
        row.Add(nameLabel).Left().SetExpandX();
        AddVerticalSeparator(row);

        // Weight column (N/A for raw materials)
        var weightLabel = new FancyLabel("N/A", _skin);
        weightLabel.SetFontColor(DimText);
        row.Add(weightLabel).Left().SetExpandX();
        AddVerticalSeparator(row);

        // Amount column
        var amountLabel = new FancyLabel($"{stack.Quantity:F1}", _skin);
        amountLabel.SetFontColor(DimText);
        row.Add(amountLabel).Left().SetExpandX();

        var capturedIndex = index;
        row.OnClicked += _ => SelectMaterial(capturedIndex, row);

        _listTable!.Add(row).Left().SetExpandX().SetFillX()
            .SetMinHeight(RowHeight).SetMaxHeight(RowHeight);
        _listTable.Row().SetMinHeight((int)RowHeight).SetMaxHeight((int)RowHeight);

        if (isSelected) _selectedRow = row;
    }

    private void AddItemRow(ItemInstance item)
    {
        var isEquipped = _equippedMainHand.HasValue && _equippedMainHand.Value == item.ItemId;
        var isSelected = _selectedCategory == ItemCategory.Item && _selectedItemId.HasValue && _selectedItemId.Value == item.ItemId;
        var rowStyle = new ButtonStyle
        {
            Up = isSelected && _rowBackground != null ? (Nez.UI.IDrawable)_rowBackground : new PrimitiveDrawable(Color.Transparent),
            Over = new PrimitiveDrawable(HoverRowBg)
        };
        var row = new Button(rowStyle);
        row.Left();

        // Name column (with equipped indicator)
        var displayName = BuildItemDisplayName(item);
        if (isEquipped) displayName = $"[E] {displayName}";
        var nameLabel = new FancyLabel(displayName, _skin);
        nameLabel.SetFontColor(isEquipped ? EquippedColor : Color.White);
        row.Add(nameLabel).Left().SetExpandX();
        AddVerticalSeparator(row);

        // Weight column
        var weightText = "N/A";
        if (_derivedStatsService != null && _definitionStore != null)
        {
            var character = _characterService.GetCurrentCharacter();
            var wielder = character?.ToItemsCharacter();
            var stats = _derivedStatsService.ComputeItem(item, wielder, _definitionStore);
            if (stats != null)
                weightText = $"{stats.TotalMass:F2} kg";
        }
        var weightLabel = new FancyLabel(weightText, _skin);
        weightLabel.SetFontColor(DimText);
        row.Add(weightLabel).Left().SetExpandX();

        var capturedId = item.ItemId;
        row.OnClicked += _ => SelectItem(capturedId, row);

        _listTable!.Add(row).Left().SetExpandX().SetFillX()
            .SetMinHeight(RowHeight).SetMaxHeight(RowHeight);
        _listTable.Row().SetMinHeight((int)RowHeight).SetMaxHeight((int)RowHeight);

        if (isSelected) _selectedRow = row;
    }

    // ════════════════════════════════════════════════════════════════
    //  SELECTION
    // ════════════════════════════════════════════════════════════════

    private void SelectItem(EntityId itemId, Button row)
    {
        ClearRowHighlight();
        _selectedItemId = itemId;
        _selectedMaterialIndex = -1;
        _selectedCategory = ItemCategory.Item;
        _selectedRow = row;
        var style = row.GetStyle();
        style.Up = _rowBackground != null ? (Nez.UI.IDrawable)_rowBackground : new PrimitiveDrawable(SelectedRowBg);
        row.SetStyle(style);

        RefreshSummary();
        RefreshButtonStates();
    }

    private void SelectMaterial(int index, Button row)
    {
        ClearRowHighlight();
        _selectedItemId = null;
        _selectedMaterialIndex = index;
        _selectedCategory = ItemCategory.Material;
        _selectedRow = row;
        var style = row.GetStyle();
        style.Up = _rowBackground != null ? (Nez.UI.IDrawable)_rowBackground : new PrimitiveDrawable(SelectedRowBg);
        row.SetStyle(style);

        RefreshSummary();
        RefreshButtonStates();
    }

    private void ClearSelection()
    {
        ClearRowHighlight();
        _selectedItemId = null;
        _selectedMaterialIndex = -1;
        _selectedCategory = null;
        _selectedRow = null;
    }

    private void ClearRowHighlight()
    {
        if (_selectedRow != null)
        {
            var style = _selectedRow.GetStyle();
            style.Up = new PrimitiveDrawable(Color.Transparent);
            _selectedRow.SetStyle(style);
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  SUMMARY PANEL
    // ════════════════════════════════════════════════════════════════

    private void RefreshSummary()
    {
        if (_selectedCategory == ItemCategory.Item && _selectedItemId.HasValue)
            RefreshItemSummary();
        else if (_selectedCategory == ItemCategory.Material && _selectedMaterialIndex >= 0)
            RefreshMaterialSummary();
        else
            ResetSummary();
    }

    private void ResetSummary()
    {
        _summaryName?.SetText("No item selected");
        _summaryName?.SetFontColor(DimText);
        _summaryCategory?.SetText("");
        _summaryEquipped?.SetText("");
        _previewImage?.SetDrawable(null);
        _iconArea?.SetBackground(new PrimitiveDrawable(IconPlaceholderColor));

        for (var i = 0; i < _attrValues.Length; i++)
        {
            _attrValues[i]?.SetText("N/A");
            _attrValues[i]?.SetFontColor(AttrValueColor);
        }
    }

    private void RefreshItemSummary()
    {
        var item = _cachedItems.FirstOrDefault(i => i.ItemId == _selectedItemId!.Value);
        if (item == null) { ResetSummary(); return; }

        var isEquipped = _equippedMainHand.HasValue && _equippedMainHand.Value == item.ItemId;

        _summaryName?.SetText(BuildItemDisplayName(item));
        _summaryName?.SetFontColor(Color.White);
        _summaryCategory?.SetText("Item");
        _summaryCategory?.SetFontColor(DimText);
        _summaryEquipped?.SetText(isEquipped ? "Equipped" : "Not Equipped");
        _summaryEquipped?.SetFontColor(isEquipped ? EquippedColor : DimText);

        // Set item preview image from root part sprite
        SetItemPreviewImage(item);

        // Compute derived stats
        ItemDerivedStats? stats = null;
        if (_derivedStatsService != null && _definitionStore != null)
        {
            var character = _characterService.GetCurrentCharacter();
            var wielder = character?.ToItemsCharacter();
            stats = _derivedStatsService.ComputeItem(item, wielder, _definitionStore);
        }

        // Get root part material properties
        EffectiveMaterialProps? matProps = null;
        if (_definitionStore != null && item.Parts.TryGetValue(item.RootPartId, out var rootPart))
        {
            if (!string.IsNullOrEmpty(rootPart.MaterialId.Value) &&
                _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
            {
                matProps = new EffectiveMaterialProps(
                    matDef.BaseProps.Density,
                    matDef.BaseProps.StructuralStrength,
                    matDef.BaseProps.Durability,
                    matDef.BaseProps.Flexibility,
                    matDef.BaseProps.MagicalAffinity,
                    matDef.BaseProps.MagicalConductivity,
                    matDef.BaseProps.Stability,
                    matDef.BaseProps.InherentEssence);
            }
        }

        var durability = item.Parts.TryGetValue(item.RootPartId, out var rp) ? rp.Durability.Current01 : 0.0;
        SetAttr(0, $"{durability:P0}");
        SetAttr(1, matProps != null ? $"{matProps.Density:F1}" : "N/A");
        SetAttr(2, matProps != null ? $"{matProps.StructuralStrength:F1}" : "N/A");
        SetAttr(3, matProps != null ? $"{matProps.Flexibility:F1}" : "N/A");
        SetAttr(4, stats != null ? $"{stats.DamagePotential:F1}" : "N/A");
        SetAttr(5, stats != null ? $"{stats.AttackSpeedFactor:F2}" : "N/A");

        var aq = item.Parts.TryGetValue(item.RootPartId, out var aqPart) ? aqPart.AQ : 0;
        SetAttr(6, $"{aq}");

        var mq = item.Parts.TryGetValue(item.RootPartId, out var mqPart) ? mqPart.MQ : 0;
        SetAttr(7, $"{mq}");

        SetAttr(8, stats != null ? $"{stats.InstabilityRiskIndicator}" : "N/A");
        SetAttr(9, stats != null ? $"{stats.TotalMass:F2} kg" : "N/A");
    }

    private void RefreshMaterialSummary()
    {
        if (_selectedMaterialIndex < 0 || _selectedMaterialIndex >= _cachedMaterials.Count)
        {
            ResetSummary();
            return;
        }

        var stack = _cachedMaterials[_selectedMaterialIndex];

        var name = GetMaterialDisplayName(stack.MaterialId);
        _summaryName?.SetText(name);
        _summaryName?.SetFontColor(Color.White);
        _summaryCategory?.SetText("Material");
        _summaryCategory?.SetFontColor(DimText);
        _summaryEquipped?.SetText("Not Equippable");
        _summaryEquipped?.SetFontColor(DimText);

        // Set material preview image from MaterialAtlas
        SetMaterialPreviewImage(stack.MaterialId);

        MaterialDef? matDef = null;
        _definitionStore?.TryGetMaterial(stack.MaterialId, out matDef);

        SetAttr(0, matDef != null ? $"{matDef.BaseProps.Durability:F1}" : "N/A");
        SetAttr(1, matDef != null ? $"{matDef.BaseProps.Density:F1}" : "N/A");
        SetAttr(2, matDef != null ? $"{matDef.BaseProps.StructuralStrength:F1}" : "N/A");
        SetAttr(3, matDef != null ? $"{matDef.BaseProps.Flexibility:F1}" : "N/A");
        SetAttr(4, "N/A");
        SetAttr(5, "N/A");
        SetAttr(6, "N/A");
        SetAttr(7, $"{stack.MQ}");
        SetAttr(8, "N/A");
        SetAttr(9, "N/A");
    }

    private void SetAttr(int index, string value)
    {
        if (index >= 0 && index < _attrValues.Length)
            _attrValues[index]?.SetText(value);
    }

    // ════════════════════════════════════════════════════════════════
    //  PREVIEW IMAGES
    // ════════════════════════════════════════════════════════════════

    private void SetItemPreviewImage(ItemInstance item)
    {
        if (_previewImage == null || _definitionStore == null) return;

        // Use the root part's sprite as the item preview
        if (item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
            _definitionStore.TryGetPart(rootPart.DefinitionId, out var partDef) &&
            partDef.DefaultSprite != null &&
            !string.IsNullOrEmpty(partDef.DefaultSprite.AssetPath))
        {
            var texture = LoadSpriteTexture(partDef.DefaultSprite.AssetPath);
            if (texture != null)
            {
                _previewImage.SetDrawable(new SpriteDrawable(texture));
                _iconArea?.SetBackground(new PrimitiveDrawable(new Color(40, 38, 32)));
                return;
            }
        }

        _previewImage.SetDrawable(null);
        _iconArea?.SetBackground(new PrimitiveDrawable(IconPlaceholderColor));
    }

    private void SetMaterialPreviewImage(DefinitionId materialId)
    {
        if (_previewImage == null || _definitionStore == null) return;

        if (_definitionStore.TryGetMaterial(materialId, out var matDef) &&
            !string.IsNullOrEmpty(matDef.IconPath))
        {
            var sprite = UIDrawableManager.GetSprite("Content/Images/UI/MaterialAtlas.atlas", matDef.IconPath);
            if (sprite != null)
            {
                _previewImage.SetDrawable(new SpriteDrawable(sprite));
                _iconArea?.SetBackground(new PrimitiveDrawable(new Color(40, 38, 32)));
                return;
            }
        }

        _previewImage.SetDrawable(null);
        _iconArea?.SetBackground(new PrimitiveDrawable(IconPlaceholderColor));
    }

    private Texture2D? LoadSpriteTexture(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return null;

        if (_spriteTextureCache.TryGetValue(assetPath, out var cached))
            return cached;

        try
        {
            var texture = Core.Content.LoadTexture(assetPath);
            if (texture != null)
                _spriteTextureCache[assetPath] = texture;
            return texture;
        }
        catch
        {
            return null;
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  ACTION BUTTONS
    // ════════════════════════════════════════════════════════════════

    private void RefreshButtonStates()
    {
        var hasSelection = _selectedCategory != null;
        var isItem = _selectedCategory == ItemCategory.Item;

        var isEquipped = false;
        if (isItem && _selectedItemId.HasValue)
            isEquipped = _equippedMainHand.HasValue && _equippedMainHand.Value == _selectedItemId.Value;

        _btnDelete?.SetDisabled(!hasSelection);
        _btnEquip?.SetDisabled(!isItem || !hasSelection || isEquipped);
        _btnUnequip?.SetDisabled(!isItem || !hasSelection || !isEquipped);
    }

    private async Task DeleteSelectedAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null) return;

        if (_selectedCategory == ItemCategory.Item && _selectedItemId.HasValue)
        {
            var isEquipped = _equippedMainHand.HasValue && _equippedMainHand.Value == _selectedItemId.Value;
            if (isEquipped)
            {
                _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                    new UnequipItemCommand(character.Id, EquipmentSlot.MainHand));
            }

            _characterService.Dispatcher.Dispatch<InventoryCommandResult>(
                new RemoveItemFromInventoryCommand(character.Id, _selectedItemId.Value));

            _characterService.ItemStorage.RemoveItem(_selectedItemId.Value);

            await _characterService.SaveCurrentCharacterAsync();
        }
        else if (_selectedCategory == ItemCategory.Material && _selectedMaterialIndex >= 0)
        {
            character.RemoveMaterial(_selectedMaterialIndex);
            await _characterService.SaveCurrentCharacterAsync();
        }

        ClearSelection();
        RefreshData();
        RefreshList();
        RefreshSummary();
        RefreshButtonStates();
    }

    private async Task EquipSelectedAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null || !_selectedItemId.HasValue) return;

        if (_equippedMainHand.HasValue)
        {
            _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new UnequipItemCommand(character.Id, EquipmentSlot.MainHand));
        }

        var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
            new EquipItemCommand(character.Id, _selectedItemId.Value, EquipmentSlot.MainHand));

        if (result.Success)
        {
            await _characterService.SaveCurrentCharacterAsync();
            RefreshData();
            RefreshList();
            RefreshSummary();
            RefreshButtonStates();
        }
    }

    private async Task UnequipSelectedAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null) return;

        var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
            new UnequipItemCommand(character.Id, EquipmentSlot.MainHand));

        if (result.Success)
        {
            await _characterService.SaveCurrentCharacterAsync();
            RefreshData();
            RefreshList();
            RefreshSummary();
            RefreshButtonStates();
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  HELPERS
    // ════════════════════════════════════════════════════════════════

    private string BuildItemDisplayName(ItemInstance item)
    {
        if (!string.IsNullOrEmpty(item.Name))
            return item.Name;

        if (_definitionStore != null &&
            item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
            _definitionStore.TryGetPart(rootPart.DefinitionId, out var rootDef))
        {
            if (!string.IsNullOrEmpty(rootPart.MaterialId.Value) &&
                _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
            {
                return $"{rootDef.DisplayName} ({matDef.DisplayName})";
            }
            return rootDef.DisplayName;
        }
        return $"Item {item.ItemId.Value.ToString()[..8]}...";
    }

    private string GetMaterialDisplayName(DefinitionId materialId)
    {
        if (_definitionStore != null && _definitionStore.TryGetMaterial(materialId, out var matDef))
            return matDef.DisplayName;
        return $"Material {materialId.Value[..Math.Min(8, materialId.Value.Length)]}...";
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
            style.Up = UIDrawableManager.GetNineSlice(_forgeAtlas, "NotClickedButton2", 20, 20, 15, 15);
            style.Over = UIDrawableManager.GetNineSlice(_forgeAtlas, "ButtonHover2", 20, 20, 15, 15);
            style.Down = UIDrawableManager.GetNineSlice(_forgeAtlas, "ClickedButton2", 20, 20, 15, 15);
        }

        return new AtlasTextButton(text, style, Color.Black, new Vector2(2f, 2f), enableChecked: false);
    }
}
