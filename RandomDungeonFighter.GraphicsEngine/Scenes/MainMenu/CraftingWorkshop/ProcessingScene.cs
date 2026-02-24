using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Textures;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    public class ProcessingScene : RandomDungeonFighter.GraphicsEngine.Scenes.ResponsiveMenuScene
    {
        private readonly Action _onBack;
        private  IDefinitionStore _defs;
        private IStage1ProcessingService _processingService;

        private SpriteAtlas _forgeAtlas;
        private SpriteAtlas _materialAtlas;
        
        // Font styles
        private LabelStyle _font22Style;
        private LabelStyle _font28Style;
        private LabelStyle _font48Style;
        
        // UI Elements
        private Nez.UI.ListBox<string> _inventoryListBoxWidget;
        private Nez.UI.ListBox<string> _processingQueueListBoxWidget;
        private Dictionary<string, MaterialDef> _materialLookup;
        private SelectBox<string> _processTypeSelectBox;
        private Dictionary<string, ProcessType> _processTypeLookup;
        private Image _materialIconImage;
        private Label _materialNameLabel;
        private Label _purityLabel;
        private Label _stateLabel;
        private Label _quantityLabel;
        private Label _stabilityLabel;
        private Label _essenceLabel;
        
        private Label _processTypeLabel;
        private Label _heatRangeLabel;
        
        private Slider _magicSlider;
        private Label _magicValueLabel;
        private Label _destabChanceLabel;
        private Label _catastrophicChanceLabel;
        
        private Slider _heatSlider;
        private Label _heatValueLabel;
        
        // Inventory management - now stores full MaterialInstance objects to preserve all properties
        private List<MaterialInstance> _materialInventory; // All materials with their properties
        private List<MaterialInstance> _processingQueue; // Materials queued for processing
        private MaterialInstance _selectedMaterialInstance; // Currently selected material instance
        private DefinitionId _selectedMaterialId; // For recipe lookup
        
        // Processing state
        private MaterialInstance _currentInput;
        private ProcessingRecipeDef _currentRecipe;
        private double _currentHeat = 0.0;
        private double _currentMagic = 0.0;
        private Stage1ProcessResult _lastProcessingResult;
        
        // Output display UI elements
        private Table _outputPanel;
        private Label _outcomeLabel;
        private Table _primaryOutputPanel;
        private Table _wasteOutputPanel;
        private Table _byproductOutputPanel;
        private Label _warningMessagesLabel;
        private Label _metricsLabel;

        public ProcessingScene(Action onBack, IDefinitionStore defs, IStage1ProcessingService processingService)
        {
            _onBack = onBack;
            _defs = defs ?? throw new ArgumentNullException(nameof(defs));
            _processingService = processingService ?? throw new ArgumentNullException(nameof(processingService));
        }

        public override void Initialize()
        {
            base.Initialize();
            InitializeMenuScene();

            if (_processingService == null)
            { _processingService = new Stage1ProcessingService(); }

            if (_defs == null)
            {
                _defs = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
            }

            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
            
            // Load material atlas for material icons
            try
            {
                Debug.Log("Attempting to load MaterialAtlas from: Content/Images/UI/MaterialAtlas.atlas");
                _materialAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/MaterialAtlas.atlas");
                if (_materialAtlas != null)
                {
                    Debug.Log("MaterialAtlas loaded successfully");
                    var sprites = _materialAtlas.Sprites;
                    Debug.Log($"MaterialAtlas contains {sprites.Length} sprites");
                }
                else
                {
                    Debug.Error("MaterialAtlas is null after loading");
                }
            }
            catch (Exception ex)
            {
                Debug.Error($"MaterialAtlas load failed: {ex.Message}");
                Debug.Error($"Stack trace: {ex.StackTrace}");
                _materialAtlas = null;
            }
            
            // Load fonts manually with error handling
            try
            {
                var font22 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_22.fnt");
                var font28 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
                var font48 = Content.LoadBitmapFont("Content/Fonts/CormorantBold_48.fnt");
                
                if (font22 != null)
                {
                    _font22Style = new LabelStyle { Font = font22 };
                    Debug.Log("Loaded font 22pt successfully");
                }
                else
                {
                    Debug.Error("Failed to load 22pt font - using fallback");
                    _font22Style = new LabelStyle();
                }
                
                if (font28 != null)
                {
                    _font28Style = new LabelStyle { Font = font28 };
                    Debug.Log("Loaded font 28pt successfully");
                }
                else
                {
                    Debug.Error("Failed to load 28pt font - using fallback");
                    _font28Style = new LabelStyle();
                }
                
                if (font48 != null)
                {
                    _font48Style = new LabelStyle { Font = font48 };
                    Debug.Log("Loaded font 48pt successfully");
                }
                else
                {
                    Debug.Error("Failed to load 48pt font - using fallback");
                    _font48Style = new LabelStyle();
                }
            }
            catch (Exception ex)
            {
                Debug.Error($"Error loading fonts: {ex.Message}");
                _font22Style = new LabelStyle();
                _font28Style = new LabelStyle();
                _font48Style = new LabelStyle();
            }

            // Initialize inventory and processing queue
            _materialInventory = new List<MaterialInstance>();
            _processingQueue = new List<MaterialInstance>();
            
            // Load initial inventory with example materials
            LoadExampleInventory();
            LoadExampleRecipe();
            
            // Consolidate materials with identical properties into stacks
            ConsolidateInventory();

            SetupUI();
        }

        private void LoadExampleInventory()
        {
            // Populate inventory with stacked MaterialInstance objects
            if (_defs.TryGetMaterial(new DefinitionId("mat_iron_ore"), out var ironOreDef))
            {
                _materialInventory.Add(new MaterialInstance(
                    MaterialId: new DefinitionId("mat_iron_ore"),
                    State: MaterialState.Solid,
                    Quantity: 100000,
                    Purity: 0.10,
                    ProcessedTier: 0,
                    Tags: ProcessingTag.None,
                    EffectiveProps: new ProcessedMaterialProps(
                        Density: ironOreDef.BaseProps.Density,
                        StructuralStrength: ironOreDef.BaseProps.StructuralStrength * 100.0,
                        Durability: ironOreDef.BaseProps.Durability * 100.0,
                        Flexibility: ironOreDef.BaseProps.Flexibility * 100.0,
                        MagicalAffinity: ironOreDef.BaseProps.MagicalAffinity * 100.0,
                        MagicalConductivity: ironOreDef.BaseProps.MagicalConductivity * 100.0,
                        Stability: ironOreDef.BaseProps.Stability,
                        InherentEssence: ironOreDef.BaseProps.InherentEssence),
                    WarpedSeverity: null));
            }

            if (_defs.TryGetMaterial(new DefinitionId("mat_mithril"), out var mithrilDef))
            {
                _materialInventory.Add(new MaterialInstance(
                    MaterialId: new DefinitionId("mat_mithril"),
                    State: MaterialState.Solid,
                    Quantity: 75,
                    Purity: 0.9,
                    ProcessedTier: 0,
                    Tags: ProcessingTag.None,
                    EffectiveProps: new ProcessedMaterialProps(
                        Density: mithrilDef.BaseProps.Density,
                        StructuralStrength: mithrilDef.BaseProps.StructuralStrength * 100.0,
                        Durability: mithrilDef.BaseProps.Durability * 100.0,
                        Flexibility: mithrilDef.BaseProps.Flexibility * 100.0,
                        MagicalAffinity: mithrilDef.BaseProps.MagicalAffinity * 100.0,
                        MagicalConductivity: mithrilDef.BaseProps.MagicalConductivity * 100.0,
                        Stability: mithrilDef.BaseProps.Stability,
                        InherentEssence: mithrilDef.BaseProps.InherentEssence),
                    WarpedSeverity: null));
            }

            if (_defs.TryGetMaterial(new DefinitionId("mat_dragonbone"), out var dragonboneDef))
            {
                _materialInventory.Add(new MaterialInstance(
                    MaterialId: new DefinitionId("mat_dragonbone"),
                    State: MaterialState.Solid,
                    Quantity: 50,
                    Purity: 0.95,
                    ProcessedTier: 0,
                    Tags: ProcessingTag.None,
                    EffectiveProps: new ProcessedMaterialProps(
                        Density: dragonboneDef.BaseProps.Density,
                        StructuralStrength: dragonboneDef.BaseProps.StructuralStrength * 100.0,
                        Durability: dragonboneDef.BaseProps.Durability * 100.0,
                        Flexibility: dragonboneDef.BaseProps.Flexibility * 100.0,
                        MagicalAffinity: dragonboneDef.BaseProps.MagicalAffinity * 100.0,
                        MagicalConductivity: dragonboneDef.BaseProps.MagicalConductivity * 100.0,
                        Stability: dragonboneDef.BaseProps.Stability,
                        InherentEssence: dragonboneDef.BaseProps.InherentEssence),
                    WarpedSeverity: null));
            }

            if (_defs.TryGetMaterial(new DefinitionId("mat_crystal"), out var crystalDef))
            {
                _materialInventory.Add(new MaterialInstance(
                    MaterialId: new DefinitionId("mat_crystal"),
                    State: MaterialState.Solid,
                    Quantity: 100,
                    Purity: 0.85,
                    ProcessedTier: 0,
                    Tags: ProcessingTag.None,
                    EffectiveProps: new ProcessedMaterialProps(
                        Density: crystalDef.BaseProps.Density,
                        StructuralStrength: crystalDef.BaseProps.StructuralStrength * 100.0,
                        Durability: crystalDef.BaseProps.Durability * 100.0,
                        Flexibility: crystalDef.BaseProps.Flexibility * 100.0,
                        MagicalAffinity: crystalDef.BaseProps.MagicalAffinity * 100.0,
                        MagicalConductivity: crystalDef.BaseProps.MagicalConductivity * 100.0,
                        Stability: crystalDef.BaseProps.Stability,
                        InherentEssence: crystalDef.BaseProps.InherentEssence),
                    WarpedSeverity: null));
            }
        }

        private void LoadExampleRecipe()
        {
            // Use example recipe from the Core system
            _currentRecipe = ExampleProcessingRecipes.SmeltIronOre;
            
            if (_currentRecipe?.HeatWindow != null)
            {
                _currentHeat = _currentRecipe.HeatWindow.H_opt;
            }
        }

        private void LoadRecipeForMaterial(DefinitionId materialId)
        {
            if (materialId == null) return;

            // Get all available recipes for this material
            var availableRecipes = _defs.GetRecipesForMaterial(materialId);
            
            // Update the process type dropdown with available options
            UpdateProcessTypeDropdown();
            
            // Pick the first available recipe as default
            var firstRecipe = availableRecipes.FirstOrDefault();
            
            if (firstRecipe != null)
            {
                _currentRecipe = firstRecipe;
                
                if (_currentRecipe?.HeatWindow != null)
                {
                    _currentHeat = _currentRecipe.HeatWindow.H_opt;
                    if (_heatSlider != null)
                    {
                        _heatSlider.SetValue((float)_currentHeat);
                    }
                }
                
                // Update process type dropdown selection
                if (_processTypeSelectBox != null)
                {
                    var processTypeName = GetProcessTypeName(_currentRecipe.ProcessType);
                    _processTypeSelectBox.SetSelected(processTypeName);
                }
                
                Debug.Log($"Loaded recipe: {_currentRecipe.DisplayName} ({_currentRecipe.ProcessType})");
            }
            else
            {
                // No recipe found, keep current recipe or use default
                Debug.Warn($"No recipe found for {materialId.Value}");
            }
        }

        private void LoadRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType)
        {
            if (materialId == null) return;
            
            var recipe = _defs.GetRecipeForMaterialAndProcess(materialId, processType);
            
            if (recipe != null)
            {
                _currentRecipe = recipe;
                
                if (_currentRecipe?.HeatWindow != null)
                {
                    _currentHeat = _currentRecipe.HeatWindow.H_opt;
                    if (_heatSlider != null)
                    {
                        _heatSlider.SetValue((float)_currentHeat);
                    }
                }
                
                Debug.Log($"Loaded recipe: {_currentRecipe.DisplayName} ({_currentRecipe.ProcessType})");
            }
            else
            {
                Debug.Warn($"No {processType} recipe found for {materialId.Value}");
            }
        }

        private void UpdateProcessTypeDropdown()
        {
            if (_processTypeSelectBox == null || _selectedMaterialId == null) return;
            
            _processTypeLookup.Clear();
            var processTypeNames = new List<string>();
            
            var availableTypes = _defs.GetAvailableProcessTypesForMaterial(_selectedMaterialId);
            
            foreach (var processType in availableTypes)
            {
                var typeName = GetProcessTypeName(processType);
                _processTypeLookup[typeName] = processType;
                processTypeNames.Add(typeName);
            }
            
            if (processTypeNames.Count > 0)
            {
                _processTypeSelectBox.SetItems(processTypeNames);
                
                // Set initial selection if current recipe exists
                if (_currentRecipe != null)
                {
                    var currentTypeName = GetProcessTypeName(_currentRecipe.ProcessType);
                    if (processTypeNames.Contains(currentTypeName))
                    {
                        _processTypeSelectBox.SetSelected(currentTypeName);
                    }
                    else
                    {
                        _processTypeSelectBox.SetSelected(processTypeNames[0]);
                    }
                }
                else
                {
                    _processTypeSelectBox.SetSelected(processTypeNames[0]);
                }
            }
            else
            {
                _processTypeSelectBox.SetItems(new List<string> { "No recipes available" });
            }
        }

        private string GetProcessTypeName(ProcessType processType)
        {
            return processType switch
            {
                ProcessType.Mechanical => "Mechanical",
                ProcessType.Thermal => "Thermal",
                ProcessType.Purification => "Purification",
                ProcessType.Stabilisation => "Stabilisation",
                ProcessType.Extraction => "Extraction",
                _ => processType.ToString()
            };
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(
                _forgeAtlas, 
                fontIndex: 1, 
                renderLayer: 999,
                backgroundTexturePath: "Images/UI/ProcessingBackground");
            
            var stage = ui.Stage;
            var skin = ui.Skin;
            var baseButtonStyle = ui.ButtonStyle;

            // Main container
            var mainTable = stage.AddElement(new Table());
            mainTable.SetFillParent(true);

            // Title - use 48pt font
            mainTable.Top();
            var titleLabel = mainTable.Add(new Label("MATERIAL PROCESSING", _font48Style)).GetElement<Label>();
            mainTable.Row().SetPadTop(30);

            // Create three-column layout
            var contentTable = mainTable.Add(new Table()).Expand().Fill().GetElement<Table>();
            
            // Left Panel - Input Material
            var leftPanel = CreateInputMaterialPanel(skin);
            contentTable.Add(leftPanel).SetMinWidth(350).Top();
            
            // Center Panel - Controls
            var centerPanel = CreateCenterPanel(skin, baseButtonStyle);
            contentTable.Add(centerPanel).SetMinWidth(500).Top();
            
            // Right Panel - Output Preview
            var rightPanel = CreateOutputPreviewPanel(skin);
            contentTable.Add(rightPanel).SetMinWidth(350).Top();

            // Bottom bar
            mainTable.Row();
            var resourceBar = CreateResourceBar(skin, baseButtonStyle);
            mainTable.Add(resourceBar).Fill().SetMinHeight(40);

            UpdateAllDisplays();
        }

        private Table CreateInputMaterialPanel(Skin skin)
        {
            var panel = new Table();
            panel.Pad(15);

            // Header
            var header = new Label("MATERIAL INVENTORY", _font28Style);
            panel.Add(header).SetColspan(2);
            panel.Row().SetPadTop(10);

            // Inventory ListBox
            var inventoryList = new List<string>();
            _inventoryListBoxWidget = new Nez.UI.ListBox<string>(skin);
            _inventoryListBoxWidget.SetItems(inventoryList);
            _inventoryListBoxWidget.OnChanged += selectedItem => {
                if (selectedItem != null)
                {
                    OnInventoryItemSelected(selectedItem);
                }
            };
            
            var inventoryScrollPane = new ScrollPane(_inventoryListBoxWidget, skin);
            inventoryScrollPane.SetScrollingDisabled(true, false);
            panel.Add(inventoryScrollPane).SetColspan(2).SetMinHeight(150).SetMinWidth(300).Fill();
            panel.Row().SetPadTop(10);

            // Add buttons (+1, +10, +100, +1000, +10000, Clear)
            var buttonTable = new Table();
            
            var add1Button = new TextButton("+1", skin);
            add1Button.OnClicked += _ => AddMaterialToProcessing(1);
            buttonTable.Add(add1Button).SetMinWidth(60);
            
            var add10Button = new TextButton("+10", skin);
            add10Button.OnClicked += _ => AddMaterialToProcessing(10);
            buttonTable.Add(add10Button).SetMinWidth(60);
            
            var add100Button = new TextButton("+100", skin);
            add100Button.OnClicked += _ => AddMaterialToProcessing(100);
            buttonTable.Add(add100Button).SetMinWidth(60);
            
            var add1000Button = new TextButton("+1K", skin);
            add1000Button.OnClicked += _ => AddMaterialToProcessing(1000);
            buttonTable.Add(add1000Button).SetMinWidth(60);
            
            var add10000Button = new TextButton("+10K", skin);
            add10000Button.OnClicked += _ => AddMaterialToProcessing(10000);
            buttonTable.Add(add10000Button).SetMinWidth(60);
            
            var clearButton = new TextButton("Clear", skin);
            clearButton.OnClicked += _ => ClearProcessingQueue();
            buttonTable.Add(clearButton).SetMinWidth(60);
            
            panel.Add(buttonTable).SetColspan(2);
            panel.Row().SetPadTop(10);

            // Processing Queue Label
            var queueHeader = new Label("PROCESSING QUEUE", _font22Style);
            queueHeader.SetColor(Color.Gold);
            panel.Add(queueHeader).SetColspan(2);
            panel.Row().SetPadTop(5);

            // Processing Queue ListBox
            var processingList = new List<string>();
            _processingQueueListBoxWidget = new Nez.UI.ListBox<string>(skin);
            _processingQueueListBoxWidget.SetItems(processingList);
            
            var processingScrollPane = new ScrollPane(_processingQueueListBoxWidget, skin);
            processingScrollPane.SetScrollingDisabled(true, false);
            panel.Add(processingScrollPane).SetColspan(2).SetMinHeight(100).SetMinWidth(300).Fill();
            panel.Row().SetPadTop(10);

            // Material details section header
            var detailsHeader = new Label("SELECTED MATERIAL", _font22Style);
            panel.Add(detailsHeader).SetColspan(2).SetPadTop(10);
            panel.Row().SetPadTop(5);

            // Material Icon and details
            _materialIconImage = new Image();
            _materialIconImage.SetScale(0.5f);
            panel.Add(_materialIconImage).SetMinWidth(64).SetMinHeight(64).Top();
            
            var detailsTable = new Table();
            
            _materialNameLabel = new Label("None Selected", _font28Style);
            detailsTable.Add(_materialNameLabel).Left();
            detailsTable.Row();

            var propsTable = new Table();
            
            _purityLabel = new Label("Purity: --", _font22Style);
            propsTable.Add(_purityLabel).Left().SetPadRight(15);
            
            _stateLabel = new Label("State: --", _font22Style);
            propsTable.Add(_stateLabel).Left();
            propsTable.Row();

            _quantityLabel = new Label("Available: --", _font22Style);
            propsTable.Add(_quantityLabel).Left().SetPadRight(15);
            
            _stabilityLabel = new Label("Stability: --", _font22Style);
            propsTable.Add(_stabilityLabel).Left();
            propsTable.Row();

            _essenceLabel = new Label("Essence: --", _font22Style);
            propsTable.Add(_essenceLabel).Left().SetColspan(2);
            
            detailsTable.Add(propsTable).Left().SetPadTop(5);
            
            panel.Add(detailsTable).Expand().Fill().Top().Left();
            panel.Row();

            // Base Process section
            var processHeader = new Label("BASE PROCESS", _font28Style);
            panel.Add(processHeader).SetColspan(2).SetPadTop(15);
            panel.Row();

            _processTypeSelectBox = new SelectBox<string>(skin);
            _processTypeLookup = new Dictionary<string, ProcessType>();
            
            UpdateProcessTypeDropdown();
            
            _processTypeSelectBox.OnChanged += selectedTypeName => {
                if (!string.IsNullOrEmpty(selectedTypeName) && 
                    _processTypeLookup.TryGetValue(selectedTypeName, out var selectedType) &&
                    _selectedMaterialId != null)
                {
                    LoadRecipeForMaterialAndProcess(_selectedMaterialId, selectedType);
                    UpdateAllDisplays();
                }
            };
            
            panel.Add(_processTypeSelectBox).SetColspan(2).SetMinWidth(300).Left();
            panel.Row().SetPadTop(5);

            _processTypeLabel = new Label("Thermal Processing", _font22Style);
            panel.Add(_processTypeLabel).Left().SetColspan(2);
            panel.Row();

            _heatRangeLabel = new Label("Heat: 600C - 1200C", _font22Style);
            panel.Add(_heatRangeLabel).Left().SetColspan(2);

            // Initialize inventory display
            UpdateInventoryDisplay();

            return panel;
        }

        private Table CreateCenterPanel(Skin skin, TextButtonStyle baseButtonStyle)
        {
            var panel = new Table();
            panel.Pad(15);

            // Header - use 28pt font
            var header = new Label("MAGIC AUGMENTATION", _font28Style);
            panel.Add(header);
            panel.Row();

            // Magic slider label - use 22pt font
            var magicLabel = new Label("Magic Infusion", _font22Style);
            panel.Add(magicLabel);
            panel.Row();

            _magicSlider = new Slider(0f, 100f, 1f, false, skin);
            _magicSlider.OnChanged += value => {
                _currentMagic = value;
                UpdateMagicDisplay();
            };
            panel.Add(_magicSlider).SetMinWidth(400);
            panel.Row();

            _magicValueLabel = new Label("0", _font22Style);
            panel.Add(_magicValueLabel);
            panel.Row();

            // Risk display - use 22pt font
            _destabChanceLabel = new Label("Destabilisation: 0%", _font22Style);
            _destabChanceLabel.SetColor(new Color(255, 140, 0));
            panel.Add(_destabChanceLabel).Left();
            panel.Row();

            _catastrophicChanceLabel = new Label("Catastrophic: 0%", _font22Style);
            _catastrophicChanceLabel.SetColor(Color.Red);
            panel.Add(_catastrophicChanceLabel).Left();
            panel.Row();

            // Heat control label - use 22pt font
            var heatLabel = new Label("Heat Control", _font22Style);
            panel.Add(heatLabel);
            panel.Row();

            _heatSlider = new Slider(0f, 1500f, 10f, false, skin);
            _heatSlider.OnChanged += value => {
                _currentHeat = value;
                UpdateHeatDisplay();
            };
            panel.Add(_heatSlider).SetMinWidth(400);
            panel.Row();

            _heatValueLabel = new Label("800C", _font22Style);
            panel.Add(_heatValueLabel);
            panel.Row();

            // BEGIN PROCESS button - use our successfully loaded font
            var processButtonStyle = baseButtonStyle.Clone();
            // Replace the broken font with our working font
            processButtonStyle.Font = _font28Style.Font;
            processButtonStyle.FontColor = Color.White; // Make text visible
            
            var processButton = new AtlasTextButton("BEGIN PROCESS", processButtonStyle, Color.Black, new Vector2(2.5f, 2.5f), enableChecked: false);
            processButton.OnClicked += _ => BeginProcessing();
            panel.Add(processButton).SetMinWidth(400).SetMinHeight(80);

            return panel;
        }

        private Table CreateOutputPreviewPanel(Skin skin)
        {
            var panel = new Table();
            panel.Pad(15);

            // Header - use 28pt font
            var header = new Label("PROCESSING RESULTS", _font28Style);
            panel.Add(header);
            panel.Row();

            // Outcome label - use 28pt font, will be updated after processing
            _outcomeLabel = new Label("Ready to process", _font28Style);
            _outcomeLabel.SetColor(Color.Gray);
            panel.Add(_outcomeLabel).SetPadTop(10);
            panel.Row();

            // Store reference to output panel for dynamic updates
            _outputPanel = new Table();
            panel.Add(_outputPanel).Expand().Fill().Top();
            panel.Row();

            // Warning messages
            _warningMessagesLabel = new Label("", _font22Style);
            _warningMessagesLabel.SetColor(Color.Orange);
            _warningMessagesLabel.SetWrap(true);
            panel.Add(_warningMessagesLabel).SetPadTop(10).Fill();
            panel.Row();

            // Metrics display
            _metricsLabel = new Label("", _font22Style);
            _metricsLabel.SetWrap(true);
            panel.Add(_metricsLabel).SetPadTop(10).Fill();

            return panel;
        }

        private Table CreateMaterialDisplayPanel(MaterialInstance material, string title, Skin skin = null)
        {
            var panel = new Table();
            panel.Pad(10);
            panel.SetBackground(new PrimitiveDrawable(new Color(30, 30, 30, 180)));

            // Title
            var titleLabel = new Label(title, _font22Style);
            titleLabel.SetColor(Color.Gold);
            panel.Add(titleLabel).SetColspan(2);
            panel.Row().SetPadTop(5);

            if (material == null)
            {
                var noneLabel = new Label("None", _font22Style);
                noneLabel.SetColor(Color.Gray);
                panel.Add(noneLabel).SetColspan(2);
                return panel;
            }

            // Get MaterialDef for icon and display name
            MaterialDef materialDef = null;
            _defs?.TryGetMaterial(material.MaterialId, out materialDef);

            // Try to get sprite for icon using UIDrawableManager
            Sprite sprite = null;
            if (materialDef != null && !string.IsNullOrEmpty(materialDef.IconPath))
            {
                sprite = UIDrawableManager.GetSprite("Content/Images/UI/MaterialAtlas.atlas", materialDef.IconPath);
            }

            // Add icon or text placeholder
            if (sprite != null)
            {
                // Display icon image
                var iconImage = new Image();
                iconImage.SetScale(0.4f);
                iconImage.SetDrawable(new SpriteDrawable(sprite));
                panel.Add(iconImage).SetMinWidth(48).SetMinHeight(48).Top();
            }
            else
            {
                // Display text placeholder instead
                var iconText = new Label("[IMG]", _font22Style);
                iconText.SetColor(Color.Gray);
                panel.Add(iconText).SetMinWidth(48).SetMinHeight(48).Top();
            }
            
            // Material Details (right side)
            var detailsTable = new Table();
            
            // Material name
            var displayName = materialDef?.DisplayName ?? material.MaterialId.Value;
            var nameLabel = new Label(displayName, _font22Style);
            nameLabel.SetColor(Color.White);
            detailsTable.Add(nameLabel).Left();
            detailsTable.Row();

            // Properties - compact layout
            var propsTable = new Table();
            
            var qtyLabel = new Label($"Qty: {material.Quantity:F1}", _font22Style);
            propsTable.Add(qtyLabel).Left();
            propsTable.Row();

            var purityLabel = new Label($"Purity: {material.Purity:P0}", _font22Style);
            propsTable.Add(purityLabel).Left();
            propsTable.Row();

            var stateLabel = new Label($"{material.State}", _font22Style);
            propsTable.Add(stateLabel).Left();
            propsTable.Row();

            if (material.WarpedSeverity.HasValue)
            {
                var warpLabel = new Label($"WARPED: {material.WarpedSeverity.Value:P0}", _font22Style);
                warpLabel.SetColor(Color.Purple);
                propsTable.Add(warpLabel).Left();
                propsTable.Row();
            }
            
            detailsTable.Add(propsTable).Left().SetPadTop(3);
            
            panel.Add(detailsTable).Expand().Fill().Top().Left();

            return panel;
        }
        
        private Table CreateResourceBar(Skin skin, TextButtonStyle baseButtonStyle)
        {
            var table = new Table();
            table.Pad(10);

            // Resource labels - use 22pt font
            var manaLabel = new Label("Mana: 1345", _font22Style);
            table.Add(manaLabel);

            var essenceLabel = new Label("Essence: 62", _font22Style);
            table.Add(essenceLabel);

            table.Add().Expand();

            var backButton = new TextButton("Back", skin.Get<TextButtonStyle>());
            backButton.OnClicked += _ => _onBack();
            table.Add(backButton).SetMinWidth(120).SetMinHeight(35);

            return table;
        }

        private void UpdateAllDisplays()
        {
            UpdateInputDisplay();
            UpdateProcessDisplay();
            UpdateMagicDisplay();
            UpdateHeatDisplay();
            UpdateOutputDisplay();
        }

        private void UpdateInputDisplay()
        {
            // Now handled by UpdateMaterialDetailsDisplay
            UpdateMaterialDetailsDisplay();
        }

        private void UpdateProcessDisplay()
        {
            if (_currentRecipe == null) return;

            _processTypeLabel?.SetText($"{_currentRecipe.ProcessType} Process");
            
            // Update the heat/force range label based on process type
            if (_currentRecipe.ProcessType == ProcessType.Mechanical && _currentRecipe.MechanicalForceThreshold.HasValue)
            {
                var threshold = _currentRecipe.MechanicalForceThreshold.Value;
                _heatRangeLabel?.SetText($"Force Required: {threshold:F0}N");
            }
            else if (_currentRecipe.HeatWindow != null)
            {
                var window = _currentRecipe.HeatWindow;
                _heatRangeLabel?.SetText($"Heat: {window.H_min:F0}C - {window.H_max:F0}C");
            }
            else
            {
                _heatRangeLabel?.SetText("");
            }
        }

        private void UpdateMagicDisplay()
        {
            _magicValueLabel?.SetText($"Magic: {_currentMagic:F0}");

            var magicParams = MagicAugmentationParams.Default;
            var destabRisk = magicParams.ComputeDestabilisationRisk(_currentMagic);
            var catRisk = magicParams.ComputeCatastrophicRisk(_currentMagic);

            _destabChanceLabel?.SetText($"Destabilisation: {destabRisk:P1}");
            _catastrophicChanceLabel?.SetText($"Catastrophic: {catRisk:P2}");

            UpdateOutputDisplay();
        }

        private void UpdateHeatDisplay()
        {
            if (_currentRecipe != null && _currentRecipe.ProcessType == ProcessType.Mechanical)
            {
                _heatValueLabel?.SetText($"{_currentHeat:F0}N");
            }
            else
            {
                _heatValueLabel?.SetText($"{_currentHeat:F0}C");
            }
            UpdateOutputDisplay();
        }

        private void UpdateOutputDisplay()
        {
            // Show prediction based on first item in processing queue
            if (_processingQueue.Count == 0 || _currentRecipe == null)
            {
                // No items in queue - clear display
                return;
            }

            var firstMaterial = _processingQueue.First();
            
            if (firstMaterial == null) return;

            // Create request with appropriate settings based on process type
            var request = _currentRecipe.ProcessType == ProcessType.Mechanical
                ? new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Input: firstMaterial,
                    RecipeId: _currentRecipe.Id,
                    ForceSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic)
                : new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Input: firstMaterial,
                    RecipeId: _currentRecipe.Id,
                    HeatSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic);

            var metrics = _processingService.PredictOutcome(request, _defs);
            
            if (metrics != null)
            {
                var expectedYield = firstMaterial.Quantity * metrics.QualityFactor;
                var quality = MaterialQualityCalculator.GetQualityGrade(metrics.QualityFactor);
                var risk = _currentMagic > 50 ? "High" : _currentMagic > 20 ? "Moderate" : "Low";
                
                // Update would be done if we still had these labels
                // For now they're replaced by the output panel
            }
        }

        private void BeginProcessing()
        {
            if (_processingQueue.Count == 0)
            {
                Debug.Warn("Cannot process: Processing queue is empty");
                return;
            }

            if (_currentRecipe == null)
            {
                Debug.Warn("Cannot process: No recipe selected");
                return;
            }

            Debug.Log($"[BeginProcessing] Queue count before: {_processingQueue.Count}");
            Debug.Log($"[BeginProcessing] Inventory count before: {_materialInventory.Count}");

            // Get the first material from processing queue (now a full MaterialInstance)
            var materialToProcess = _processingQueue.First();
            
            if (materialToProcess == null)
            {
                Debug.Warn("Cannot process: Failed to get material from queue");
                return;
            }

            Debug.Log($"[BeginProcessing] Processing material: {materialToProcess.MaterialId.Value} qty:{materialToProcess.Quantity}");
            Debug.Log($"[BeginProcessing] Recipe: {_currentRecipe.DisplayName}");

            // Create request with appropriate settings based on process type
            var request = _currentRecipe.ProcessType == ProcessType.Mechanical
                ? new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Input: materialToProcess,
                    RecipeId: _currentRecipe.Id,
                    ForceSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic)
                : new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Input: materialToProcess,
                    RecipeId: _currentRecipe.Id,
                    HeatSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic);

            Debug.Log($"[BeginProcessing] Processing request created");

            var result = _processingService.Process(request, _defs);

            if (result == null)
            {
                Debug.Error("[BeginProcessing] Processing service returned null result!");
                return;
            }

            Debug.Log($"[BeginProcessing] Processing service returned result: {result.Outcome}");

            ShowProcessingResult(result);

            // Remove processed material from queue (first item)
            _processingQueue.RemoveAt(0);
            Debug.Log($"[BeginProcessing] Removed from queue, queue count after: {_processingQueue.Count}");
            UpdateProcessingQueueDisplay();

            // Add outputs back to inventory as full MaterialInstance objects to preserve properties
            var outputsCount = 0;
            if (result.PrimaryOutput != null)
            {
                _materialInventory.Add(result.PrimaryOutput);
                outputsCount++;
                Debug.Log($"[BeginProcessing] Added primary output: {result.PrimaryOutput.MaterialId.Value}");
            }

            if (result.WasteOutput != null)
            {
                _materialInventory.Add(result.WasteOutput);
                outputsCount++;
                Debug.Log($"[BeginProcessing] Added waste output: {result.WasteOutput.MaterialId.Value}");
            }

            if (result.ByproductOutput != null)
            {
                _materialInventory.Add(result.ByproductOutput);
                outputsCount++;
                Debug.Log($"[BeginProcessing] Added byproduct output: {result.ByproductOutput.MaterialId.Value}");
            }

            Debug.Log($"[BeginProcessing] Added {outputsCount} outputs to inventory");
            Debug.Log($"[BeginProcessing] Inventory count after outputs: {_materialInventory.Count}");

            // Consolidate outputs with existing inventory
            ConsolidateInventory();
            Debug.Log($"[BeginProcessing] Inventory count after consolidation: {_materialInventory.Count}");

            UpdateInventoryDisplay();
            UpdateAllDisplays();
            
            Debug.Log("[BeginProcessing] Complete");
        }

        private void ShowProcessingResult(Stage1ProcessResult result)
        {
            _lastProcessingResult = result;

            // Update outcome label with color coding
            var outcomeText = result.Outcome switch
            {
                ProcessOutcome.Success => "SUCCESS",
                ProcessOutcome.Destabilised => "DESTABILISED",
                ProcessOutcome.Catastrophic => "CATASTROPHIC FAILURE",
                ProcessOutcome.FailedInputPreserved => "FAILED (Input Preserved)",
                ProcessOutcome.FailedInputRuined => "FAILED (Input Ruined)",
                _ => "UNKNOWN OUTCOME"
            };

            var outcomeColor = result.Outcome switch
            {
                ProcessOutcome.Success => Color.LimeGreen,
                ProcessOutcome.Destabilised => Color.Purple,
                ProcessOutcome.Catastrophic => Color.Red,
                ProcessOutcome.FailedInputPreserved => Color.Orange,
                ProcessOutcome.FailedInputRuined => Color.DarkRed,
                _ => Color.Gray
            };

            _outcomeLabel?.SetText(outcomeText);
            _outcomeLabel?.SetColor(outcomeColor);

            // Clear and rebuild output panel
            _outputPanel?.ClearChildren();

            if (_outputPanel != null)
            {
                // Create three material display panels
                _primaryOutputPanel = CreateMaterialDisplayPanel(result.PrimaryOutput, "PRIMARY OUTPUT");
                _outputPanel.Add(_primaryOutputPanel).Fill().SetPadBottom(5);
                _outputPanel.Row();

                _wasteOutputPanel = CreateMaterialDisplayPanel(result.WasteOutput, "WASTE");
                _outputPanel.Add(_wasteOutputPanel).Fill().SetPadBottom(5);
                _outputPanel.Row();

                _byproductOutputPanel = CreateMaterialDisplayPanel(result.ByproductOutput, "BYPRODUCT");
                _outputPanel.Add(_byproductOutputPanel).Fill();
            }

            // Update warning messages
            if (result.WarningMessages != null && result.WarningMessages.Count > 0)
            {
                var warningsText = "WARNINGS:\n" + string.Join("\n", result.WarningMessages);
                _warningMessagesLabel?.SetText(warningsText);
            }
            else
            {
                _warningMessagesLabel?.SetText("");
            }

            // Update metrics display
            if (result.Metrics != null)
            {
                var metricsText = $"METRICS:\n" +
                    $"Quality Factor: {result.Metrics.QualityFactor:F3}\n" +
                    $"Yield Factor: {result.Metrics.YieldFactor:F3}\n" +
                    $"Actual Heat: {result.Metrics.ActualHeat:F1}C\n" +
                    $"Destab Risk: {result.Metrics.DestabilisationRisk:P1}\n" +
                    $"Catastrophic Risk: {result.Metrics.CatastrophicRisk:P2}\n" +
                    $"Magic Benefit: {result.Metrics.MagicBenefitApplied:F2}\n" +
                    $"Modifiers Affected: {result.Metrics.ModifiersAffected}\n" +
                    $"Variance Roll: {result.Metrics.VarianceRoll:F3}";
                _metricsLabel?.SetText(metricsText);
            }
            else
            {
                _metricsLabel?.SetText("");
            }

            Debug.Log($"Processing Result: {outcomeText}");
        }

        private void UpdateInventoryDisplay()
        {
            if (_inventoryListBoxWidget == null) return;

            var items = new List<string>();
            
            // Group by material ID for organization
            var grouped = _materialInventory.GroupBy(m => m.MaterialId).OrderBy(g => g.Key.Value);
            
            foreach (var group in grouped)
            {
                if (_defs.TryGetMaterial(group.Key, out var materialDef))
                {
                    // Sort by tier (desc), then purity (desc) for consistent presentation
                    foreach (var instance in group.OrderByDescending(m => m.ProcessedTier)
                                                  .ThenByDescending(m => m.Purity))
                    {
                        // Create clean display: Material | T#P#% State x#qty
                        var stateStr = instance.State.ToString().Substring(0, 1).ToUpper(); // S, L, G, P
                        var displayText = $"{materialDef.DisplayName} | T{instance.ProcessedTier} P{instance.Purity:P0} {stateStr} x{instance.Quantity:F0}";
                        items.Add(displayText);
                    }
                }
            }
            
            _inventoryListBoxWidget.SetItems(items);
        }

        private void UpdateProcessingQueueDisplay()
        {
            if (_processingQueueListBoxWidget == null) return;

            var items = new List<string>();
            
            // Show each queued material with its properties - already consolidated
            foreach (var instance in _processingQueue.OrderByDescending(m => m.ProcessedTier)
                                                     .ThenByDescending(m => m.Purity))
            {
                if (_defs.TryGetMaterial(instance.MaterialId, out var materialDef))
                {
                    var stateStr = instance.State.ToString().Substring(0, 1).ToUpper();
                    var displayText = $"{materialDef.DisplayName} | T{instance.ProcessedTier} P{instance.Purity:P0} {stateStr} x{instance.Quantity:F0}";
                    items.Add(displayText);
                }
            }
            
            _processingQueueListBoxWidget.SetItems(items);
        }

        private void OnInventoryItemSelected(string selectedItem)
        {
            // Find the matching material instance from display text
            // Display format: "MaterialName | T{Tier} P{Purity}% S x{Qty}"
            
            var pipeIndex = selectedItem.IndexOf('|');
            if (pipeIndex < 0) return;

            var materialName = selectedItem.Substring(0, pipeIndex).Trim();
            
            // Parse tier and purity from the display text
            // Format: "MaterialName | T{Tier} P{Purity}% S x{Qty}"
            var afterPipe = selectedItem.Substring(pipeIndex + 1).Trim();
            var parts = afterPipe.Split(' ');
            
            int? parsedTier = null;
            double? parsedPurity = null;
            
            foreach (var part in parts)
            {
                if (part.StartsWith("T") && int.TryParse(part.Substring(1), out var tier))
                {
                    parsedTier = tier;
                }
                if (part.StartsWith("P") && part.EndsWith("%"))
                {
                    var purityStr = part.Substring(1, part.Length - 2); // Remove "P" and "%"
                    if (double.TryParse(purityStr, out var purity))
                    {
                        parsedPurity = purity / 100.0; // Convert percentage back to decimal
                    }
                }
            }
            
            // Find the material def to get ID
            if (_defs is StubDefinitionStore stubStore)
            {
                var materials = stubStore.GetAllMaterials();
                var materialDef = materials?.FirstOrDefault(m => m.DisplayName == materialName);
                
                if (materialDef != null)
                {
                    _selectedMaterialId = materialDef.Id;
                    
                    // Find the exact matching instance with this material ID, tier, and purity
                    MaterialInstance matchingInstance = null;
                    
                    if (parsedTier.HasValue && parsedPurity.HasValue)
                    {
                        // Find the instance with matching tier and purity (with tolerance)
                        const double purityTolerance = 0.001; // 0.1% tolerance
                        matchingInstance = _materialInventory.FirstOrDefault(m => 
                            m.MaterialId == materialDef.Id &&
                            m.ProcessedTier == parsedTier.Value &&
                            Math.Abs(m.Purity - parsedPurity.Value) < purityTolerance);
                    }
                    
                    // Fallback to first instance if parsing failed
                    if (matchingInstance == null)
                    {
                        matchingInstance = _materialInventory.FirstOrDefault(m => m.MaterialId == materialDef.Id);
                    }
                    
                    if (matchingInstance != null)
                    {
                        _selectedMaterialInstance = matchingInstance;
                        _currentInput = matchingInstance;
                        
                        // Load recipe and update displays
                        LoadRecipeForMaterial(_selectedMaterialId);
                        UpdateMaterialDetailsDisplay();
                    }
                }
            }
        }

        private void AddMaterialToProcessing(double amount)
        {
            if (_selectedMaterialId == null || _selectedMaterialInstance == null) return;

            // Find how many total instances of this material we have available
            var availableInstances = _materialInventory
                .Where(m => m.MaterialId == _selectedMaterialId)
                .ToList();
            
            if (availableInstances.Count == 0) return;

            double totalAvailableQty = availableInstances.Sum(m => m.Quantity);
            var amountToAdd = Math.Min(amount, totalAvailableQty);
            
            if (amountToAdd <= 0) return;

            Debug.Log($"[AddMaterialToProcessing] Adding {amountToAdd} of {_selectedMaterialId.Value}");

            // Remove materials from inventory starting with the selected instance
            double remainingToRemove = amountToAdd;
            
            foreach (var instance in availableInstances)
            {
                if (remainingToRemove <= 0) break;

                if (instance.Quantity <= remainingToRemove)
                {
                    // Remove entire instance
                    remainingToRemove -= instance.Quantity;
                    _materialInventory.Remove(instance);
                    _processingQueue.Add(instance);
                    Debug.Log($"[AddMaterialToProcessing] Queued entire stack: qty={instance.Quantity}");
                }
                else
                {
                    // Partial removal - split instance
                    var queuedInstance = instance with { Quantity = remainingToRemove };
                    _processingQueue.Add(queuedInstance);
                    
                    // Update inventory instance with remaining quantity
                    var idx = _materialInventory.IndexOf(instance);
                    _materialInventory[idx] = instance with { Quantity = instance.Quantity - remainingToRemove };
                    Debug.Log($"[AddMaterialToProcessing] Queued partial: qty={remainingToRemove}, remaining in inventory: {instance.Quantity - remainingToRemove}");
                    remainingToRemove = 0;
                }
            }

            Debug.Log($"[AddMaterialToProcessing] Queue now contains {_processingQueue.Count} items");
            UpdateInventoryDisplay();
            UpdateProcessingQueueDisplay();
            UpdateMaterialDetailsDisplay();
        }

        private void ClearProcessingQueue()
        {
            // Return all materials from processing queue back to inventory
            foreach (var instance in _processingQueue)
            {
                _materialInventory.Add(instance);
            }

            _processingQueue.Clear();
            UpdateInventoryDisplay();
            UpdateProcessingQueueDisplay();
        }

        private MaterialInstance CreateMaterialInstance(DefinitionId materialId, double quantity, MaterialState? overrideState = null)
        {
            if (!_defs.TryGetMaterial(materialId, out var materialDef))
            {
                return null;
            }

            var baseProps = materialDef.BaseProps;
            
            // Use override state if provided (e.g., from recipe output), otherwise default to Solid
            var materialState = overrideState ?? MaterialState.Solid;
            
            return new MaterialInstance(
                MaterialId: materialId,
                State: materialState,
                Quantity: quantity,
                Purity: 0.85,
                ProcessedTier: 0,
                Tags: ProcessingTag.None,
                EffectiveProps: new ProcessedMaterialProps(
                    Density: baseProps.Density,
                    StructuralStrength: baseProps.StructuralStrength * 100.0,
                    Durability: baseProps.Durability * 100.0,
                    Flexibility: baseProps.Flexibility * 100.0,
                    MagicalAffinity: baseProps.MagicalAffinity * 100.0,
                    MagicalConductivity: baseProps.MagicalConductivity * 100.0,
                    Stability: baseProps.Stability,
                    InherentEssence: baseProps.InherentEssence
                ),
                WarpedSeverity: null
            );
        }

        private void UpdateMaterialDetailsDisplay()
        {
            if (_currentInput == null || _selectedMaterialId == null) return;

            // Get MaterialDef for display name
            MaterialDef materialDef = null;
            _defs?.TryGetMaterial(_selectedMaterialId, out materialDef);
            
            var displayName = materialDef?.DisplayName ?? _selectedMaterialId.Value;
            _materialNameLabel?.SetText(displayName);
            
            // Count available quantity from all instances of this material
            var availableQty = _materialInventory
                .Where(m => m.MaterialId == _selectedMaterialId)
                .Sum(m => m.Quantity);
            
            _purityLabel?.SetText($"Purity: {_currentInput.Purity:P0}");
            _stateLabel?.SetText($"State: {_currentInput.State}");
            _quantityLabel?.SetText($"Available: {availableQty:F1}");
            _stabilityLabel?.SetText($"Stability: {_currentInput.EffectiveProps.Stability:F0}%");
            _essenceLabel?.SetText($"Essence: {_currentInput.EffectiveProps.InherentEssence:F1}");
            
            // Update material icon
            UpdateMaterialIcon(materialDef);
        }

        private void UpdateMaterialIcon(MaterialDef materialDef)
        {
            if (_materialIconImage == null) return;

            if (materialDef != null && !string.IsNullOrEmpty(materialDef.IconPath))
            {
                var sprite = UIDrawableManager.GetSprite("Content/Images/UI/MaterialAtlas.atlas", materialDef.IconPath);
                if (sprite != null)
                {
                    _materialIconImage.SetDrawable(new SpriteDrawable(sprite));
                }
                else
                {
                    // Clear drawable if sprite not found
                    _materialIconImage.SetDrawable(null);
                }
            }
            else
            {
                // Clear drawable if no icon path
                _materialIconImage.SetDrawable(null);
            }
        }

        private void ConsolidateInventory()
        {
            // Use custom equality comparer for floating-point tolerance
            var comparer = new MaterialStackKeyEqualityComparer();
            
            // Group materials by their properties (everything except Quantity)
            var grouped = _materialInventory
                .GroupBy(m => new MaterialStackKey(
                    m.MaterialId,
                    m.State,
                    m.Purity,
                    m.ProcessedTier,
                    m.Tags,
                    m.WarpedSeverity),
                comparer)
                .ToList();

            // Rebuild inventory with consolidated stacks
            _materialInventory.Clear();
            
            foreach (var group in grouped)
            {
                var totalQuantity = group.Sum(m => m.Quantity);
                var firstInstance = group.First();
                
                // Create a single consolidated instance with combined quantity
                var consolidatedInstance = firstInstance with { Quantity = totalQuantity };
                _materialInventory.Add(consolidatedInstance);
            }
            
            Debug.Log($"Inventory consolidated: {_materialInventory.Count} stacks");
        }

        // Helper record for grouping materials by property values
        private record MaterialStackKey(
            DefinitionId MaterialId,
            MaterialState State,
            double Purity,
            int ProcessedTier,
            ProcessingTag Tags,
            double? WarpedSeverity)
        {
            public override int GetHashCode()
            {
                unchecked
                {
                    var hash = 17;
                    hash = hash * 31 + MaterialId.GetHashCode();
                    hash = hash * 31 + State.GetHashCode();
                    // Round purity to 4 decimal places for hashing to handle floating point precision
                    hash = hash * 31 + Math.Round(Purity, 4).GetHashCode();
                    hash = hash * 31 + ProcessedTier.GetHashCode();
                    hash = hash * 31 + Tags.GetHashCode();
                    // Round warped severity to 4 decimal places if it has a value
                    hash = hash * 31 + (WarpedSeverity.HasValue ? Math.Round(WarpedSeverity.Value, 4).GetHashCode() : 0);
                    return hash;
                }
            }
        }

        // Custom equality comparer for MaterialStackKey with floating-point tolerance
        private class MaterialStackKeyEqualityComparer : IEqualityComparer<MaterialStackKey>
        {
            private const double Tolerance = 0.0001; // 0.01% tolerance

            public bool Equals(MaterialStackKey x, MaterialStackKey y)
            {
                if (x == null && y == null) return true;
                if (x == null || y == null) return false;

                return x.MaterialId == y.MaterialId &&
                       x.State == y.State &&
                       Math.Abs(x.Purity - y.Purity) < Tolerance &&
                       x.ProcessedTier == y.ProcessedTier &&
                       x.Tags == y.Tags &&
                       EqualNullableDouble(x.WarpedSeverity, y.WarpedSeverity);
            }

            public int GetHashCode(MaterialStackKey obj)
            {
                return obj.GetHashCode();
            }

            private static bool EqualNullableDouble(double? a, double? b)
            {
                if (a == null && b == null) return true;
                if (a == null || b == null) return false;
                return Math.Abs(a.Value - b.Value) < Tolerance;
            }
        }
    }
}
