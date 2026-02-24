using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;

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
        private SelectBox<string> _tierFilter;
        
        private List<MaterialInstance> _allMaterials = new();
        private List<MaterialInstance> _filteredMaterials = new();
        private MaterialInstance _selectedMaterial;
        private Table _selectedRowTable;
        
        private IDefinitionStore _defs;
        private Skin _skin;
        
        public event Action<MaterialInstance> OnItemSelected;
        
        // Sorting state
        private enum SortColumn { Name, Tier, Purity, State, Quantity, Stability, Essence, Warped }
        private SortColumn _currentSortColumn = SortColumn.Tier;
        private bool _sortAscending = false;

        public InventoryTableComponent(IDefinitionStore defs)
        {
            _defs = defs ?? throw new ArgumentNullException(nameof(defs));
        }

        public Table Build(Skin skin, TextButtonStyle button)
        {
            _mainContainer = new Table();
            _mainContainer.Pad(30);
            _skin = skin;
            
            // Filter panel - make it compact
            _filterPanel = new Table();
            _filterPanel.Pad(5, 10, 5, 10); // Reduced vertical padding
            
            // Name filter
            var nameLabel = new FancyLabel("Filter by Name:", button.Font, Color.AntiqueWhite, Color.Black, new Vector2(3f));
            _filterPanel.Add(nameLabel).Left();
            
            _nameFilter = new TextField("", skin);
            _nameFilter.SetMessageText("Material name...");
            _nameFilter.OnTextChanged += (field, newText) => ApplyFiltersAndSort();
            _filterPanel.Add(_nameFilter).SetMinWidth(120).SetPadLeft(10);
            
            _filterPanel.Add().Expand(); // Spacer
            
            // Tier filter
            var tierLabel = new Label("Tier:", skin.Get<LabelStyle>());
            _filterPanel.Add(tierLabel).Left().SetPadLeft(20);
            
            _tierFilter = new SelectBox<string>(skin);
            var tierOptions = new List<string> { "All", "0", "1", "2", "3", "4", "5" };
            _tierFilter.SetItems(tierOptions);
            _tierFilter.SetSelected("All");
            _tierFilter.OnChanged += _ => ApplyFiltersAndSort();
            _filterPanel.Add(_tierFilter).SetMinWidth(70).SetPadLeft(10);
            
            _mainContainer.Add(_filterPanel).Fill().SetMaxHeight(40);
            _mainContainer.Row().SetPadTop(5);
            
            // Table container with scroll
            _tableContainer = new Table();
            _tableContainer.SetBackground(null);

            // Header row with sortable columns
            _headerRow = new Table();
            AddSortableHeader("Name", SortColumn.Name, skin);
            AddSortableHeader("Tier", SortColumn.Tier, skin);
            AddSortableHeader("Purity", SortColumn.Purity, skin);
            AddSortableHeader("State", SortColumn.State, skin);
            AddSortableHeader("Quantity", SortColumn.Quantity, skin);
            AddSortableHeader("Stability", SortColumn.Stability, skin);
            AddSortableHeader("Essence", SortColumn.Essence, skin);
            AddSortableHeader("Warped", SortColumn.Warped, skin);
            
            _tableContainer.Add(_headerRow).Fill();
            _tableContainer.Row();
            
            _scrollPane = new ScrollPane(_tableContainer, skin);
            _scrollPane.SetScrollingDisabled(true, false);
            _mainContainer.Add(_scrollPane).Fill().Expand().SetMinHeight(400);
            
            return _mainContainer;
        }

        private void AddSortableHeader(string label, SortColumn column, Skin skin)
        {
            var button = new TextButton(label, Nez.UI.Skin.CreateDefaultSkin());
            button.OnClicked += _ => SetSortColumn(column);
            
            var width = label switch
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
            
            _headerRow.Add(button).SetMinWidth(width).Expand().Fill();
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
            // Clear all rows except header
            while (_tableContainer.GetChildren().Count > 1)
            {
                var child = _tableContainer.GetChildren().Last();
                child.Remove();
            }
            
            foreach (var material in _filteredMaterials)
            {
                AddMaterialRow(material);
            }
        }

        private void AddMaterialRow(MaterialInstance material)
        {
            if (!_defs.TryGetMaterial(material.MaterialId, out var materialDef))
                return;
            
            var labelStyle = _skin.Get<LabelStyle>();
            var row = new Table();
            
            // Name
            var nameLabel = new Label(materialDef.DisplayName, labelStyle);
            row.Add(nameLabel).SetMinWidth(150).Expand().Fill().Left();
            
            // Tier
            var tierLabel = new Label(material.ProcessedTier.ToString(), labelStyle);
            row.Add(tierLabel).SetMinWidth(50).Expand().Fill().Center();
            
            // Purity
            var purityLabel = new Label($"{material.Purity:P0}", labelStyle);
            row.Add(purityLabel).SetMinWidth(70).Expand().Fill().Center();
            
            // State
            var stateStr = material.State.ToString().Substring(0, 1).ToUpper();
            var stateLabel = new Label(stateStr, labelStyle);
            row.Add(stateLabel).SetMinWidth(60).Expand().Fill().Center();
            
            // Quantity
            var qtyLabel = new Label($"{material.Quantity:F0}", labelStyle);
            row.Add(qtyLabel).SetMinWidth(80).Expand().Fill().Center();
            
            // Stability
            var stabilityLabel = new Label($"{material.EffectiveProps.Stability:F0}%", labelStyle);
            row.Add(stabilityLabel).SetMinWidth(80).Expand().Fill().Center();
            
            // Essence
            var essenceLabel = new Label($"{material.EffectiveProps.InherentEssence:F1}", labelStyle);
            row.Add(essenceLabel).SetMinWidth(70).Expand().Fill().Center();
            
            // Warped status
            var warpedLabel = new Label(material.WarpedSeverity.HasValue ? $"{material.WarpedSeverity:P0}" : "-", labelStyle);
            if (material.WarpedSeverity.HasValue)
                warpedLabel.SetColor(Color.Purple);
            row.Add(warpedLabel).SetMinWidth(70).Expand().Fill().Center();
            
            // Set initial background
            var isSelected = _selectedMaterial == material;
            row.SetBackground(new PrimitiveDrawable(isSelected ? new Color(100, 100, 150, 200) : new Color(40, 40, 40, 180)));
            row.Pad(5);
            
            // Create a fully transparent button that acts as the click handler (no visual appearance)
            var clickHandler = new TextButton("", _skin);
            var emptyStyle = new TextButtonStyle();
            emptyStyle.Up = new PrimitiveDrawable(new Color(0, 0, 0, 0));
            emptyStyle.Over = new PrimitiveDrawable(new Color(0, 0, 0, 0)); // Invisible on hover too
            emptyStyle.Down = new PrimitiveDrawable(new Color(0, 0, 0, 0));
            emptyStyle.Checked = new PrimitiveDrawable(new Color(0, 0, 0, 0));
            clickHandler.SetStyle(emptyStyle);
            clickHandler.OnClicked += _ => SelectMaterial(material, row);
            
            // Add as a single cell using Stack to overlay
            var stack = new Stack();
            stack.Add(row);
            stack.Add(clickHandler);
            
            _tableContainer.Add(stack).Fill().Expand();
            _tableContainer.Row();
        }

        private void SelectMaterial(MaterialInstance material, Table rowTable)
        {
            // Deselect previous row
            if (_selectedRowTable != null)
            {
                _selectedRowTable.SetBackground(new PrimitiveDrawable(new Color(40, 40, 40, 180)));
            }
            
            // Select new row
            _selectedMaterial = material;
            _selectedRowTable = rowTable;
            rowTable.SetBackground(new PrimitiveDrawable(new Color(100, 100, 150, 200)));
            
            // Fire selection event
            OnItemSelected?.Invoke(material);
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
            RebuildTable();
        }
    }
}
