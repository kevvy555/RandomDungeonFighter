using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls
{
    /// <summary>
    /// Reusable scrollable table component with configurable typed columns, sortable headers,
    /// sprite-based row selection highlight, and an optional name filter.
    /// <para>
    /// Usage:
    /// <code>
    /// var cols = new[] { new ColumnDefinition&lt;MaterialStack&gt;("Name", 150, s => s.MaterialId.Value) };
    /// var table = new InventoryTableComponent&lt;MaterialStack&gt;(cols, skin);
    /// table.OnItemSelected += stack => HandleSelection(stack);
    /// table.SetItems(myMaterials);
    /// parent.Add(table.Build()).Expand().Fill();
    /// </code>
    /// </para>
    /// </summary>
    /// <typeparam name="TRow">The data type each row represents.</typeparam>
    public class InventoryTableComponent<TRow>
    {
        // ── Columns ──────────────────────────────────────────────────────────
        private readonly IReadOnlyList<ColumnDefinition<TRow>> _columns;

        // ── UI nodes ─────────────────────────────────────────────────────────
        private Table _mainContainer;
        private Table _tableContainer;
        private Table _headerRow;
        private ScrollPane _scrollPane;
        private TextField? _nameFilter;

        // ── Data ──────────────────────────────────────────────────────────────
        private List<TRow> _allItems = new();
        private List<TRow> _filteredItems = new();
        private TRow? _selectedItem;
        private readonly Dictionary<TRow, Table> _rowMap = new Dictionary<TRow, Table>();

        // ── Sort state ────────────────────────────────────────────────────────
        private int _sortColumnIndex = -1;
        private bool _sortAscending = true;

        // ── Skin / drawables ──────────────────────────────────────────────────
        private readonly GameSkin _skin;
        private SpriteDrawable? _rowBackground;
        private NinePatchDrawable? _headerBackground;

        // ── Optional filter predicate ─────────────────────────────────────────
        /// <summary>
        /// When provided, a search TextField is shown above the table and this predicate
        /// is called with (item, filterText) — return true to include the row.
        /// </summary>
        private readonly Func<TRow, string, bool>? _filterPredicate;

        // ── Public events ─────────────────────────────────────────────────────
        /// <summary>Raised when the user clicks a row.</summary>
        public event Action<TRow>? OnItemSelected;

        // ── Constructor ───────────────────────────────────────────────────────

        /// <summary>
        /// Creates a new generic inventory table.
        /// </summary>
        /// <param name="columns">Ordered column definitions.</param>
        /// <param name="skin">GameSkin used for labels, buttons, and scroll pane.</param>
        /// <param name="filterPredicate">
        /// Optional. When provided, a search TextField is rendered above the table.
        /// Receives (item, filterText); return true to include the row.
        /// </param>
        public InventoryTableComponent(
            IReadOnlyList<ColumnDefinition<TRow>> columns,
            GameSkin skin,
            Func<TRow, string, bool>? filterPredicate = null)
        {
            _columns = columns ?? throw new ArgumentNullException(nameof(columns));
            _skin = skin ?? throw new ArgumentNullException(nameof(skin));
            _filterPredicate = filterPredicate;
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>Builds and returns the root UI element. Call once; add the result to your layout.</summary>
        public Table Build()
        {
            _rowBackground = UIDrawableManager.GetSpriteDrawable(
                "Content/Images/UI/ForgeAtlas.atlas", "SelectionRowBarNoBorder");
            _headerBackground = UIDrawableManager.GetNineSlice(
                "Content/Images/UI/ForgeAtlas.atlas", "SelectionRowBar84px", 3, 3, 3, 3);

            _mainContainer = new Table();
            _mainContainer.Top().Left();

            if (_filterPredicate != null)
            {
                var filterPanel = BuildFilterPanel();
                _mainContainer.Add(filterPanel).Fill().SetExpandX().SetMinHeight(40);
                _mainContainer.Row();
            }

            _tableContainer = new Table();
            _tableContainer.Top().Left();

            BuildHeaders();
            _tableContainer.Add(_headerRow).Fill().SetExpandX();
            _tableContainer.Row();

            var headerSep = new Table();
            headerSep.SetBackground(new PrimitiveDrawable(Color.Black));
            _tableContainer.Add(headerSep).Fill().SetExpandX();
            _tableContainer.Row().SetMinHeight(2);

            _scrollPane = new ScrollPane(_tableContainer, _skin);
            _scrollPane.SetScrollingDisabled(true, false);
            _scrollPane.SetFadeScrollBars(false);

            _mainContainer.Add(_scrollPane).Expand().Fill().Top();

            return _mainContainer;
        }

        /// <summary>Replaces the data set and rebuilds rows.</summary>
        public void SetItems(IEnumerable<TRow> items)
        {
            _allItems = new List<TRow>(items ?? Enumerable.Empty<TRow>());
            ApplyFilterAndSort();
        }

        /// <summary>Clears all data and the current selection.</summary>
        public void Clear()
        {
            _allItems.Clear();
            _filteredItems.Clear();
            _selectedItem = default;
            _rowMap.Clear();
            RebuildRows();
        }

        /// <summary>Returns the currently selected item, or default if nothing selected.</summary>
        public TRow? GetSelectedItem() => _selectedItem;

        /// <summary>Programmatically selects a row by item reference, highlighting it.</summary>
        public void SelectItem(TRow item)
        {
            DeselectCurrent();
            _selectedItem = item;
            if (_rowMap.TryGetValue(item, out var row))
                row.SetBackground(_rowBackground);
        }

        /// <summary>Clears the current selection highlight without raising the event.</summary>
        public void ClearSelection()
        {
            DeselectCurrent();
            _selectedItem = default;
        }

        // ── Private: filter & sort ────────────────────────────────────────────

        private void ApplyFilterAndSort()
        {
            var text = _nameFilter?.GetText() ?? "";

            _filteredItems = _filterPredicate != null
                ? _allItems.Where(item => _filterPredicate(item, text)).ToList()
                : new List<TRow>(_allItems);

            if (_sortColumnIndex >= 0 && _sortColumnIndex < _columns.Count)
            {
                var col = _columns[_sortColumnIndex];
                if (col.GetSortKey != null)
                {
                    _filteredItems = _sortAscending
                        ? _filteredItems.OrderBy(col.GetSortKey).ToList()
                        : _filteredItems.OrderByDescending(col.GetSortKey).ToList();
                }
            }

            RebuildRows();
        }

        private void SetSortColumn(int colIndex)
        {
            if (_sortColumnIndex == colIndex)
                _sortAscending = !_sortAscending;
            else
            {
                _sortColumnIndex = colIndex;
                _sortAscending = true;
            }
            ApplyFilterAndSort();
        }

        // ── Private: UI builders ──────────────────────────────────────────────

        private Table BuildFilterPanel()
        {
            var panel = new Table();
            panel.Left();
            panel.Pad(5, 10, 5, 10);

            var nameLabel = new FancyLabel("Filter:", _skin);
            panel.Add(nameLabel).Left();

            _nameFilter = new TextField("", _skin);
            _nameFilter.SetMessageText("Search...");
            _nameFilter.SetAlignment(Align.Center);
            _nameFilter.OnTextChanged += (_, _) => ApplyFilterAndSort();

            var style = _skin.Get<TextFieldStyle>().Clone();
            var filterBg = UIDrawableManager.GetNineSlice(
                "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            if (filterBg != null)
            {
                filterBg.MinHeight = 30;
                filterBg.MinWidth = 100;
                filterBg.TopHeight = 0;
                filterBg.BottomHeight = 0;
                style.Background = filterBg;
                style.FocusedBackground = filterBg;
            }
            _nameFilter.SetStyle(style);

            panel.Add(_nameFilter).SetMinWidth(140).SetPadLeft(10);
            return panel;
        }

        private void BuildHeaders()
        {
            _headerRow = new Table();
            _headerRow.SetHeight(15);
            if (_headerBackground != null)
                _headerRow.SetBackground(_headerBackground);

            bool first = true;
            for (var i = 0; i < _columns.Count; i++)
            {
                if (!first) AddVerticalSeparatorToTable(_headerRow);

                var col = _columns[i];
                var colIndex = i;

                if (col.GetSortKey != null)
                {
                    var btn = new AtlasTextButton(col.Label, _skin);
                    btn.SetBackgroundTransparent();
                    btn.OnClicked += _ => SetSortColumn(colIndex);

                    var cell = new Table();
                    cell.Add(btn).Expand().Fill();
                    var headerCell = _headerRow.Add(cell).SetMinWidth(col.MinWidth).Expand().Fill().SetMinHeight(15);
                    if (first) headerCell.SetPadLeft(6);
                }
                else
                {
                    var lbl = new FancyLabel(col.Label, _skin);
                    lbl.SetFontColor(new Color(220, 210, 180));
                    var cell = new Table();
                    cell.Add(lbl).Expand().Fill();
                    var headerCell = _headerRow.Add(cell).SetMinWidth(col.MinWidth).Expand().Fill().SetMinHeight(15);
                    if (first) headerCell.SetPadLeft(6);
                }

                first = false;
            }
        }

        private void RebuildRows()
        {
            if (_tableContainer == null) return;

            _tableContainer.ClearChildren();
            _rowMap.Clear();

            BuildHeaders();
            _tableContainer.Add(_headerRow).Fill().SetExpandX();
            _tableContainer.Row();

            var headerSep = new Table();
            headerSep.SetBackground(new PrimitiveDrawable(Color.Black));
            _tableContainer.Add(headerSep).Fill().SetExpandX();
            _tableContainer.Row().SetMinHeight(2);

            foreach (var item in _filteredItems)
            {
                AddRow(item);

                var sep = new Table();
                sep.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
                _tableContainer.Add(sep).Fill().SetMinHeight(1).SetMaxHeight(1).SetExpandX();
                _tableContainer.Row().SetMinHeight(1).SetMaxHeight(1);
            }

            if (_selectedItem != null && _rowMap.TryGetValue(_selectedItem, out var selRow))
                selRow.SetBackground(_rowBackground);
        }

        private void AddRow(TRow item)
        {
            var rowContainer = new Table();
            _rowMap[item] = rowContainer;

            var clickButton = new AtlasTextButton("", _skin);
            clickButton.SetBackgroundTransparent();
            clickButton.OnClicked += _ => HandleRowClick(item);

            bool first = true;
            foreach (var col in _columns)
            {
                if (!first) AddVerticalSeparatorToTable(rowContainer);

                var text = col.GetValue(item);
                var color = col.GetColor?.Invoke(item);

                var lbl = new FancyLabel(text, _skin);
                if (color.HasValue)
                    lbl.SetFontColor(color.Value);

                var cell = new Table();
                cell.Add(lbl).Expand().Fill();
                var rowCell = rowContainer.Add(cell).SetMinWidth(col.MinWidth).Expand().Fill();
                if (first) rowCell.SetPadLeft(6);
                first = false;
            }

            var stack = new Stack();
            stack.Add(clickButton);
            stack.Add(rowContainer);

            _tableContainer.Add(stack).Fill().SetMinHeight(30).SetMaxHeight(30).SetExpandX();
            _tableContainer.Row().SetMinHeight(30).SetMaxHeight(30);
        }

        private void HandleRowClick(TRow item)
        {
            DeselectCurrent();
            _selectedItem = item;
            if (_rowMap.TryGetValue(item, out var row))
                row.SetBackground(_rowBackground);
            OnItemSelected?.Invoke(item);
        }

        private void DeselectCurrent()
        {
            if (_selectedItem != null && _rowMap.TryGetValue(_selectedItem, out var oldRow))
                oldRow.SetBackground(null);
        }

        private static void AddVerticalSeparatorToTable(Table target)
        {
            var sep = new Table();
            sep.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
            target.Add(sep).Width(1);
        }
    }
}
