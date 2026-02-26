using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.GraphicsEngine.UI;
using SharpDX.Direct3D9;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ExplorerBar;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    /// <summary>
    /// Reusable inventory table component with columns, sorting, and filtering.
    /// Used for both main inventory display and processing queue display.
    /// </summary>
    public class InventoryTableComponent
    {
        private Table _mainContainer;
        private Table _filterPanel;
        private Table _tableContainer;
        private Table _headerRow;
        private ScrollPane _scrollPane;
        private TextField _nameFilter;
        private AtlasSelectBox<string> _tierFilter;
        
        private List<MaterialInstance> _allMaterials = new();
        private List<MaterialInstance> _filteredMaterials = new();
        private MaterialInstance _selectedMaterial;
        private Table _selectedRowTable;
        private Dictionary<string, Table> _materialRowMap = new(); // Map material ID to row table
        
        private IDefinitionStore _defs;
        private GameSkin _skin;
        
        public event Action<MaterialInstance> OnItemSelected;
        
        // Sorting state
        private enum SortColumn { Name, Tier, Purity, State, Quantity, Stability, Essence, Warped }
        private SortColumn _currentSortColumn = SortColumn.Tier;
        private bool _sortAscending = false;

        SpriteDrawable _rowBackground;
        NinePatchDrawable _headerBackground;

        public InventoryTableComponent(IDefinitionStore defs)
        {
            _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        }

        public Table Build(GameSkin gameSkin)
        {
            _rowBackground = UIDrawableManager.GetSpriteDrawable("Content/Images/UI/ForgeAtlas.atlas", "SelectionRowBarNoBorder");

            _headerBackground = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "SelectionRowBar84px", 3, 3, 3, 3);

            _mainContainer = new Table();
            _mainContainer.Pad(30);
            _skin = gameSkin;
            
            // Apply 9-slice border background to main container
            var nineSlice = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
            if (nineSlice != null)
            {
                _mainContainer.SetBackground(nineSlice);
            }
            
            // Filter panel - make it compact
            _filterPanel = new Table();
            _filterPanel.Pad(5, 10, 5, 10); // Reduced vertical padding

            // Name filter
            var nameLabel = new FancyLabel("Filter by Name:", gameSkin);
            _filterPanel.Add(nameLabel).Left();
            
            _nameFilter = new TextField("", gameSkin);
            _nameFilter.SetMessageText("Filter...");
            _nameFilter.OnTextChanged += (field, newText) => ApplyFiltersAndSort();
            _nameFilter.SetAlignment(Align.Center);

            // Apply the same nine-slice background as the dropdown
            var nameFilterStyle = gameSkin.Get<TextFieldStyle>().Clone();
            var filterBg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            filterBg.MinHeight = 30;
            filterBg.MinWidth = 100;
            filterBg.TopHeight = 0;
            filterBg.BottomHeight = 0;
            nameFilterStyle.Background = filterBg;
            nameFilterStyle.FocusedBackground = filterBg;
            _nameFilter.SetStyle(nameFilterStyle);

            _filterPanel.Add(_nameFilter).SetMinWidth(120).SetPadLeft(10);
            
            _filterPanel.Add().Expand(); // Spacer
            
            // Tier filter
            var tierLabel = new Label("Tier:", gameSkin.Get<LabelStyle>());
            _filterPanel.Add(tierLabel).Left().SetPadLeft(20);
            
            _tierFilter = new AtlasSelectBox<string>(gameSkin);
            var tierOptions = new List<string> { "All", "0", "1", "2", "3", "4", "5" };
            _tierFilter.SetItems(tierOptions);
            _tierFilter.SetSelected("All");

            _tierFilter.OnChanged += _ => ApplyFiltersAndSort();
            _filterPanel.Add(_tierFilter).SetMinWidth(70).SetPadLeft(10);
            
            _mainContainer.Add(_filterPanel).Fill().SetMinHeight(40);
            _mainContainer.Row();
            
            // Table container with scroll
            _tableContainer = new Table();
            _tableContainer.SetBackground(null);
            _tableContainer.Pad(0); // No padding on table container

            // Header row with sortable columns
            _headerRow = new Table();
            _headerRow.SetHeight(15);
            _headerRow.SetBackground(_headerBackground);
            AddSortableHeader("Name", SortColumn.Name);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Tier", SortColumn.Tier);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Purity", SortColumn.Purity);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("State", SortColumn.State);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Quantity", SortColumn.Quantity);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Stability", SortColumn.Stability);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Essence", SortColumn.Essence);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Warped", SortColumn.Warped);
            
            _tableContainer.Add(_headerRow).Fill();
            _tableContainer.Row();
            
            // Add horizontal separator after header row
            var headerSeparator = new Table();
            headerSeparator.SetBackground(new PrimitiveDrawable(Color.Black));
            _tableContainer.Add(headerSeparator).Fill();
            _tableContainer.Row().SetMinHeight(2);
            
            _scrollPane = new ScrollPane(_tableContainer, gameSkin);
            _scrollPane.SetScrollingDisabled(true, false);
            _mainContainer.Add(_scrollPane).Fill();
            _mainContainer.Row();
            
            // Add spacer that expands to push table content to top
            _mainContainer.Add().Expand();
            _mainContainer.Row();
            
            return _mainContainer;
        }

        private void AddSortableHeader(string label, SortColumn column)
        {
            var button = new AtlasTextButton(label, _skin);
            button.SetBackgroundTransparent();
            button.OnClicked += _ => SetSortColumn(column);
            
            var width = GetHeaderWidth(label);

            var cellTable = new Table();
            cellTable.SetBackground(null);
            cellTable.Add(button).Expand().Fill();
            
            _headerRow.Add(cellTable).SetMinWidth(width).Expand().Fill().SetMinHeight(15);
        }

        private int GetHeaderWidth(string label)
        {
            return label switch
            {
                "Name" => 150,
                "Tier" => 50,
                "Purity" => 70,
                "State" => 60,
                "Quantity" => 80,
                "Stability" => 80,
                "Essence" => 70,
                "Warped" => 70,
                _ => 60
            };
        }

        private void SetHeaderGridLines()
        {
            // This method will be called after all headers are added to add vertical separators between them
            var children = _headerRow.GetChildren().ToList();
            var headerCells = children.Where(c => c is Table).Cast<Table>().ToList();
            
            // We need to wrap existing cells with separators
            // This is complex with the current Nez API, so instead we'll add separators after each header
            // We'll rebuild the header with separators
            
            _headerRow.ClearChildren();
            
            string[] headerLabels = { "Name", "Tier", "Purity", "State", "Quantity", "Stability", "Essence", "Warped" };
            int labelIndex = 0;
            
            foreach (var child in children)
            {
                if (child is Table cellTable)
                {
                    _headerRow.Add(cellTable).SetMinWidth(GetHeaderWidth(headerLabels[labelIndex])).Expand().Fill().SetMinHeight(15);
                    
                    // Add vertical separator after this column (except for the last one)
                    if (labelIndex < headerLabels.Length - 1)
                    {
                        AddVerticalSeparatorToHeader();
                    }
                    
                    labelIndex++;
                }
            }
        }

        private void SetSortColumn(SortColumn column)
        {
            // Toggle sort direction if clicking same column
            if (_currentSortColumn == column)
            {
                _sortAscending = !_sortAscending;
            }
            else
            {
                _currentSortColumn = column;
                _sortAscending = false;
            }
            
            ApplyFiltersAndSort();
        }

        private void AddVerticalSeparatorToHeader()
        {
            var separator = new Table();
            separator.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
            _headerRow.Add(separator).Width(1);
        }

        public void SetMaterials(List<MaterialInstance> materials)
        {
            _allMaterials = new List<MaterialInstance>(materials ?? new List<MaterialInstance>());
            ApplyFiltersAndSort();
        }

        private void ApplyFiltersAndSort()
        {
            var nameFilterText = _nameFilter?.GetText() ?? "";
            var tierFilterText = _tierFilter?.GetSelected() ?? "All";
            
            // Apply filters
            _filteredMaterials = _allMaterials
                .Where(m =>
                {
                    // Name filter
                    if (!string.IsNullOrEmpty(nameFilterText))
                    {
                        if (_defs.TryGetMaterial(m.MaterialId, out var materialDef))
                        {
                            if (!materialDef.DisplayName.Contains(nameFilterText, StringComparison.OrdinalIgnoreCase))
                                return false;
                        }
                    }
                    
                    // Tier filter
                    if (tierFilterText != "All")
                    {
                        if (int.TryParse(tierFilterText, out var filterTier))
                        {
                            if (m.ProcessedTier != filterTier)
                                return false;
                        }
                    }
                    
                    return true;
                })
                .ToList();
            
            // Apply sorting
            _filteredMaterials = _currentSortColumn switch
            {
                SortColumn.Name => _filteredMaterials.OrderBy(m =>
                    _defs.TryGetMaterial(m.MaterialId, out var def) ? def.DisplayName : m.MaterialId.Value).ToList(),
              
                SortColumn.Tier => _filteredMaterials.OrderBy(m => m.ProcessedTier).ToList(),
                SortColumn.Purity => _filteredMaterials.OrderBy(m => m.Purity).ToList(),
                SortColumn.State => _filteredMaterials.OrderBy(m => m.State).ToList(),
                SortColumn.Quantity => _filteredMaterials.OrderBy(m => m.Quantity).ToList(),
                SortColumn.Stability => _filteredMaterials.OrderBy(m => m.EffectiveProps.Stability).ToList(),
                SortColumn.Essence => _filteredMaterials.OrderBy(m => m.EffectiveProps.InherentEssence).ToList(),
                SortColumn.Warped => _filteredMaterials.OrderBy(m => m.WarpedSeverity ?? 0).ToList(),
                _ => _filteredMaterials
            };
            
            if (_sortAscending)
                _filteredMaterials.Reverse();
            
            RebuildTable();
        }

        private void RebuildTable()
        {
            // Clear all children and reset layout
            _tableContainer.ClearChildren();
            _materialRowMap.Clear();
            
            // Rebuild header row
            _headerRow = new Table();
            _headerRow.SetHeight(15);
            _headerRow.SetBackground(_headerBackground);
            AddSortableHeader("Name", SortColumn.Name);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Tier", SortColumn.Tier);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Purity", SortColumn.Purity);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("State", SortColumn.State);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Quantity", SortColumn.Quantity);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Stability", SortColumn.Stability);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Essence", SortColumn.Essence);
            AddVerticalSeparatorToHeader();
            AddSortableHeader("Warped", SortColumn.Warped);
            
            _tableContainer.Add(_headerRow).Fill();
            _tableContainer.Row();
            
            // Add horizontal separator after header row
            var headerSeparator = new Table();
            headerSeparator.SetBackground(new PrimitiveDrawable(Color.Black));
            _tableContainer.Add(headerSeparator).Fill();
            _tableContainer.Row().SetMinHeight(2);
            
            // Add material rows
            foreach (var material in _filteredMaterials)
            {
                AddMaterialRow(material);
                
                // Add 1px horizontal separator row - lock height exactly
                var separatorRow = new Table();
                separatorRow.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
                _tableContainer.Add(separatorRow).Fill().SetMinHeight(1).SetMaxHeight(1);
                _tableContainer.Row().SetMinHeight(1).SetMaxHeight(1);
            }

            // Re-apply selection if a material was previously selected
            if (_selectedMaterial != null && _materialRowMap.TryGetValue(_selectedMaterial.MaterialId.Value, out var rowTable))
            {
                rowTable.SetBackground(_rowBackground);
            }
        }

        private void AddMaterialRow(MaterialInstance material)
        {
            if (!_defs.TryGetMaterial(material.MaterialId, out var materialDef))
                return;

            // Store rowContainer reference for later selection updates
            var rowContainer = new Table();
            rowContainer.SetHeight(30);
            _materialRowMap[material.MaterialId.Value] = rowContainer;

            // Create a clickable wrapper that covers the entire row
            var clickButton = new AtlasTextButton("", _skin);
            clickButton.SetBackgroundTransparent();
            clickButton.OnClicked += _ => SelectMaterial(material);

            // Helper to wrap content in a cell
            Table CreateCell(FancyLabel label)
            {
                var cell = new Table();
                cell.SetHeight(30);
                label.SetHeight(30);
                cell.SetBackground(null);
                cell.Add(label).Expand().Fill();
                return cell;
            }

            // Build the row content
            // Name
            var nameLabel = new FancyLabel(materialDef.DisplayName, _skin);
            rowContainer.Add(CreateCell(nameLabel)).SetMinWidth(150).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // Tier
            var tierLabel = new FancyLabel(material.ProcessedTier.ToString(), _skin);
            rowContainer.Add(CreateCell(tierLabel)).SetMinWidth(50).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // Purity
            var purityLabel = new FancyLabel($"{material.Purity:P0}", _skin);
            rowContainer.Add(CreateCell(purityLabel)).SetMinWidth(70).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // State
            var stateStr = material.State.ToString().Substring(0, 1).ToUpper();
            var stateLabel = new FancyLabel(stateStr, _skin);
            rowContainer.Add(CreateCell(stateLabel)).SetMinWidth(60).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // Quantity
            var qtyLabel = new FancyLabel($"{material.Quantity:F0}", _skin);
            rowContainer.Add(CreateCell(qtyLabel)).SetMinWidth(80).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // Stability
            var stabilityLabel = new FancyLabel($"{material.EffectiveProps.Stability:F0}%", _skin);
            rowContainer.Add(CreateCell(stabilityLabel)).SetMinWidth(80).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // Essence
            var essenceLabel = new FancyLabel(materialDef.BaseProps.InherentEssence.ToString(), _skin);
            rowContainer.Add(CreateCell(essenceLabel)).SetMinWidth(70).Expand().Fill();
            AddVerticalSeparator(rowContainer);

            // Warped status (last column - no separator after)
            var warpedLabel = new FancyLabel(material.WarpedSeverity.HasValue ? $"{material.WarpedSeverity:P0}" : "-", _skin);
            if (material.WarpedSeverity.HasValue)
                warpedLabel.SetColor(Color.Purple);
            rowContainer.Add(CreateCell(warpedLabel)).SetMinWidth(70).Expand().Fill();
            
            // Stack the clickable button underneath the content (no wrapper table needed)
            var stack = new Stack();
            stack.Add(clickButton); // Button underneath (no layout impact)
            stack.Add(rowContainer); // Content on top
            
            _tableContainer.Add(stack).Fill().SetMinHeight(30).SetMaxHeight(30);
            _tableContainer.Row().SetMinHeight(30).SetMaxHeight(30);
        }

        private void SelectMaterial(MaterialInstance material)
        {
            // Deselect previous row
            if (_selectedMaterial != null && _materialRowMap.TryGetValue(_selectedMaterial.MaterialId.Value, out var oldRow))
            {
                oldRow.SetBackground(null);
            }
            
            // Select new row
            _selectedMaterial = material;
            if (_materialRowMap.TryGetValue(material.MaterialId.Value, out var newRow))
            {
                newRow.SetBackground(_rowBackground);
            }

            // Fire selection event
            OnItemSelected?.Invoke(material);
        }

        /// <summary>
        /// Adds a 1px vertical separator (grid line) between columns
        /// </summary>
        private void AddVerticalSeparator(Table row)
        {
            var separator = new Table();
            separator.SetBackground(new PrimitiveDrawable(new Color(220, 220, 220, 120)));
            row.Add(separator).Width(1);
        }

        public MaterialInstance GetSelectedMaterial()
        {
            // This would be called after OnItemSelected event
            return _selectedMaterial; // Return the currently selected material
        }

        public void Clear()
        {
            _allMaterials.Clear();
            _filteredMaterials.Clear();
            _selectedMaterial = null;
            _materialRowMap.Clear();
            _selectedRowTable = null;
            RebuildTable();
        }
    }
}
