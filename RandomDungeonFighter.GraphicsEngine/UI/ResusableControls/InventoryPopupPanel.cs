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
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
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
    private readonly Func<IReadOnlyList<DroppedLimb>>? _getPickedUpLimbs;
    private readonly Func<IReadOnlyList<ItemInstance>>? _getWornItems;
    private readonly Func<ItemInstance, Task<bool>>? _dropItemAction;
    private readonly Func<MaterialSummary, Task<bool>>? _dropMaterialAction;
    private readonly Func<DroppedLimb, Task<bool>>? _dropBodyPartAction;
    private readonly Func<ItemInstance, Task<bool>>? _equipItemAction;
    private readonly Func<ItemInstance, Task<bool>>? _unequipItemAction;
    private readonly Func<ItemInstance, bool>? _isItemEquipped;

    // ── Layout constants ────────────────────────────────────────────
    private const float PopupWidthPct = 0.70f;
    private const float PopupHeightPct = 0.70f;
    private const float SummaryWidthPct = 0.32f;
    private const float ListWidthPct = 0.68f;
    private const float Pad = 16f;
    private const float SectionGap = 10f;
    private const float IconSize = 128f;
    private const float AttrIconSize = 14f;

    // ── UI roots ────────────────────────────────────────────────────
    private Table? _root;
    private Table? _popupPanel;

    // Filter
    private ItemCategory _activeFilter = ItemCategory.Material; // default to materials
    private AtlasTextButton? _filterMaterials;
    private AtlasTextButton? _filterItems;
    private AtlasTextButton? _filterBodyParts;
    private AtlasTextButton? _filterWorn;

    // Content panels
    private Table? _summaryPanel;
    private InventoryTableComponent<MaterialSummary>? _materialTable;
    private InventoryTableComponent<ItemInstance>? _itemTable;
    private InventoryTableComponent<ItemInstance>? _wornTable;
    private InventoryTableComponent<DroppedLimb>? _bodyPartTable;

    // Right column (list + buttons) outer container
    private Table? _rightColumn;
    private Table? _listOuter;
    private Table? _materialTableRoot;
    private Table? _itemTableRoot;
    private Table? _bodyPartTableRoot;
    private Table? _wornTableRoot;

    // Summary labels
    private Image? _previewImage;
    private Table? _iconArea;
    private FancyLabel? _summaryName;
    private FancyLabel? _summaryCategory;
    private FancyLabel? _summaryEquipped;
    private Table? _attrContainer;

    // Action buttons
    private AtlasTextButton? _btnDrop;
    private AtlasTextButton? _btnDropAll;
    private AtlasTextButton? _btnEquip;
    private AtlasTextButton? _btnUnequip;
    private AtlasTextButton? _btnInspect;

    // Item part inspect overlay (stacked above inventory panel)
    private Table? _inspectOverlayRoot;
    private Table? _inspectBodyTable;
    private AtlasTextButton? _btnInspectClose;

    // ── Selection state ─────────────────────────────────────────────
    private EntityId? _selectedItemId;
    private int _selectedMaterialIndex = -1;
    private int _selectedBodyPartIndex = -1;
    private ItemCategory? _selectedCategory;

    // Cached data
    private IReadOnlyList<ItemInstance> _cachedItems = Array.Empty<ItemInstance>();
    private IReadOnlyList<ItemInstance> _cachedWornItems = Array.Empty<ItemInstance>();
    private IReadOnlyList<MaterialSummary> _cachedMaterials = Array.Empty<MaterialSummary>();
    private IReadOnlyList<DroppedLimb> _cachedBodyParts = Array.Empty<DroppedLimb>();
    private EntityId? _equippedMainHand;

    // ── Colours ─────────────────────────────────────────────────────
    private static readonly Color GoldColor = new(255, 215, 0);
    private static readonly Color ActiveFilterBg = new(80, 70, 50);
    private static readonly Color EquippedColor = Color.LimeGreen;
    private static readonly Color DimText = new(160, 155, 140);
    private static readonly Color AttrLabelColor = new(180, 175, 160);
    private static readonly Color AttrValueColor = Color.White;
    private static readonly Color IconPlaceholderColor = new(60, 55, 45);

    // Item attributes shown when an Item is selected
    private static readonly (string Label, Color IconColor)[] ItemAttrDefs =
    {
        ("Damage Potential",    new Color(220, 80,  40)),
        ("Attack Speed",        new Color(200, 200, 60)),
        ("Assembly Quality",    new Color(160, 120, 200)),
        ("Material Quality",    new Color(80,  180, 180)),
        ("Durability",          new Color(180, 60,  60)),
        ("Weight",              new Color(140, 140, 140)),
    };

    // Material attributes shown when a Material is selected
    private static readonly (string Label, Color IconColor)[] MaterialAttrDefs =
    {
        ("Durability",           new Color(180, 60,  60)),
        ("Density",              new Color(120, 100, 70)),
        ("Structural Strength",  new Color(90,  140, 200)),
        ("Flexibility",          new Color(100, 200, 120)),
        ("Magical Affinity",     new Color(160, 80,  220)),
        ("Magical Conductivity", new Color(80,  160, 220)),
        ("Stability",            new Color(60,  200, 160)),
        ("Inherent Essence",     new Color(220, 180, 60)),
        ("Purity",               new Color(200, 200, 200)),
        ("Instability",          new Color(200, 60,  180)),
        ("Volume",               new Color(100, 160, 200)),
        ("Weight",               new Color(140, 140, 140)),
    };

    // Sprite cache for item part textures
    private readonly Dictionary<string, Texture2D> _spriteTextureCache = new();

    // Item renderer for full assembled weapon preview
    private ItemRenderer _itemRenderer;
    private Texture2D _cachedItemPreview;
    private EntityId? _cachedPreviewItemId;

    public bool IsVisible => _root?.IsVisible() ?? false;

    public InventoryPopupPanel(
        CharacterService characterService,
        IDefinitionStore? definitionStore,
        IDerivedStatsService? derivedStatsService,
        LabelStyle fontSmallStyle,
        LabelStyle fontMedStyle,
        SpriteAtlas? forgeAtlas,
        GameSkin skin,
        Func<IReadOnlyList<DroppedLimb>>? getPickedUpLimbs = null,
        Func<IReadOnlyList<ItemInstance>>? getWornItems = null,
        Func<ItemInstance, Task<bool>>? dropItemAction = null,
        Func<MaterialSummary, Task<bool>>? dropMaterialAction = null,
        Func<DroppedLimb, Task<bool>>? dropBodyPartAction = null,
        Func<ItemInstance, Task<bool>>? equipItemAction = null,
        Func<ItemInstance, Task<bool>>? unequipItemAction = null,
        Func<ItemInstance, bool>? isItemEquipped = null)
    {
        _characterService = characterService;
        _definitionStore = definitionStore;
        _derivedStatsService = derivedStatsService;
        _fontSmallStyle = fontSmallStyle;
        _fontMedStyle = fontMedStyle;
        _forgeAtlas = forgeAtlas;
        _skin = skin;
        _getPickedUpLimbs = getPickedUpLimbs;
        _getWornItems = getWornItems;
        _dropItemAction = dropItemAction;
        _dropMaterialAction = dropMaterialAction;
        _dropBodyPartAction = dropBodyPartAction;
        _equipItemAction = equipItemAction;
        _unequipItemAction = unequipItemAction;
        _isItemEquipped = isItemEquipped;
    }

    // ════════════════════════════════════════════════════════════════
    //  PUBLIC API
    // ════════════════════════════════════════════════════════════════

    public void AddToStage(Stage stage)
    {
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

        var stack = new Stack();
        stack.FillParent = true;

        var inventoryHost = new Table();
        inventoryHost.FillParent = true;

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

        inventoryHost.Add(_popupPanel).Center()
            .SetMinWidth(popupW).SetMinHeight(popupH)
            .SetMaxWidth(popupW).SetMaxHeight(popupH);

        stack.Add(inventoryHost);
        BuildInspectOverlay(stack, popupW, popupH);

        _root.Add(stack).Expand().Fill();
    }

    public void Show()
    {
        RefreshData();
        Refresh();
        _root?.SetVisible(true);
    }

    public void Hide()
    {
        CloseInspectPopup();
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

        // ── LEFT: Summary panel with plain border ──
        _summaryPanel = new Table();
        _summaryPanel.Top().Left();
        _summaryPanel.Pad(Pad).PadTop(Pad);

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

        var summaryScroll = new ScrollPane(_summaryPanel, _skin);
        summaryScroll.SetFadeScrollBars(true);
        summaryScroll.SetScrollingDisabled(true, false);

        // ── RIGHT: Filter row + Item list + Action buttons ──
        _rightColumn = new Table();
        _rightColumn.Top().Left();

        // Filter row at top of right column
        BuildFilterRow(_rightColumn);
        _rightColumn.Row().SetPadTop(SectionGap);

        // Material table
        var materialColumns = new ColumnDefinition<MaterialSummary>[]
        {
            new("Name",   120, s => GetMaterialDisplayName(s.MaterialId), s => (IComparable)GetMaterialDisplayName(s.MaterialId)),
            new("Volume", 72,  s => PhysicalQuantityFormatter.FormatVolumeM3(s.TotalVolume), s => (IComparable)s.TotalVolume),
            new("Weight", 72,  s => PhysicalQuantityFormatter.FormatMassKg(s.TotalMass),      s => (IComparable)s.TotalMass),
        };
        _materialTable = new InventoryTableComponent<MaterialSummary>(materialColumns, _skin);
        _materialTable.OnItemSelected += stack =>
        {
            CloseInspectPopup();
            var idx = -1;
            for (var i = 0; i < _cachedMaterials.Count; i++)
                if (ReferenceEquals(_cachedMaterials[i], stack) || _cachedMaterials[i] == stack) { idx = i; break; }
            _selectedMaterialIndex = idx;
            _selectedItemId = null;
            _selectedCategory = ItemCategory.Material;
            _itemTable?.ClearSelection();
            _wornTable?.ClearSelection();
            RefreshSummary();
            RefreshButtonStates();
        };

        // Item table
        var itemColumns = new ColumnDefinition<ItemInstance>[]
        {
            new("Name",   160, item => BuildItemRowDisplayName(item), item => (IComparable)BuildItemRowDisplayName(item)),
            new("Weight", 80,  item => GetItemWeightText(item),    null),
        };
        _itemTable = new InventoryTableComponent<ItemInstance>(itemColumns, _skin);
        _itemTable.OnItemSelected += item =>
        {
            CloseInspectPopup();
            _selectedItemId = item.ItemId;
            _selectedMaterialIndex = -1;
            _selectedBodyPartIndex = -1;
            _selectedCategory = ItemCategory.Item;
            _materialTable?.ClearSelection();
            _wornTable?.ClearSelection();
            _bodyPartTable?.ClearSelection();
            RefreshSummary();
            RefreshButtonStates();
        };

        _wornTable = new InventoryTableComponent<ItemInstance>(itemColumns, _skin);
        _wornTable.OnItemSelected += item =>
        {
            CloseInspectPopup();
            _selectedItemId = item.ItemId;
            _selectedMaterialIndex = -1;
            _selectedBodyPartIndex = -1;
            _selectedCategory = ItemCategory.Worn;
            _materialTable?.ClearSelection();
            _itemTable?.ClearSelection();
            _bodyPartTable?.ClearSelection();
            RefreshSummary();
            RefreshButtonStates();
        };

        // Body part table
        var bodyPartColumns = new ColumnDefinition<DroppedLimb>[]
        {
            new("Part Type", 160, limb => limb.PartType.ToString(), limb => (IComparable)limb.PartType.ToString()),
            new("Mass",      80,  limb => PhysicalQuantityFormatter.FormatMassKg(limb.Mass), limb => (IComparable)limb.Mass),
        };
        _bodyPartTable = new InventoryTableComponent<DroppedLimb>(bodyPartColumns, _skin);
        _bodyPartTable.OnItemSelected += limb =>
        {
            CloseInspectPopup();
            var idx = -1;
            for (var i = 0; i < _cachedBodyParts.Count; i++)
                if (ReferenceEquals(_cachedBodyParts[i], limb)) { idx = i; break; }
            _selectedBodyPartIndex = idx;
            _selectedItemId = null;
            _selectedMaterialIndex = -1;
            _selectedCategory = ItemCategory.BodyPart;
            _materialTable?.ClearSelection();
            _itemTable?.ClearSelection();
            _wornTable?.ClearSelection();
            RefreshSummary();
            RefreshButtonStates();
        };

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

        // Build both table UIs once so their _tableContainer is initialised.
        // We swap which one is visible in RefreshList via ClearChildren + re-add.
        _materialTableRoot = _materialTable.Build();
        _itemTableRoot     = _itemTable.Build();
        _bodyPartTableRoot = _bodyPartTable?.Build();
        _wornTableRoot = _wornTable.Build();

        // Start with material table visible
        listOuter.Add(_materialTableRoot).Expand().Fill().Top();
        _rightColumn.Add(listOuter).Expand().Fill().Top();

        _listOuter = listOuter;
        _rightColumn.Row().SetPadTop(SectionGap);

        // Action buttons below the list
        BuildActionButtons(_rightColumn);

        parent.Add(summaryScroll).SetMinWidth(summaryW).SetMaxWidth(summaryW).Expand().Fill().Top();
        parent.Add(_rightColumn).SetMinWidth(listW).Expand().Fill().Top().SetPadLeft(SectionGap);
    }

    private void BuildSummaryContent(Table panel)
    {
        // Preview image area with 9-slice border and 15% padding
        _iconArea = new Table();
        var iconBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (iconBorder != null)
        {
            iconBorder.MinWidth = 0;
            iconBorder.MinHeight = 0;
            _iconArea.SetBackground(iconBorder);
        }

        _previewImage = new Image((Nez.UI.IDrawable)null, Scaling.Fit);
        var imgPad = IconSize * 0.15f;
        _iconArea.Add(_previewImage).SetMinWidth(IconSize).SetMinHeight(IconSize)
            .SetMaxWidth(IconSize).SetMaxHeight(IconSize).Center().Expand()
            .Pad(imgPad);

        var totalIconSize = IconSize + (imgPad * 2) + 8;
        panel.Add(_iconArea).SetMinWidth(totalIconSize).SetMinHeight(totalIconSize)
            .SetMaxWidth(totalIconSize).SetMaxHeight(totalIconSize).Center();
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

        // Dynamic attribute container — rebuilt when selection changes
        _attrContainer = new Table();
        _attrContainer.Top().Left();
        panel.Add(_attrContainer).SetExpandX().SetFillX();
        panel.Row();
    }

    private void BuildFilterRow(Table parent)
    {
        var filterRow = new Table();
        filterRow.Left();

        _filterMaterials = MakeButton("Materials");
        _filterItems = MakeButton("Items");
        _filterBodyParts = MakeButton("Body Parts");
        _filterWorn = MakeButton("Worn");

        _filterMaterials.OnClicked += _ => SetFilter(ItemCategory.Material);
        _filterItems.OnClicked += _ => SetFilter(ItemCategory.Item);
        _filterBodyParts.OnClicked += _ => SetFilter(ItemCategory.BodyPart);
        _filterWorn.OnClicked += _ => SetFilter(ItemCategory.Worn);

        filterRow.Add(_filterMaterials).SetMinWidth(110).SetMinHeight(32).SetPadRight(6);
        filterRow.Add(_filterItems).SetMinWidth(90).SetMinHeight(32).SetPadRight(6);
        filterRow.Add(_filterBodyParts).SetMinWidth(110).SetMinHeight(32).SetPadRight(6);
        filterRow.Add(_filterWorn).SetMinWidth(90).SetMinHeight(32);

        parent.Add(filterRow).Left().SetExpandX();
    }

    private void BuildActionButtons(Table parent)
    {
        var row = new Table();
        row.Center();

        _btnDrop = MakeButton("Drop");
        _btnDropAll = MakeButton("Drop All");
        _btnEquip = MakeButton("Equip");
        _btnUnequip = MakeButton("Unequip");
        _btnInspect = MakeButton("Inspect");

        _btnDrop.OnClicked += async _ => await DropSelectedAsync();
        _btnDropAll.OnClicked += async _ => await DropAllInCategoryAsync();
        _btnEquip.OnClicked += async _ => await EquipSelectedAsync();
        _btnUnequip.OnClicked += async _ => await UnequipSelectedAsync();
        _btnInspect.OnClicked += _ => ShowInspectPopup();

        row.Add(_btnDrop).SetMinWidth(70).SetMinHeight(26).SetPadRight(8);
        row.Add(_btnDropAll).SetMinWidth(90).SetMinHeight(26).SetPadRight(8);
        row.Add(_btnEquip).SetMinWidth(70).SetMinHeight(26).SetPadRight(8);
        row.Add(_btnUnequip).SetMinWidth(70).SetMinHeight(26).SetPadRight(8);
        row.Add(_btnInspect).SetMinWidth(70).SetMinHeight(26);

        parent.Add(row).Center().SetExpandX();
    }

    private void BuildInspectOverlay(Stack stack, float popupW, float popupH)
    {
        var screenW = Screen.Width;
        var screenH = Screen.Height;

        _inspectOverlayRoot = new Table();
        _inspectOverlayRoot.SetFillParent(true);
        _inspectOverlayRoot.SetVisible(false);
        _inspectOverlayRoot.SetTouchable(Touchable.Disabled);
        _inspectOverlayRoot.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 150)));

        var inner = new Table();
        inner.Top().Left();
        inner.Pad(Pad);
        var innerBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
        if (innerBorder != null)
        {
            innerBorder.MinWidth = 0;
            innerBorder.MinHeight = 0;
            inner.SetBackground(innerBorder);
        }
        else
        {
            inner.SetBackground(new PrimitiveDrawable(new Color(30, 27, 22)));
        }

        var title = new FancyLabel("INSPECT ITEM PARTS", _skin);
        title.SetFontColor(GoldColor);
        inner.Add(title).Center().SetExpandX();
        inner.Row().SetPadTop(SectionGap);

        _inspectBodyTable = new Table();
        _inspectBodyTable.Top().Left();
        var scroll = new ScrollPane(_inspectBodyTable, _skin);
        scroll.SetFadeScrollBars(true);
        inner.Add(scroll).Expand().Fill()
            .SetMinHeight(Math.Min(screenH * 0.5f, 420f));
        inner.Row().SetPadTop(SectionGap);

        var footer = new Table();
        footer.Left();
        footer.Add().SetExpandX().SetFillX();
        _btnInspectClose = MakeButton("Close");
        _btnInspectClose.OnClicked += _ => CloseInspectPopup();
        footer.Add(_btnInspectClose).Right()
            .SetMinWidth(InventoryInspectLayout.CloseButtonMinWidth)
            .SetMinHeight(InventoryInspectLayout.CloseButtonMinHeight);
        inner.Add(footer).SetExpandX().SetFillX();

        var maxInnerW = Math.Min(screenW * 0.85f, popupW + 120f);
        var maxInnerH = Math.Min(screenH * 0.85f, popupH + 120f);
        _inspectOverlayRoot.Add(inner).Center()
            .SetMaxWidth(maxInnerW).SetMaxHeight(maxInnerH);

        stack.Add(_inspectOverlayRoot);
    }

    private void ShowInspectPopup()
    {
        if (_inspectOverlayRoot == null || _inspectBodyTable == null)
            return;

        var item = GetSelectedItemInstance();
        if (item == null)
            return;

        var sections = InventoryPartInspectFormatter.BuildSections(item, _definitionStore);
        PopulateInspectBody(sections);

        _inspectOverlayRoot.SetVisible(true);
        _inspectOverlayRoot.SetTouchable(Touchable.Enabled);
    }

    private void CloseInspectPopup()
    {
        _inspectOverlayRoot?.SetVisible(false);
        _inspectOverlayRoot?.SetTouchable(Touchable.Disabled);
    }

    private void PopulateInspectBody(IReadOnlyList<PartInspectSection> sections)
    {
        if (_inspectBodyTable == null)
            return;

        _inspectBodyTable.ClearChildren();
        foreach (var section in sections)
        {
            var head = new FancyLabel(section.Heading, _skin);
            head.SetFontColor(GoldColor);
            _inspectBodyTable.Add(head).Left().SetExpandX();
            _inspectBodyTable.Row().SetPadTop(4);

            foreach (var line in section.Lines)
            {
                var row = new Table();
                row.Left();
                var lbl = new FancyLabel(line.Label, _skin);
                lbl.SetFontColor(AttrLabelColor);
                row.Add(lbl).Left().SetExpandX().SetPadRight(8);
                var val = new FancyLabel(line.Value, _skin);
                val.SetFontColor(AttrValueColor);
                row.Add(val).Right();
                _inspectBodyTable.Add(row).SetExpandX().SetFillX();
                _inspectBodyTable.Row().SetPadTop(2);
            }

            _inspectBodyTable.Row().SetPadTop(12);
        }
    }

    private ItemInstance? GetSelectedItemInstance()
    {
        if (!_selectedItemId.HasValue)
            return null;
        if (_selectedCategory != ItemCategory.Item && _selectedCategory != ItemCategory.Worn)
            return null;

        var source = _selectedCategory == ItemCategory.Worn ? _cachedWornItems : _cachedItems;
        return source.FirstOrDefault(i => i.ItemId == _selectedItemId.Value);
    }

    /// <summary>Used by UI and unit tests for Inspect button enable rules.</summary>
    internal static bool IsInspectButtonEnabled(ItemCategory? selectedCategory, EntityId? selectedItemId) =>
        (selectedCategory == ItemCategory.Item || selectedCategory == ItemCategory.Worn) &&
        selectedItemId.HasValue;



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
        StyleFilterButton(_filterBodyParts, _activeFilter == ItemCategory.BodyPart);
        StyleFilterButton(_filterWorn, _activeFilter == ItemCategory.Worn);
    }

    private void StyleFilterButton(AtlasTextButton? btn, bool active)
    {
        if (btn == null) return;
        var style = btn.GetStyle();
        var hoverBg = UIDrawableManager.GetNineSlice(_forgeAtlas, "ButtonHover2", 20, 20, 15, 15);
        style.Over = hoverBg;

        if (active)
        {
            var activeBg = new PrimitiveDrawable(ActiveFilterBg);
            activeBg.MinWidth = 0;
            activeBg.MinHeight = 0;
            style.Up = activeBg;
        }
        else
        {
            style.Up = UIDrawableManager.GetNineSlice(_forgeAtlas, "NotClickedButton2", 20, 20, 15, 15);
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
            _cachedWornItems = Array.Empty<ItemInstance>();
            _cachedMaterials = Array.Empty<MaterialSummary>();
            _cachedBodyParts = Array.Empty<DroppedLimb>();
            _equippedMainHand = null;
            return;
        }

        _cachedItems = _characterService.GetInventoryItems(character);
        _cachedWornItems = _getWornItems?.Invoke() ?? Array.Empty<ItemInstance>();
        _cachedMaterials = character.GetMaterialSummaries();
        _cachedBodyParts = _getPickedUpLimbs?.Invoke() ?? Array.Empty<DroppedLimb>();
        _equippedMainHand = character.MainHandItemId;
    }

    // ════════════════════════════════════════════════════════════════
    //  LIST
    // ════════════════════════════════════════════════════════════════

    private void RefreshList()
    {
        if (_materialTable == null || _itemTable == null || _listOuter == null) return;
        if (_materialTableRoot == null || _itemTableRoot == null) return;

        _listOuter.ClearChildren();
        if (_activeFilter == ItemCategory.Material)
        {
            _materialTable.SetItems(_cachedMaterials);
            _listOuter.Add(_materialTableRoot).Expand().Fill().Top();
        }
        else if (_activeFilter == ItemCategory.BodyPart)
        {
            _bodyPartTable?.SetItems(_cachedBodyParts);
            if (_bodyPartTableRoot != null)
                _listOuter.Add(_bodyPartTableRoot).Expand().Fill().Top();
        }
        else if (_activeFilter == ItemCategory.Worn)
        {
            _wornTable?.SetItems(_cachedWornItems);
            if (_wornTableRoot != null)
                _listOuter.Add(_wornTableRoot).Expand().Fill().Top();
        }
        else
        {
            _itemTable.SetItems(_cachedItems);
            _listOuter.Add(_itemTableRoot).Expand().Fill().Top();
        }
    }

    private string GetItemWeightText(ItemInstance item)
    {
        if (_derivedStatsService == null || _definitionStore == null) return "N/A";
        var character = _characterService.GetCurrentCharacter();
        var stats = _derivedStatsService.ComputeItem(item, character, _definitionStore);
        return stats != null ? PhysicalQuantityFormatter.FormatMassKg(stats.TotalMass) : "N/A";
    }

    // ════════════════════════════════════════════════════════════════
    //  SELECTION
    // ════════════════════════════════════════════════════════════════

    private void ClearSelection()
    {
        CloseInspectPopup();
        _selectedItemId = null;
        _selectedMaterialIndex = -1;
        _selectedBodyPartIndex = -1;
        _selectedCategory = null;
        _materialTable?.ClearSelection();
        _itemTable?.ClearSelection();
        _wornTable?.ClearSelection();
        _bodyPartTable?.ClearSelection();
    }

    // ════════════════════════════════════════════════════════════════
    //  SUMMARY PANEL
    // ════════════════════════════════════════════════════════════════

    private void RefreshSummary()
    {
        if ((_selectedCategory == ItemCategory.Item || _selectedCategory == ItemCategory.Worn) && _selectedItemId.HasValue)
            RefreshItemSummary();
        else if (_selectedCategory == ItemCategory.Material && _selectedMaterialIndex >= 0)
            RefreshMaterialSummary();
        else if (_selectedCategory == ItemCategory.BodyPart && _selectedBodyPartIndex >= 0)
            RefreshBodyPartSummary();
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

        // Hide all attribute rows when nothing is selected
        _attrContainer?.ClearChildren();
    }

    private void RefreshItemSummary()
    {
        var source = _selectedCategory == ItemCategory.Worn ? _cachedWornItems : _cachedItems;
        var item = source.FirstOrDefault(i => i.ItemId == _selectedItemId!.Value);
        if (item == null) { ResetSummary(); return; }

        var isEquipped = IsItemEquipped(item);

        _summaryName?.SetText(BuildItemRowDisplayName(item));
        _summaryName?.SetFontColor(Color.White);
        _summaryCategory?.SetText(_selectedCategory == ItemCategory.Worn ? "Worn Item" : "Item");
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
            stats = _derivedStatsService.ComputeItem(item, character, _definitionStore);
        }

        var durability = item.Parts.TryGetValue(item.RootPartId, out var rp) ? rp.Durability.Current01 : 0.0;
        var aq = item.Parts.TryGetValue(item.RootPartId, out var aqPart) ? aqPart.AQ : 0;
        var mq = item.Parts.TryGetValue(item.RootPartId, out var mqPart) ? mqPart.MQ : 0;

        var values = new List<string>
        {
            stats != null ? $"{stats.DamagePotential:F1}" : "N/A",
            stats != null ? $"{stats.AttackSpeedFactor:F2}" : "N/A",
            $"{aq}",
            $"{mq}",
            $"{durability:P0}",
            stats != null ? PhysicalQuantityFormatter.FormatMassKg(stats.TotalMass) : "N/A",
        };

        var attrDefs = new List<(string Label, Color IconColor)>(ItemAttrDefs);
        if (IsContainerItem(item))
        {
            var (used, max) = ContainerLocationFormatter.GetContainerCapacity(
                item, _characterService.ItemStorage);
            var remaining = Math.Max(0, max - used);
            attrDefs.Add(("Capacity", new Color(100, 160, 200)));
            values.Add($"{PhysicalQuantityFormatter.FormatVolumeLitres(remaining)} / {PhysicalQuantityFormatter.FormatVolumeLitres(max)}");
        }

        BuildAttrRows(attrDefs.ToArray(), values.ToArray());
    }

    private bool IsContainerItem(ItemInstance item)
    {
        foreach (var part in item.Parts.Values)
        {
            if (part.Compartment is not null)
                return true;
        }

        return false;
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

        var values = new[]
        {
            matDef != null ? $"{matDef.BaseProps.Durability:F1}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.Density:F1}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.StructuralStrength:F1}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.Flexibility:F1}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.MagicalAffinity:F2}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.MagicalConductivity:F2}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.Stability:F1}" : "N/A",
            matDef != null ? $"{matDef.BaseProps.InherentEssence:F1}" : "N/A",
            $"{stack.AveragePurity:P0}",
            "N/A",
            PhysicalQuantityFormatter.FormatVolumeM3(stack.TotalVolume),
            PhysicalQuantityFormatter.FormatMassKg(stack.TotalMass),
        };

        BuildAttrRows(MaterialAttrDefs, values);
    }

    private void RefreshBodyPartSummary()
    {
        if (_selectedBodyPartIndex < 0 || _selectedBodyPartIndex >= _cachedBodyParts.Count)
        {
            ResetSummary();
            return;
        }

        var limb = _cachedBodyParts[_selectedBodyPartIndex];

        _summaryName?.SetText(limb.PartType.ToString());
        _summaryName?.SetFontColor(Color.White);
        _summaryCategory?.SetText("Severed Body Part");
        _summaryCategory?.SetFontColor(DimText);
        _summaryEquipped?.SetText("Not Equippable");
        _summaryEquipped?.SetFontColor(DimText);

        if (limb.Texture is not null)
            _previewImage?.SetDrawable(new SpriteDrawable(limb.Texture));
        else
            _previewImage?.SetDrawable(null);

        _attrContainer?.ClearChildren();
        var row = new Table();
        row.Left();
        var iconSquare = new Table();
        iconSquare.SetBackground(new PrimitiveDrawable(new Color(180, 60, 60)));
        row.Add(iconSquare).SetMinWidth(AttrIconSize).SetMinHeight(AttrIconSize)
            .SetMaxWidth(AttrIconSize).SetMaxHeight(AttrIconSize).SetPadRight(6);
        var lbl = new FancyLabel("Mass", _skin);
        lbl.SetFontColor(AttrLabelColor);
        row.Add(lbl).Left().SetExpandX();
        var val = new FancyLabel(PhysicalQuantityFormatter.FormatMassKg(limb.Mass), _skin);
        val.SetFontColor(AttrValueColor);
        row.Add(val).Right().SetPadRight(Pad);
        _attrContainer?.Add(row).SetExpandX().SetFillX().SetPadRight(Pad / 2);
    }

    private void BuildAttrRows((string Label, Color IconColor)[] attrDefs, string[] values)
    {
        if (_attrContainer == null) return;
        _attrContainer.ClearChildren();

        for (var i = 0; i < attrDefs.Length; i++)
        {
            var (attrLabel, iconColor) = attrDefs[i];

            var row = new Table();
            row.Left();

            var iconSquare = new Table();
            iconSquare.SetBackground(new PrimitiveDrawable(iconColor));
            row.Add(iconSquare).SetMinWidth(AttrIconSize).SetMinHeight(AttrIconSize)
                .SetMaxWidth(AttrIconSize).SetMaxHeight(AttrIconSize).SetPadRight(6);

            var lbl = new FancyLabel(attrLabel, _skin);
            lbl.SetFontColor(AttrLabelColor);
            row.Add(lbl).Left().SetExpandX();

            var val = new FancyLabel(i < values.Length ? values[i] : "N/A", _skin);
            val.SetFontColor(AttrValueColor);
            row.Add(val).Right().SetPadRight(Pad);

            _attrContainer.Add(row).SetExpandX().SetFillX().SetPadRight(Pad / 2);
            _attrContainer.Row().SetPadTop(3);
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  PREVIEW IMAGES
    // ════════════════════════════════════════════════════════════════

    private void SetItemPreviewImage(ItemInstance item)
    {
        if (_previewImage == null || _definitionStore == null) return;

        // Re-use cached preview if same item
        if (_cachedPreviewItemId.HasValue && _cachedPreviewItemId.Value == item.ItemId && _cachedItemPreview != null)
        {
            _previewImage.SetDrawable(new SpriteDrawable(_cachedItemPreview));
            return;
        }

        // Key items: load Key1/Key2/Key3 image from the KeyGraphic tag
        var keyGraphicTag = item.Tags.FirstOrDefault(t => t.StartsWith("KeyGraphic:", StringComparison.OrdinalIgnoreCase));
        if (keyGraphicTag is not null || item.Tags.Contains("key") || item.Tags.Contains("Key"))
        {
            var graphicIndex = 0;
            if (keyGraphicTag is not null)
            {
                var parts = keyGraphicTag.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out var idx))
                    graphicIndex = idx;
            }
            var keyTex = LoadSpriteTexture($"Images/Dungeon/Items/Keys/Key{graphicIndex + 1}");
            if (keyTex is not null)
            {
                _cachedItemPreview?.Dispose();
                _cachedItemPreview = keyTex;
                _cachedPreviewItemId = item.ItemId;
                _previewImage.SetDrawable(new SpriteDrawable(keyTex));
                return;
            }
        }

        // Render the full assembled weapon into a texture
        _itemRenderer ??= new ItemRenderer(_definitionStore);
        var rt = _itemRenderer.RenderItem(item, (int)IconSize * 2, (int)IconSize * 2);
        if (rt != null)
        {
            _cachedItemPreview?.Dispose();
            _cachedItemPreview = rt;
            _cachedPreviewItemId = item.ItemId;
            _previewImage.SetDrawable(new SpriteDrawable(rt));
            return;
        }

        // Fallback: root part sprite only
        if (item.Parts.TryGetValue(item.RootPartId, out var rootPart) &&
            _definitionStore.TryGetPart(rootPart.DefinitionId, out var partDef) &&
            partDef.DefaultSprite != null &&
            !string.IsNullOrEmpty(partDef.DefaultSprite.AssetPath))
        {
            var texture = LoadSpriteTexture(partDef.DefaultSprite.AssetPath);
            if (texture != null)
            {
                _previewImage.SetDrawable(new SpriteDrawable(texture));
                return;
            }
        }

        _previewImage.SetDrawable(null);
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
                return;
            }
        }

        _previewImage.SetDrawable(null);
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
        var isItem = _selectedCategory == ItemCategory.Item || _selectedCategory == ItemCategory.Worn;
        var isWornCategory = _selectedCategory == ItemCategory.Worn;

        var isEquipped = false;
        if (isItem && _selectedItemId.HasValue)
        {
            var selected = (_selectedCategory == ItemCategory.Worn ? _cachedWornItems : _cachedItems)
                .FirstOrDefault(i => i.ItemId == _selectedItemId.Value);
            if (selected is not null)
                isEquipped = IsItemEquipped(selected);
        }

        _btnDrop?.SetDisabled(!hasSelection);
        _btnDropAll?.SetDisabled(!HasAnyItemsInActiveFilter());
        _btnEquip?.SetDisabled(!isItem || !hasSelection || isEquipped || isWornCategory);
        _btnUnequip?.SetDisabled(!isItem || !hasSelection || !isEquipped);
        _btnInspect?.SetDisabled(!IsInspectButtonEnabled(_selectedCategory, _selectedItemId));
    }

    private async Task DropSelectedAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null) return;

        if ((_selectedCategory == ItemCategory.Item || _selectedCategory == ItemCategory.Worn) && _selectedItemId.HasValue)
        {
            var source = _selectedCategory == ItemCategory.Worn ? _cachedWornItems : _cachedItems;
            var selectedItem = source.FirstOrDefault(i => i.ItemId == _selectedItemId.Value);
            if (selectedItem is not null && _dropItemAction is not null)
            {
                await _dropItemAction(selectedItem);
            }
            else
            {
                var isEquipped = _equippedMainHand.HasValue && _equippedMainHand.Value == _selectedItemId.Value;
                if (isEquipped)
                {
                    _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                        new UnequipItemCommand(character.Id, ItemId: _selectedItemId));
                }

                _characterService.Dispatcher.Dispatch<InventoryCommandResult>(
                    new RemoveItemFromContainerCommand(character.Id, _selectedItemId.Value));

                _characterService.ItemStorage.RemoveItem(_selectedItemId.Value);
            }
            await _characterService.SaveCurrentCharacterAsync();
        }
        else if (_selectedCategory == ItemCategory.Material && _selectedMaterialIndex >= 0)
        {
            if (_selectedMaterialIndex < _cachedMaterials.Count)
            {
                var summary = _cachedMaterials[_selectedMaterialIndex];
                if (_dropMaterialAction is not null)
                {
                    await _dropMaterialAction(summary);
                }
                else
                {
                    foreach (var chunk in character.GetChunksByMaterial(summary.MaterialId))
                        character.RemoveResourceChunk(chunk.Id);
                }
            }
            await _characterService.SaveCurrentCharacterAsync();
        }
        else if (_selectedCategory == ItemCategory.BodyPart && _selectedBodyPartIndex >= 0 && _selectedBodyPartIndex < _cachedBodyParts.Count)
        {
            if (_dropBodyPartAction is not null)
            {
                await _dropBodyPartAction(_cachedBodyParts[_selectedBodyPartIndex]);
                await _characterService.SaveCurrentCharacterAsync();
            }
        }

        ClearSelection();
        RefreshData();
        RefreshList();
        RefreshSummary();
        RefreshButtonStates();
    }

    private async Task DropAllInCategoryAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null)
            return;

        if (_activeFilter == ItemCategory.Item || _activeFilter == ItemCategory.Worn)
        {
            var source = _activeFilter == ItemCategory.Worn ? _cachedWornItems : _cachedItems;
            var toDrop = source.ToList();
            foreach (var item in toDrop)
            {
                if (_dropItemAction is not null)
                {
                    await _dropItemAction(item);
                    continue;
                }

                if (_equippedMainHand.HasValue && _equippedMainHand.Value == item.ItemId)
                {
                    _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                        new UnequipItemCommand(character.Id, ItemId: item.ItemId));
                }

                _characterService.Dispatcher.Dispatch<InventoryCommandResult>(
                    new RemoveItemFromContainerCommand(character.Id, item.ItemId));
                _characterService.ItemStorage.RemoveItem(item.ItemId);
            }

            await _characterService.SaveCurrentCharacterAsync();
        }
        else if (_activeFilter == ItemCategory.Material)
        {
            var materials = _cachedMaterials.ToList();
            foreach (var summary in materials)
            {
                if (_dropMaterialAction is not null)
                {
                    await _dropMaterialAction(summary);
                    continue;
                }

                foreach (var chunk in character.GetChunksByMaterial(summary.MaterialId).ToList())
                    character.RemoveResourceChunk(chunk.Id);
            }

            await _characterService.SaveCurrentCharacterAsync();
        }
        else if (_activeFilter == ItemCategory.BodyPart)
        {
            if (_dropBodyPartAction is not null)
            {
                var bodyParts = _cachedBodyParts.ToList();
                foreach (var bodyPart in bodyParts)
                    await _dropBodyPartAction(bodyPart);
                await _characterService.SaveCurrentCharacterAsync();
            }
        }

        ClearSelection();
        RefreshData();
        RefreshList();
        RefreshSummary();
        RefreshButtonStates();
    }

    private bool HasAnyItemsInActiveFilter()
    {
        return _activeFilter switch
        {
            ItemCategory.Item => _cachedItems.Count > 0,
            ItemCategory.Worn => _cachedWornItems.Count > 0,
            ItemCategory.Material => _cachedMaterials.Count > 0,
            ItemCategory.BodyPart => _cachedBodyParts.Count > 0,
            _ => false
        };
    }

    private async Task EquipSelectedAsync()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null || !_selectedItemId.HasValue) return;

        var selected = _cachedItems.FirstOrDefault(i => i.ItemId == _selectedItemId.Value)
            ?? _cachedWornItems.FirstOrDefault(i => i.ItemId == _selectedItemId.Value);
        var success = false;
        if (selected is not null && _equipItemAction is not null)
        {
            success = await _equipItemAction(selected);
        }
        else
        {
            var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new EquipItemCommand(character.Id, _selectedItemId.Value));
            success = result.Success;
        }

        if (success)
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

        var selected = _cachedItems.FirstOrDefault(i => i.ItemId == _selectedItemId)
            ?? _cachedWornItems.FirstOrDefault(i => i.ItemId == _selectedItemId);
        var success = false;
        if (selected is not null && _unequipItemAction is not null)
        {
            success = await _unequipItemAction(selected);
        }
        else
        {
            var result = _characterService.Dispatcher.Dispatch<EquipmentCommandResult>(
                new UnequipItemCommand(character.Id));
            success = result.Success;
        }

        if (success)
        {
            await _characterService.SaveCurrentCharacterAsync();
            RefreshData();
            RefreshList();
            RefreshSummary();
            RefreshButtonStates();
        }
    }

    private bool IsItemEquipped(ItemInstance item)
    {
        if (_isItemEquipped is not null)
            return _isItemEquipped(item);
        var character = _characterService.GetCurrentCharacter();
        return character is not null &&
               ItemEquipmentLocationFormatter.FormatLocations(character, item.ItemId) is not null;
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

    private string BuildItemRowDisplayName(ItemInstance item)
    {
        var baseName = BuildItemDisplayName(item);
        if (IsItemEquipped(item))
        {
            var character = _characterService.GetCurrentCharacter();
            if (character is not null)
            {
                var locations = ItemEquipmentLocationFormatter.FormatLocations(character, item.ItemId);
                if (!string.IsNullOrEmpty(locations))
                    return $"{baseName} ({locations})";
            }

            return baseName;
        }

        var containerLabel = ResolveContainerLocationLabel(item);
        return string.IsNullOrEmpty(containerLabel) ? baseName : $"{baseName} ({containerLabel})";
    }

    private string? ResolveContainerLocationLabel(ItemInstance item)
    {
        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return null;

        return ContainerLocationFormatter.FormatContainerLocation(
            character,
            item.ItemId,
            _characterService.ItemStorage,
            _definitionStore);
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

/// <summary>Layout constants for the inventory item inspect overlay.</summary>
internal static class InventoryInspectLayout
{
    internal const float CloseButtonMinWidth = 100f;
    internal const float CloseButtonMinHeight = 150f;
}

internal sealed record PartInspectLine(string Label, string Value);

internal sealed record PartInspectSection(string Heading, IReadOnlyList<PartInspectLine> Lines);

/// <summary>
/// Builds structured inspect text for an <see cref="ItemInstance"/> from definitions and part instances.
/// </summary>
internal static class InventoryPartInspectFormatter
{
    internal static IReadOnlyList<PartInspectSection> BuildSections(ItemInstance item, IDefinitionStore? store)
    {
        if (item.Parts.Count == 0)
        {
            return new[]
            {
                new PartInspectSection(
                    "Item",
                    new[] { new PartInspectLine("Parts", "None") })
            };
        }

        var sections = new List<PartInspectSection>();
        foreach (var kvp in item.Parts.OrderBy(p => p.Key.Value.ToString(), StringComparer.Ordinal))
        {
            var part = kvp.Value;
            sections.Add(BuildPartSection(part, store));
        }

        return sections;
    }

    private static PartInspectSection BuildPartSection(ItemPartComponent part, IDefinitionStore? store)
    {
        string partName;
        string categoryText;
        string effectsText;

        if (store != null && store.TryGetPart(part.DefinitionId, out var partDef))
        {
            partName = string.IsNullOrWhiteSpace(partDef.DisplayName) ? part.DefinitionId.Value : partDef.DisplayName;
            categoryText = partDef.Category.ToString();
            effectsText = FormatEffects(partDef, store);
        }
        else
        {
            partName = string.IsNullOrWhiteSpace(part.DefinitionId.Value) ? "N/A" : part.DefinitionId.Value;
            categoryText = "N/A";
            effectsText = store == null ? "N/A" : "None";
        }

        var materialName = ResolveMaterialDisplayName(store, part.MaterialId);

        var lines = new List<PartInspectLine>
        {
            new("Material", materialName),
            new("AQ", $"{part.AQ}"),
            new("MQ", $"{part.MQ}"),
            new("Durability", $"{part.Durability.Current01:P0}"),
            new("Mass", PhysicalQuantityFormatter.FormatMassKg(part.Mass)),
            new("Dimensions (m)", $"{part.Width:F3} x {part.Height:F3} x {part.Depth:F3}"),
            new("Part category", categoryText),
            new("Effects", effectsText),
            new("Instability", $"{part.Instability.Current}")
        };

        return new PartInspectSection(partName, lines);
    }

    private static string ResolveMaterialDisplayName(IDefinitionStore? store, DefinitionId materialId)
    {
        if (store == null)
            return "N/A";

        if (store.TryGetMaterial(materialId, out var mat) && !string.IsNullOrWhiteSpace(mat.DisplayName))
            return mat.DisplayName;

        return string.IsNullOrWhiteSpace(materialId.Value) ? "N/A" : materialId.Value;
    }

    private static string FormatEffects(PartDef partDef, IDefinitionStore store)
    {
        if (partDef.Effects == null || partDef.Effects.Count == 0)
            return "None";

        var parts = new List<string>();
        foreach (var binding in partDef.Effects)
        {
            if (store.TryGetEffect(binding.EffectDefId, out var effect) &&
                !string.IsNullOrWhiteSpace(effect.DisplayName))
                parts.Add(effect.DisplayName);
            else
                parts.Add(binding.EffectDefId.Value);
        }

        return parts.Count == 0 ? "None" : string.Join(", ", parts);
    }
}
