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
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    public class ProcessingScene : BaseScene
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
        
        // Debug system
        private DebugVisualizationConfig _debugConfig;
        private Dictionary<string, Table> _debugTables;
        private Label _debugOverlayLabel;
        
        // UI Elements
        private InventoryTableComponent _inventoryTableComponent;
        private InventoryTableComponent _processingQueueTableComponent;
        private Dictionary<string, MaterialDef> _materialLookup;
        private SelectBox<string> _processTypeSelectBox;
        private Dictionary<string, ProcessType> _processTypeLookup;
        private Image _materialIconImage;
        private FancyLabel _materialNameLabel;

        private FancyLabel _processTypeLabel;
        private FancyLabel _heatRangeLabel;
        private FancyLabel _optimalHeatLabel;
        private FancyLabel _requiredStateLabel;
        private FancyLabel _minTierLabel;
        private FancyLabel _stabilityIncreaseLabel;
        private FancyLabel _extractionEfficiencyLabel;

        private Slider _magicSlider;
        private Label _magicValueLabel;
        private Label _destabChanceLabel;
        private Label _catastrophicChanceLabel;
        private Label _potentialModifiersLabel;
        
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
            
            // Initialize debug configuration
            _debugConfig = new DebugVisualizationConfig();
            _debugTables = new Dictionary<string, Table>();
            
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

        /// <summary>
        /// Wraps a panel Table in a Stack with an overlapping header bar.
        /// The header sits on top of the panel's top border, top-aligned, centered, ~75% width, 30px tall.
        /// </summary>
        private Stack WrapWithHeader(Table panel, string title)
        {
            var stack = new Stack();

            // Panel fills the entire stack area
            stack.Add(panel);

            // Header overlay — aligns header bar to top-center, ~75% width via 8-column grid
            var headerOverlay = new Table();
            headerOverlay.Top();

            // First row: 8 invisible cells to establish 8 equal-width columns
            for (var i = 0; i < 8; i++)
                headerOverlay.Add(new Table()).SetExpandX().SetMinHeight(0).SetMaxHeight(0);
            headerOverlay.Row();

            // Second row: spacer (col 0) | header spanning 6 cols (75%) | spacer (col 7)
            var bg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            bg.MinHeight = 30;

            var headerBar = new Table();
            headerBar.SetBackground(bg);

            var headerLabel = new Label(title, _font22Style);
            headerLabel.SetColor(Color.Gold);
            headerBar.Add(headerLabel).Center().Expand();

            headerOverlay.Add(new Table()).SetMinHeight(30); // left spacer col 0
            headerOverlay.Add(headerBar).SetColspan(6).SetMinHeight(30).SetMaxHeight(30).Fill();
            headerOverlay.Add(new Table()).SetMinHeight(30); // right spacer col 7

            stack.Add(headerOverlay);

            return stack;
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(
                _forgeAtlas, 
                fontIndex: 1, 
                renderLayer: 999,
                backgroundTexturePath: "Images/UI/ProcessingBackground");

            var stage = ui.Stage;
            var baseSkin = ui.Skin;
            var baseButtonStyle = ui.ButtonStyle;

            // Create GameSkin for modern UI components
            var gameSkin = CustomSkinHelper.CreateGameSkin(Core.Content);

            // Shared 9-slice drawables
            var mainBorder = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);
            var innerBorder = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);

            // Main container
            var mainTable = stage.AddElement(new Table());
            mainTable.SetFillParent(true);
            mainTable.Top();
            RegisterDebugTable("MainLayout", mainTable);

            // ===== TITLE =====
            mainTable.Add(new Label("MATERIAL PROCESSING", _font48Style));
            mainTable.Row().SetPadTop(10);

            // ===== TOP ROW: [Inventory] [Material Processing Config] =====
            var topRow = new Table();

            var inventoryBox = CreateInventoryBox(gameSkin, mainBorder, baseSkin);
            topRow.Add(WrapWithHeader(inventoryBox, "INVENTORY")).Expand().Fill();

            var configBox = CreateMaterialProcessingConfigBox(baseSkin, gameSkin, mainBorder);
            topRow.Add(WrapWithHeader(configBox, "MATERIAL PROCESSING CONFIG")).Expand().Fill().SetPadLeft(10);

            mainTable.Add(topRow).Expand().Fill();
            mainTable.Row().SetPadTop(5);

            // ===== BOTTOM ROW: [Processing Queue] [Magic Augmentation] [Processing Results] =====
            var bottomRow = new Table();

            var queueBox = CreateProcessingQueueBox(gameSkin, mainBorder);
            RegisterDebugTable("ProcessingQueue", queueBox);
            bottomRow.Add(WrapWithHeader(queueBox, "PROCESSING QUEUE")).Expand().Fill();

            var magicBox = CreateMagicAugmentationBox(baseSkin, baseButtonStyle, mainBorder);
            RegisterDebugTable("CenterPanel", magicBox);
            bottomRow.Add(WrapWithHeader(magicBox, "MAGIC AUGMENTATION")).Expand().Fill().SetPadLeft(10);

            var resultsBox = CreateProcessingResultsBox(baseSkin, mainBorder, innerBorder);
            RegisterDebugTable("OutputPanel", resultsBox);
            bottomRow.Add(WrapWithHeader(resultsBox, "PROCESSING RESULTS")).Expand().Fill().SetPadLeft(10);

            mainTable.Add(bottomRow).Expand().Fill();
            mainTable.Row();

            // ===== RESOURCE BAR =====
            var resourceBar = CreateResourceBar(baseSkin, baseButtonStyle);
            RegisterDebugTable("ResourceBar", resourceBar);
            mainTable.Add(resourceBar).Fill().SetMinHeight(40);

            // Debug overlay
            var debugOverlayTable = stage.AddElement(new Table());
            debugOverlayTable.Top().Right();
            debugOverlayTable.Pad(10);
            _debugOverlayLabel = new Label("DEBUG: All", _font22Style);
            _debugOverlayLabel.SetColor(Color.Yellow);
            debugOverlayTable.Add(_debugOverlayLabel);

            UpdateAllDisplays();
            UpdateDebugVisuals();
        }

        private Table CreateInventoryBox(GameSkin gameSkin, NinePatchDrawable border, Skin baseSkin)
        {
            var box = new Table();
            box.Pad(15);
            if (border != null) box.SetBackground(border);

            _inventoryTableComponent = new InventoryTableComponent(_defs);
            _inventoryTableComponent.OnItemSelected += (material) => {
                OnInventoryItemSelected(material);
            };

            var inventoryTable = _inventoryTableComponent.Build(gameSkin);
            RegisterDebugTable("InventoryTable", inventoryTable);
            box.Add(inventoryTable).Fill().Expand();
            box.Row().SetPadTop(5);

            // Add material buttons underneath inventory
            var smallButtonStyle = baseSkin.Get<TextButtonStyle>().Clone();
            smallButtonStyle.Font = _font22Style.Font;
            smallButtonStyle.FontColor = Color.White;

            var buttonTable = new Table();
            buttonTable.Pad(5);

            var add1Button = new AtlasTextButton("+1", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add1Button.OnClicked += _ => AddMaterialToProcessing(1);
            buttonTable.Add(add1Button).SetMinWidth(55).SetMinHeight(30).SetMaxHeight(30).SetPadRight(5);

            var add10Button = new AtlasTextButton("+10", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add10Button.OnClicked += _ => AddMaterialToProcessing(10);
            buttonTable.Add(add10Button).SetMinWidth(55).SetMinHeight(30).SetMaxHeight(30).SetPadRight(5);

            var add100Button = new AtlasTextButton("+100", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add100Button.OnClicked += _ => AddMaterialToProcessing(100);
            buttonTable.Add(add100Button).SetMinWidth(55).SetMinHeight(30).SetMaxHeight(30).SetPadRight(5);

            var add1000Button = new AtlasTextButton("+1K", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add1000Button.OnClicked += _ => AddMaterialToProcessing(1000);
            buttonTable.Add(add1000Button).SetMinWidth(55).SetMinHeight(30).SetMaxHeight(30).SetPadRight(5);

            var add10000Button = new AtlasTextButton("+10K", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add10000Button.OnClicked += _ => AddMaterialToProcessing(10000);
            buttonTable.Add(add10000Button).SetMinWidth(55).SetMinHeight(30).SetMaxHeight(30).SetPadRight(5);

            var clearButton = new AtlasTextButton("Clear", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            clearButton.OnClicked += _ => ClearProcessingQueue();
            buttonTable.Add(clearButton).SetMinWidth(55).SetMinHeight(30).SetMaxHeight(30);

            box.Add(buttonTable).Left().SetMaxHeight(40);

            UpdateInventoryDisplay();
            return box;
        }

        private Table CreateMaterialProcessingConfigBox(Skin skin, GameSkin gameSkin, NinePatchDrawable border)
        {
            var box = new Table();
            box.Pad(20);
            if (border != null) box.SetBackground(border);

            // Two-column layout: left = process config, right = material icon
            var contentRow = new Table();

            // -- Left column: process selection and details --
            var leftCol = new Table();

            var selectProcessLabel = new FancyLabel("Select Process", gameSkin);
            leftCol.Add(selectProcessLabel).Left();
            leftCol.Row().SetPadTop(5);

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

            leftCol.Add(_processTypeSelectBox).SetMinWidth(200).Left();
            leftCol.Row().SetPadTop(5);

            _processTypeLabel = new FancyLabel("Thermal Processing", gameSkin);
            leftCol.Add(_processTypeLabel).Left();
            leftCol.Row();

            _heatRangeLabel = new FancyLabel("Heat: 600C - 1200C", gameSkin);
            leftCol.Add(_heatRangeLabel).Left();
            leftCol.Row();

            _optimalHeatLabel = new FancyLabel("Optimal Heat: --", gameSkin);
            leftCol.Add(_optimalHeatLabel).Left();
            leftCol.Row();

            _requiredStateLabel = new FancyLabel("Needed State: --", gameSkin);
            leftCol.Add(_requiredStateLabel).Left();
            leftCol.Row();

            _minTierLabel = new FancyLabel("Minimum Tier Required: --", gameSkin);
            leftCol.Add(_minTierLabel).Left();
            leftCol.Row();

            _stabilityIncreaseLabel = new FancyLabel("", gameSkin);
            leftCol.Add(_stabilityIncreaseLabel).Left();
            leftCol.Row();

            _extractionEfficiencyLabel = new FancyLabel("", gameSkin);
            leftCol.Add(_extractionEfficiencyLabel).Left();

            leftCol.Row();
            leftCol.Add().Expand();

            contentRow.Add(leftCol).Expand().Fill().Top().Left();

            // -- Right column: material name + icon --
            var rightCol = new Table();

            _materialNameLabel = new FancyLabel("None Selected", gameSkin);
            rightCol.Add(_materialNameLabel).Center();
            rightCol.Row().SetPadTop(5);

            _materialIconImage = new Image();
            _materialIconImage.SetScale(0.5f);
            rightCol.Add(_materialIconImage).SetMinWidth(64).SetMinHeight(64).Center();

            contentRow.Add(rightCol).Top().Right();

            box.Add(contentRow).Expand().Fill();

            RegisterDebugTable("MaterialProcessingConfig", box);
            return box;
        }

        private Table CreateMagicAugmentationBox(Skin skin, TextButtonStyle baseButtonStyle, NinePatchDrawable border)
        {
            var box = new Table();
            box.Pad(15);
            if (border != null) box.SetBackground(border);

            var magicLabel = new Label("Magic Infusion", _font22Style);
            box.Add(magicLabel);
            box.Row();

            _magicSlider = new Slider(0f, 100f, 1f, false, skin);
            _magicSlider.OnChanged += value => {
                _currentMagic = value;
                UpdateMagicDisplay();
            };
            box.Add(_magicSlider).SetMinWidth(300);
            box.Row();

            _magicValueLabel = new Label("0", _font22Style);
            box.Add(_magicValueLabel);
            box.Row();

            _destabChanceLabel = new Label("Destabilisation: 0%", _font22Style);
            _destabChanceLabel.SetColor(new Color(255, 140, 0));
            box.Add(_destabChanceLabel).Left();
            box.Row();

            _catastrophicChanceLabel = new Label("Catastrophic: 0%", _font22Style);
            _catastrophicChanceLabel.SetColor(Color.Red);
            box.Add(_catastrophicChanceLabel).Left();
            box.Row();

            _potentialModifiersLabel = new Label("Potential Modifiers: 0", _font22Style);
            box.Add(_potentialModifiersLabel).Left();
            box.Row().SetPadTop(10);

            var heatLabel = new Label("Heat Control", _font22Style);
            box.Add(heatLabel);
            box.Row();

            _heatSlider = new Slider(0f, 1500f, 10f, false, skin);
            _heatSlider.OnChanged += value => {
                _currentHeat = value;
                UpdateHeatDisplay();
            };
            box.Add(_heatSlider).SetMinWidth(300);
            box.Row();

            _heatValueLabel = new Label("800C", _font22Style);
            box.Add(_heatValueLabel);

            box.Row();
            box.Add().Expand();

            // Begin Processing button at the bottom
            box.Row().SetPadTop(10);
            var processButtonStyle = baseButtonStyle.Clone();
            processButtonStyle.Font = _font22Style.Font;
            processButtonStyle.FontColor = Color.White;

            var processButton = new AtlasTextButton("Begin Processing", processButtonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
            processButton.OnClicked += _ => BeginProcessing();
            box.Add(processButton).SetMinWidth(200).SetMinHeight(40).SetMaxHeight(40);

            return box;
        }

        private Table CreateProcessingQueueBox(GameSkin gameSkin, NinePatchDrawable border)
        {
            var box = new Table();
            box.Pad(15);
            if (border != null) box.SetBackground(border);

            _processingQueueTableComponent = new InventoryTableComponent(_defs);
            _processingQueueTableComponent.OnItemSelected += (material) => { };

            var queueTable = _processingQueueTableComponent.Build(gameSkin);
            box.Add(queueTable).Fill().Expand();

            return box;
        }

        private Table CreateProcessingResultsBox(Skin skin, NinePatchDrawable border, NinePatchDrawable innerBorder)
        {
            var box = new Table();
            box.Pad(15);
            if (border != null) box.SetBackground(border);

            _outcomeLabel = new Label("Ready to process", _font22Style);
            _outcomeLabel.SetColor(Color.Gray);
            box.Add(_outcomeLabel).Left();
            box.Row().SetPadTop(10);

            // Two inner panels side by side: Output | Metrics
            var innerRow = new Table();

            // Output panel (inner border)
            _outputPanel = new Table();
            _outputPanel.Pad(10);
            if (innerBorder != null) _outputPanel.SetBackground(innerBorder);

            var outputTitle = new Label("Output", _font22Style);
            outputTitle.SetColor(Color.Gold);
            _outputPanel.Add(outputTitle).Left();
            _outputPanel.Row().SetPadTop(5);

            _warningMessagesLabel = new Label("", _font22Style);
            _warningMessagesLabel.SetColor(Color.Orange);
            _warningMessagesLabel.SetWrap(true);
            _outputPanel.Add(_warningMessagesLabel).Fill().Expand();

            innerRow.Add(_outputPanel).Expand().Fill();

            // Metrics panel (inner border)
            var metricsPanel = new Table();
            metricsPanel.Pad(10);
            if (innerBorder != null) metricsPanel.SetBackground(innerBorder);

            var metricsTitle = new Label("Metrics", _font22Style);
            metricsTitle.SetColor(Color.Gold);
            metricsPanel.Add(metricsTitle).Left();
            metricsPanel.Row().SetPadTop(5);

            _metricsLabel = new Label("", _font22Style);
            _metricsLabel.SetWrap(true);
            metricsPanel.Add(_metricsLabel).Fill().Expand();

            innerRow.Add(metricsPanel).Expand().Fill().SetPadLeft(10);

            box.Add(innerRow).Expand().Fill();

            return box;
        }

        private Table CreateMaterialDisplayPanel(MaterialInstance material, string title, Skin skin = null)
        {
            var panel = new Table();
            panel.Pad(10);
            var matDisplayBg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            if (matDisplayBg != null)
                panel.SetBackground(matDisplayBg);
            else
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

            var tierLabel = new Label($"Tier: {material.ProcessedTier}", _font22Style);
            propsTable.Add(tierLabel).Left();
            propsTable.Row();

            var stabilityLabel = new Label($"Stability: {material.EffectiveProps.Stability:F0}%", _font22Style);
            propsTable.Add(stabilityLabel).Left();
            propsTable.Row();

            var essenceLabel = new Label($"Essence: {material.EffectiveProps.InherentEssence:F1}", _font22Style);
            propsTable.Add(essenceLabel).Left();
            propsTable.Row();

            // Tags
            if (material.Tags != ProcessingTag.None)
            {
                var tagsLabel = new Label($"Tags: {material.Tags}", _font22Style);
                tagsLabel.SetColor(Color.LightBlue);
                propsTable.Add(tagsLabel).Left();
                propsTable.Row();
            }

            if (material.WarpedSeverity.HasValue)
            {
                var warpLabel = new Label($"WARPED: {material.WarpedSeverity.Value:P0}", _font22Style);
                warpLabel.SetColor(Color.Purple);
                propsTable.Add(warpLabel).Left();
                propsTable.Row();
            }

            // Effective Properties
            var props = material.EffectiveProps;
            var effectivePropsTable = new Table();

            var densityLabel = new Label($"Density: {props.Density:F1}", _font22Style);
            effectivePropsTable.Add(densityLabel).Left();
            effectivePropsTable.Row();

            var strengthLabel = new Label($"Strength: {props.StructuralStrength:F1}", _font22Style);
            effectivePropsTable.Add(strengthLabel).Left();
            effectivePropsTable.Row();

            var durabilityLabel = new Label($"Durability: {props.Durability:F1}", _font22Style);
            effectivePropsTable.Add(durabilityLabel).Left();
            effectivePropsTable.Row();

            var flexLabel = new Label($"Flexibility: {props.Flexibility:F1}", _font22Style);
            effectivePropsTable.Add(flexLabel).Left();
            effectivePropsTable.Row();

            var affinityLabel = new Label($"Magic Affinity: {props.MagicalAffinity:F1}", _font22Style);
            effectivePropsTable.Add(affinityLabel).Left();
            effectivePropsTable.Row();

            var conductLabel = new Label($"Magic Conductivity: {props.MagicalConductivity:F1}", _font22Style);
            effectivePropsTable.Add(conductLabel).Left();

            propsTable.Add(effectivePropsTable).Left().SetPadTop(3);
            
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

            // Back button - match Begin Process button styling
            var backButtonStyle = baseButtonStyle.Clone();
            backButtonStyle.Font = _font22Style.Font;
            backButtonStyle.FontColor = Color.White;
            
            var backButton = new TextButton("Back", backButtonStyle);
            backButton.OnClicked += _ => _onBack();
            table.Add(backButton).SetMinWidth(100).SetMinHeight(40);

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
                _optimalHeatLabel?.SetText("");
            }
            else if (_currentRecipe.HeatWindow != null)
            {
                var window = _currentRecipe.HeatWindow;
                _heatRangeLabel?.SetText($"Heat: {window.H_min:F0}C - {window.H_max:F0}C");
                _optimalHeatLabel?.SetText($"Optimal Heat: {window.H_opt:F0}C");
            }
            else
            {
                _heatRangeLabel?.SetText("");
                _optimalHeatLabel?.SetText("");
            }

            _requiredStateLabel?.SetText($"Needed State: {_currentRecipe.RequiredInputState}");
            _minTierLabel?.SetText($"Minimum Tier Required: {_currentRecipe.MinProcessedTier}");

            if (_currentRecipe.StabilityIncrease.HasValue)
                _stabilityIncreaseLabel?.SetText($"Stability Benefit: +{_currentRecipe.StabilityIncrease.Value:F1}%");
            else
                _stabilityIncreaseLabel?.SetText("");

            if (_currentRecipe.ExtractionEfficiency.HasValue)
                _extractionEfficiencyLabel?.SetText($"Extraction Efficiency: {_currentRecipe.ExtractionEfficiency.Value:P0}");
            else
                _extractionEfficiencyLabel?.SetText("");
        }

        private void UpdateMagicDisplay()
        {
            _magicValueLabel?.SetText($"Magic: {_currentMagic:F0}");

            var magicParams = _currentRecipe?.RecipeMagicOverrides ?? MagicAugmentationParams.Default;
            var destabRisk = magicParams.ComputeDestabilisationRisk(_currentMagic);
            var catRisk = magicParams.ComputeCatastrophicRisk(_currentMagic);
            var expectedMods = magicParams.ComputeExpectedModifiersAffected(_currentMagic);

            _destabChanceLabel?.SetText($"Destabilisation: {destabRisk:P1}");
            _catastrophicChanceLabel?.SetText($"Catastrophic: {catRisk:P2}");
            _potentialModifiersLabel?.SetText($"Potential Modifiers: {expectedMods:F1}");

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

            // Add outputs to inventory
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
            if (_inventoryTableComponent == null) return;
            _inventoryTableComponent.SetMaterials(_materialInventory);
        }

        private void UpdateProcessingQueueDisplay()
        {
            if (_processingQueueTableComponent == null) return;
            _processingQueueTableComponent.SetMaterials(_processingQueue);
        }

        private void OnInventoryItemSelected(MaterialInstance material)
        {
            if (material == null) return;
            
            _selectedMaterialId = material.MaterialId;
            _selectedMaterialInstance = material;
            _currentInput = material;
            
            // Load recipe and update displays
            LoadRecipeForMaterial(_selectedMaterialId);
            UpdateMaterialDetailsDisplay();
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

        // Debug visualization configuration
        private class DebugVisualizationConfig
        {
            public bool ShowMainLayout { get; set; } = true;
            public bool ShowInventoryTable { get; set; } = true;
            public bool ShowProcessingQueue { get; set; } = true;
            public bool ShowSelectedMaterial { get; set; } = true;
            public bool ShowCenterPanel { get; set; } = true;
            public bool ShowOutputPanel { get; set; } = true;
            public bool ShowResourceBar { get; set; } = true;

            public string GetActiveModesString()
            {
                var modes = new List<string>();
                if (ShowMainLayout) modes.Add("Main");
                if (ShowInventoryTable) modes.Add("Inventory");
                if (ShowProcessingQueue) modes.Add("Queue");
                if (ShowSelectedMaterial) modes.Add("Selected");
                if (ShowCenterPanel) modes.Add("Controls");
                if (ShowOutputPanel) modes.Add("Output");
                if (ShowResourceBar) modes.Add("Resources");
                return string.Join(", ", modes);
            }
        }

        public override void Update()
        {
            base.Update();
            HandleDebugInput();
        }

        private void HandleDebugInput()
        {
            // F1: Toggle main layout sections
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F1))
            {
                _debugConfig.ShowMainLayout = !_debugConfig.ShowMainLayout;
                UpdateDebugVisuals();
            }

            // F2: Toggle inventory table
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F2))
            {
                _debugConfig.ShowInventoryTable = !_debugConfig.ShowInventoryTable;
                UpdateDebugVisuals();
            }

            // F3: Toggle processing queue
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F3))
            {
                _debugConfig.ShowProcessingQueue = !_debugConfig.ShowProcessingQueue;
                UpdateDebugVisuals();
            }

            // F4: Toggle selected material
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F4))
            {
                _debugConfig.ShowSelectedMaterial = !_debugConfig.ShowSelectedMaterial;
                UpdateDebugVisuals();
            }

            // F5: Toggle center panel (controls)
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F5))
            {
                _debugConfig.ShowCenterPanel = !_debugConfig.ShowCenterPanel;
                UpdateDebugVisuals();
            }

            // F6: Toggle output panel
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F6))
            {
                _debugConfig.ShowOutputPanel = !_debugConfig.ShowOutputPanel;
                UpdateDebugVisuals();
            }

            // F7: Toggle resource bar
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F7))
            {
                _debugConfig.ShowResourceBar = !_debugConfig.ShowResourceBar;
                UpdateDebugVisuals();
            }

            // F8: Toggle all debug visuals
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F8))
            {
                bool allOn = _debugConfig.ShowMainLayout && _debugConfig.ShowInventoryTable && 
                             _debugConfig.ShowProcessingQueue && _debugConfig.ShowSelectedMaterial &&
                             _debugConfig.ShowCenterPanel && _debugConfig.ShowOutputPanel && 
                             _debugConfig.ShowResourceBar;
                
                _debugConfig.ShowMainLayout = !allOn;
                _debugConfig.ShowInventoryTable = !allOn;
                _debugConfig.ShowProcessingQueue = !allOn;
                _debugConfig.ShowSelectedMaterial = !allOn;
                _debugConfig.ShowCenterPanel = !allOn;
                _debugConfig.ShowOutputPanel = !allOn;
                _debugConfig.ShowResourceBar = !allOn;
                UpdateDebugVisuals();
            }

            // F9: Show debug info
            if (Input.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.F9))
            {
                UpdateDebugOverlay();
            }
        }

        private void UpdateDebugVisuals()
        {
            // Update backgrounds based on debug configuration
            foreach (var kvp in _debugTables)
            {
                var key = kvp.Key;
                var table = kvp.Value;
                var shouldShow = key switch
                {
                    "MainLayout" => _debugConfig.ShowMainLayout,
                    "InventoryTable" => _debugConfig.ShowInventoryTable,
                    "ProcessingQueue" => _debugConfig.ShowProcessingQueue,
                    "SelectedMaterial" => _debugConfig.ShowSelectedMaterial,
                    "CenterPanel" => _debugConfig.ShowCenterPanel,
                    "OutputPanel" => _debugConfig.ShowOutputPanel,
                    "ResourceBar" => _debugConfig.ShowResourceBar,
                    _ => true
                };

                if (table != null)
                {
                    // Get the original color based on key
                    var color = key switch
                    {
                        "MainLayout" => new Color(255, 0, 0, shouldShow ? 30 : 0),
                        "InventoryTable" => new Color(0, 255, 0, shouldShow ? 50 : 0),
                        "ProcessingQueue" => new Color(0, 255, 0, shouldShow ? 50 : 0),
                        "SelectedMaterial" => new Color(30, 30, 30, shouldShow ? 100 : 0),
                        "CenterPanel" => new Color(0, 255, 0, shouldShow ? 30 : 0),
                        "OutputPanel" => new Color(148, 0, 211, shouldShow ? 30 : 0),
                        "ResourceBar" => new Color(255, 255, 0, shouldShow ? 30 : 0),
                        _ => new Color(255, 255, 255, 0)
                    };
                    
                    //table.SetBackground(new PrimitiveDrawable(color));
                }
            }

            UpdateDebugOverlay();
        }

        private void UpdateDebugOverlay()
        {
            if (_debugOverlayLabel != null)
            {
                var activeText = $"DEBUG: {_debugConfig.GetActiveModesString()}";
                _debugOverlayLabel.SetText(activeText);
            }
        }

        private void RegisterDebugTable(string name, Table table)
        {
            if (table != null)
            {
                _debugTables[name] = table;
            }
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
