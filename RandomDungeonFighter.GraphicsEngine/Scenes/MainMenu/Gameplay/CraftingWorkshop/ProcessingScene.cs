using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Textures;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop
{
    public class ProcessingScene : BaseScene
    {
        private readonly Action _onBack;
        private  IDefinitionStore _defs;
        private IStage1ProcessingService _processingService;
        private readonly Character _character;
        private readonly CharacterService _characterService;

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
        private InventoryTableComponent<MaterialInstance> _inventoryTableComponent;
        private InventoryTableComponent<MaterialInstance> _processingQueueTableComponent;
        private SelectBox<string> _processTypeSelectBox;
        private Dictionary<string, ProcessType> _processTypeLookup;
        private FancyLabel _heatRangeLabel;
        private FancyLabel _optimalHeatLabel;
        private FancyLabel _requiredStateLabel;
        private FancyLabel _minTierLabel;

        private Slider _magicSlider;
        private FancyLabel _destabChanceLabel;
        private FancyLabel _catastrophicChanceLabel;
        private FancyLabel _potentialModifiersLabel;

        private Slider _heatSlider;
        private FancyLabel _heatValueLabel;

        // ImagePanel controls
        private ImagePanel _selectedMaterialImagePanel;
        private ImagePanel _primaryOutputImagePanel;
        private ImagePanel _wasteOutputImagePanel;
        private ImagePanel _byproductOutputImagePanel;
        private ImagePanel _largeImagePanel;

        // State detail labels
        private FancyLabel _stateNameLabel;
        private FancyLabel _stateTierLabel;
        private FancyLabel _stateQtyLabel;
        private FancyLabel _stateStateLabel;
        private FancyLabel _stateFlexibilityLabel;
        private FancyLabel _statePurityLabel;
        private FancyLabel _stateStabilityLabel;
        private FancyLabel _stateDensityLabel;
        private FancyLabel _stateStrengthLabel;
        private FancyLabel _stateDurabilityLabel;
        private FancyLabel _stateEssenceLabel;
        private FancyLabel _stateMagicAffinityLabel;
        private FancyLabel _stateMagicConductivityLabel;

        // Inventory management - now stores full MaterialInstance objects to preserve all properties
        private List<MaterialInstance> _materialInventory; // All materials with their properties
        private List<MaterialInstance> _processingQueue; // Materials queued for processing
        private MaterialInstance _selectedMaterialInstance; // Currently selected material instance
        private DefinitionId _selectedMaterialId; // For recipe lookup

        // Scrap reprocessing
        private readonly IReadOnlyList<PlacedObject>? _scrapObjects;
        private readonly Action<PlacedObject>? _onScrapConsumed;
        private PlacedObject? _selectedScrapObject;
        private List<PlacedObject> _availableScrap = new();
        private InventoryTableComponent<PlacedObject>? _scrapTableComponent;
        private FancyLabel? _scrapRecipeLabel;

        // Process All option
        private CheckBox _processAllCheckbox;
        private FancyLabel _combinePurityErrorLabel;

        // Processing state
        private MaterialInstance _currentInput;
        private ProcessingRecipeDef _currentRecipe;
        private double _currentHeat = 0.0;
        private double _currentMagic = 0.0;
        private Stage1ProcessResult _lastProcessingResult;

        // Essence display
        private Label _essenceLabel;

        // Essence extraction overlay (replaces normal state panel content)
        private bool _showingEssenceOverlay;
        private Table _essenceOverlay;
        private Label _essenceExtractedAmountLabel;
        private Table _stateNormalContent;

        public ProcessingScene(Action onBack, IDefinitionStore defs, IStage1ProcessingService processingService, Character character = null, CharacterService characterService = null,
            IReadOnlyList<PlacedObject>? scrapObjects = null, Action<PlacedObject>? onScrapConsumed = null)
        {
            _onBack = onBack;
            _defs = defs ?? throw new ArgumentNullException(nameof(defs));
            _processingService = processingService ?? throw new ArgumentNullException(nameof(processingService));
            _character = character;
            _characterService = characterService;
            _scrapObjects = scrapObjects;
            _onScrapConsumed = onScrapConsumed;
        }

        public override void Initialize()
        {
            base.Initialize();
        }

        public override void OnStart()
        {
            base.OnStart();
            InitializeMenuScene();

            if (_processingService == null)
            { _processingService = new Stage1ProcessingService(); }

            if (_defs == null)
            {
                var defStorage = new GameDefinitionsStorage(GameDefinitionsStorage.GetDefaultPath());
                var defDoc = defStorage.Load();
                var seedDoc = GameDataSeeder.CreateSeedDocument();
                if (defDoc.Materials.Count == 0
                    || defDoc.Recipes.Count < seedDoc.Recipes.Count)
                {
                    defDoc = seedDoc;
                    defStorage.Save(defDoc);
                }
                _defs = new GameDefinitionStore(defDoc, new StubPartDefinitionService());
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

            // Load inventory: use the character's mined material bag, fall back to example data if none
            LoadInventoryFromCharacter();
            LoadScrapFromObjects();
            LoadExampleRecipe();

            // Consolidate materials with identical properties into stacks
            ConsolidateInventory();

            SetupUI();
        }

        private void LoadInventoryFromCharacter()
        {
            if (_character != null && _character.ResourceChunks.Count > 0)
            {
                foreach (var chunk in _character.ResourceChunks.Values)
                {
                    if (!chunk.IsActive || chunk.Mass <= 0) continue;

                    if (!_defs.TryGetMaterial(chunk.MaterialId, out var mat))
                    {
                        Debug.Warn($"[ProcessingScene] Material '{chunk.MaterialId.Value}' in resource chunks not found in definitions ù skipped.");
                        continue;
                    }

                    var bp = mat.BaseProps;
                    _materialInventory.Add(new MaterialInstance(
                        MaterialId: chunk.MaterialId,
                        State: MaterialState.Solid,
                        MassKg: chunk.Mass,
                        Volume: chunk.Volume,
                        Purity: Math.Round(Math.Clamp(chunk.Purity, 0.0, 1.0), 2),
                        ProcessedTier: 0,
                        Tags: ProcessingTag.None,
                        EffectiveProps: new ProcessedMaterialProps(
                            Density: bp.Density,
                            StructuralStrength: bp.StructuralStrength * 100.0,
                            Durability: bp.Durability * 100.0,
                            Flexibility: bp.Flexibility * 100.0,
                            MagicalAffinity: bp.MagicalAffinity * 100.0,
                            MagicalConductivity: bp.MagicalConductivity * 100.0,
                            Stability: bp.Stability,
                            InherentEssence: bp.InherentEssence),
                        WarpedSeverity: null,
                        Yield: Math.Clamp(chunk.Yield, 0.01, 1.0)));
                }

                Debug.Log($"[ProcessingScene] Loaded {_materialInventory.Count} material type(s) from character '{_character.Name}'");
            }
            else
            {
                Debug.Warn("[ProcessingScene] No character resource chunks available ù inventory will be empty.");
            }
        }


        private void LoadScrapFromObjects()
        {
            _availableScrap.Clear();
            if (_scrapObjects == null) return;

            foreach (var obj in _scrapObjects)
            {
                if (!obj.IsScrap || !obj.IsActive) continue;
                if (obj.MaterialId == default || obj.Mass <= 0) continue;
                _availableScrap.Add(obj);
            }

            Debug.Log($"[ProcessingScene] Found {_availableScrap.Count} scrap object(s) available for reprocessing.");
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
            if (materialId == default) return;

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
            if (materialId == default) return;
            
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
            if (_processTypeSelectBox == null || _selectedMaterialId == default) return;
            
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
        private Stack WrapWithHeader(Table panel, string title, GameSkin gameSkin)
        {
            var stack = new Stack();

            // Panel fills the entire stack area
            stack.Add(panel);

            // Header overlay ù aligns header bar to top-center, ~75% width via 8-column grid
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

            var headerLabel = new FancyLabel(title, gameSkin);
            headerLabel.SetFontColor(Color.Gold);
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

            // Shared 9-slice drawable
            var mainBorder = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

            // Main container
            var mainTable = stage.AddElement(new Table());
            mainTable.SetFillParent(true);
            mainTable.Top();
            RegisterDebugTable("MainLayout", mainTable);

            // ===== TITLE =====
            mainTable.Add(new Label("Material Processing", _font48Style));
            mainTable.Row().SetPadTop(10);

            // ===== CONTENT: 3-Column Layout (35% / 20% / 45%) =====
            var contentTable = new Table();
            var screenWidth = Screen.Width;
            var leftWidth = screenWidth * 0.35f;
            var centerWidth = screenWidth * 0.20f;
            var rightWidth = screenWidth * 0.45f;

            // --- LEFT COLUMN: Inventory + Processing Queue (35%) ---
            var leftColumn = new Table();

            var inventoryBox = CreateInventoryBox(gameSkin, mainBorder, baseSkin);
            leftColumn.Add(WrapWithHeader(inventoryBox, "Inventory", gameSkin)).Expand().Fill();
            leftColumn.Row().SetPadTop(5);

            var queueBox = CreateProcessingQueueBox(gameSkin, mainBorder);
            RegisterDebugTable("ProcessingQueue", queueBox);
            leftColumn.Add(WrapWithHeader(queueBox, "Processing Queue", gameSkin)).Expand().Fill();

            if (_availableScrap.Count > 0)
            {
                leftColumn.Row().SetPadTop(5);
                var scrapBox = CreateScrapBox(gameSkin, mainBorder, baseSkin);
                leftColumn.Add(WrapWithHeader(scrapBox, "Scrap", gameSkin)).Expand().Fill();
            }

            contentTable.Add(leftColumn).SetMinWidth(leftWidth).SetMaxWidth(leftWidth).Fill().Top();

            // --- CENTER COLUMN: Selected Material + Process Config + Settings (20%) ---
            var centerColumn = new Table();
            centerColumn.Pad(15).PadLeft(20);
            if (mainBorder != null) centerColumn.SetBackground(mainBorder);

            _selectedMaterialImagePanel = new ImagePanel(_font22Style, showBorder: false);
            _selectedMaterialImagePanel.OnClicked += () => OnImagePanelClicked(_selectedMaterialInstance);
            centerColumn.Add(_selectedMaterialImagePanel.Build()).Fill().SetMinHeight(150);
            centerColumn.Row().SetPadTop(10);

            var processConfig = CreateProcessConfigSection(baseSkin, gameSkin);
            centerColumn.Add(processConfig).Fill().Left();
            centerColumn.Row().SetPadTop(10);

            var adjustSettings = CreateAdjustSettingsSection(baseSkin, baseButtonStyle, gameSkin);
            RegisterDebugTable("CenterPanel", adjustSettings);
            centerColumn.Add(adjustSettings).Fill().Left();
            centerColumn.Row();
            centerColumn.Add().Expand();

            contentTable.Add(WrapWithHeader(centerColumn, "Input", gameSkin)).SetMinWidth(centerWidth).SetMaxWidth(centerWidth).Fill().Top().SetPadLeft(5).SetPadRight(5);

            // --- RIGHT COLUMN: Output Panels + State (45%) ---
            var rightColumn = new Table();

            var outputRow = CreateOutputImagePanelsRow();
            rightColumn.Add(outputRow).SetMaxWidth(rightWidth).Fill();
            rightColumn.Row().SetPadTop(5);

            var statePanel = CreateStateDetailsPanel(mainBorder, gameSkin);
            RegisterDebugTable("OutputPanel", statePanel);
            rightColumn.Add(WrapWithHeader(statePanel, "State", gameSkin)).Expand().Fill();

            contentTable.Add(rightColumn).SetMinWidth(rightWidth).SetMaxWidth(rightWidth).Fill().Top();

            mainTable.Add(contentTable).Expand().Fill();
            mainTable.Row();

            // ===== BACK BAR =====
            var backBar = CreateResourceBar(baseSkin, baseButtonStyle);
            RegisterDebugTable("ResourceBar", backBar);
            mainTable.Add(backBar).Fill().SetMinHeight(40);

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

            var inventoryColumns = new ColumnDefinition<MaterialInstance>[]
            {
                new("Name",      150, m => _defs.TryGetMaterial(m.MaterialId, out var d) ? d.DisplayName : m.MaterialId.Value, m => _defs.TryGetMaterial(m.MaterialId, out var d) ? (IComparable)d.DisplayName : m.MaterialId.Value),
                new("Tier",       50,  m => m.ProcessedTier.ToString(),      m => (IComparable)m.ProcessedTier),
                new("Purity",     70,  m => $"{m.Purity:P0}",                m => (IComparable)m.Purity),
                new("Volume",     85,  m => PhysicalQuantityFormatter.FormatVolumeM3(m.Volume), m => (IComparable)m.Volume),
                new("Weight",     85,  m => PhysicalQuantityFormatter.FormatMassKg(m.MassKg),    m => (IComparable)m.MassKg),
                new("Essence",    70,  m => $"{m.EffectiveProps.InherentEssence:F1}", m => (IComparable)m.EffectiveProps.InherentEssence),
                new("Est.Yield",  85,  m => m.EstimatedYieldGrade,           m => (IComparable)m.EstimatedYieldGrade,
                    m => m.EstimatedYieldGrade switch { "High" => (Color?)new Color(0,200,0), "Medium" => new Color(220,180,0), _ => new Color(200,60,60) }),
            };
            _inventoryTableComponent = new InventoryTableComponent<MaterialInstance>(
                inventoryColumns, gameSkin,
                (m, text) => !string.IsNullOrEmpty(text)
                    ? (_defs.TryGetMaterial(m.MaterialId, out var d) && d.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
                    : true);
            _inventoryTableComponent.OnItemSelected += OnInventoryItemSelected;

            var inventoryTable = _inventoryTableComponent.Build();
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
            buttonTable.Add(add1Button).SetMinWidth(55).SetMinHeight(50).SetMaxHeight(50).SetPadRight(5);

            var add10Button = new AtlasTextButton("+10", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add10Button.OnClicked += _ => AddMaterialToProcessing(10);
            buttonTable.Add(add10Button).SetMinWidth(55).SetMinHeight(50).SetMaxHeight(50).SetPadRight(5);

            var add100Button = new AtlasTextButton("+100", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add100Button.OnClicked += _ => AddMaterialToProcessing(100);
            buttonTable.Add(add100Button).SetMinWidth(55).SetMinHeight(50).SetMaxHeight(50).SetPadRight(5);

            var add1000Button = new AtlasTextButton("+1K", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add1000Button.OnClicked += _ => AddMaterialToProcessing(1000);
            buttonTable.Add(add1000Button).SetMinWidth(55).SetMinHeight(50).SetMaxHeight(50).SetPadRight(5);

            var add10000Button = new AtlasTextButton("+10K", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            add10000Button.OnClicked += _ => AddMaterialToProcessing(10000);
            buttonTable.Add(add10000Button).SetMinWidth(55).SetMinHeight(50).SetMaxHeight(50).SetPadRight(5);

            var clearButton = new AtlasTextButton("Clear", smallButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            clearButton.OnClicked += _ => ClearProcessingQueue();
            buttonTable.Add(clearButton).SetMinWidth(55).SetMinHeight(50).SetMaxHeight(50);

            box.Add(buttonTable).Left().SetMaxHeight(60);

            UpdateInventoryDisplay();
            return box;
        }

        private Table CreateProcessConfigSection(Skin skin, GameSkin gameSkin)
        {
            var section = new Table();

            var selectProcessLabel = new FancyLabel("Select Process", gameSkin, showBackground: true);
            section.Add(selectProcessLabel).Fill();
            section.Row().SetPadTop(5);

            _processTypeSelectBox = new SelectBox<string>(skin);
            _processTypeLookup = new Dictionary<string, ProcessType>();

            UpdateProcessTypeDropdown();

            _processTypeSelectBox.OnChanged += selectedTypeName => {
                if (!string.IsNullOrEmpty(selectedTypeName) && 
                    _processTypeLookup.TryGetValue(selectedTypeName, out var selectedType) &&
                        _selectedMaterialId != default)
                {
                    LoadRecipeForMaterialAndProcess(_selectedMaterialId, selectedType);
                    UpdateAllDisplays();
                }
            };

            section.Add(_processTypeSelectBox).SetMinWidth(200).Left();
            section.Row().SetPadTop(5);

            _heatRangeLabel = new FancyLabel("Heat: 600C - 1200C", gameSkin);
            section.Add(_heatRangeLabel).Left();
            section.Row();

            _optimalHeatLabel = new FancyLabel("Optimal Heat: --", gameSkin);
            section.Add(_optimalHeatLabel).Left();
            section.Row();

            _requiredStateLabel = new FancyLabel("Needed State: --", gameSkin);
            section.Add(_requiredStateLabel).Left();
            section.Row();

            _minTierLabel = new FancyLabel("Minimum Tier Required: --", gameSkin);
            section.Add(_minTierLabel).Left();

            return section;
        }

        private Table CreateAdjustSettingsSection(Skin skin, TextButtonStyle baseButtonStyle, GameSkin gameSkin)
        {
            var section = new Table();

            var headerLabel = new FancyLabel("Adjust Process Settings", gameSkin, showBackground: true);
            section.Add(headerLabel).Fill();
            section.Row().SetPadTop(5);

            // Create a 9-slice background for the slider track
            var sliderBg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            sliderBg.MinHeight = 10;
            sliderBg.MinWidth = 0;

            var sliderKnob = new PrimitiveDrawable(Color.Gold);
            sliderKnob.MinWidth = 14;
            sliderKnob.MinHeight = 20;

            var heatSliderStyle = new SliderStyle(sliderBg, sliderKnob);
            _heatSlider = new Slider(0f, 1500f, 10f, false, heatSliderStyle);
            _heatSlider.OnChanged += value => {
                _currentHeat = value;
                UpdateHeatDisplay();
            };
            section.Add(_heatSlider).SetMinWidth(250).Left();
            section.Row().SetPadTop(5);

            var magicLabel = new FancyLabel("Magic Infusion", gameSkin);
            section.Add(magicLabel).Left();
            section.Row();

            var magicSliderBg = UIDrawableManager.GetNineSlice("Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
            magicSliderBg.MinHeight = 10;
            magicSliderBg.MinWidth = 0;

            var magicSliderKnob = new PrimitiveDrawable(Color.Gold);
            magicSliderKnob.MinWidth = 14;
            magicSliderKnob.MinHeight = 20;

            var magicSliderStyle = new SliderStyle(magicSliderBg, magicSliderKnob);
            _magicSlider = new Slider(0f, 100f, 1f, false, magicSliderStyle);
            _magicSlider.OnChanged += value => {
                _currentMagic = value;
                UpdateMagicDisplay();
            };
            section.Add(_magicSlider).SetMinWidth(250).Left();
            section.Row();

            _heatValueLabel = new FancyLabel("800C", gameSkin);
            section.Add(_heatValueLabel).Left();
            section.Row().SetPadTop(5);

            _destabChanceLabel = new FancyLabel("Destabilisation: 0%", gameSkin);
            _destabChanceLabel.SetFontColor(new Color(255, 140, 0));
            section.Add(_destabChanceLabel).Left();
            section.Row();

            _catastrophicChanceLabel = new FancyLabel("Catastrophic: 0%", gameSkin);
            _catastrophicChanceLabel.SetFontColor(Color.Red);
            section.Add(_catastrophicChanceLabel).Left();
            section.Row();

            _potentialModifiersLabel = new FancyLabel("Potential Modifiers: 0", gameSkin);
            section.Add(_potentialModifiersLabel).Left();
            section.Row().SetPadTop(10);

            var processButtonStyle = baseButtonStyle.Clone();
            processButtonStyle.Font = _font22Style.Font;
            processButtonStyle.FontColor = Color.White;

            var processButton = new AtlasTextButton("Begin Processing", processButtonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
            processButton.OnClicked += _ => BeginProcessing();
            section.Add(processButton).SetMinWidth(200).SetMinHeight(50).SetMaxHeight(50).Left();
            section.Row().SetPadTop(8);

            var checkBoxStyle = skin.Get<CheckBoxStyle>();
            if (_font22Style?.Font != null) checkBoxStyle.Font = _font22Style.Font;
            _processAllCheckbox = new CheckBox("Process All", checkBoxStyle);
            _processAllCheckbox.OnChanged += isChecked =>
            {
                _combinePurityErrorLabel?.SetText("");
            };
            section.Add(_processAllCheckbox).Left().SetPadTop(8);
            section.Row().SetPadTop(4);

            _combinePurityErrorLabel = new FancyLabel("", gameSkin);
            _combinePurityErrorLabel.SetFontColor(Color.Red);
            section.Add(_combinePurityErrorLabel).Left();

            return section;
        }

        private Table CreateScrapBox(GameSkin gameSkin, NinePatchDrawable border, Skin baseSkin)
        {
            var box = new Table();
            box.Pad(15);
            if (border != null) box.SetBackground(border);

            var scrapColumns = new ColumnDefinition<PlacedObject>[]
            {
                new("Material", 150,
                    obj => _defs.TryGetMaterial(obj.MaterialId, out var d) ? d.DisplayName : obj.MaterialId.Value,
                    obj => _defs.TryGetMaterial(obj.MaterialId, out var d) ? (IComparable)d.DisplayName : obj.MaterialId.Value),
                new("Mass(kg)", 80,
                    obj => $"{obj.Mass:F2}",
                    obj => (IComparable)(double)obj.Mass),
                new("Yield", 70,
                    obj => PhysicalQuantityFormatter.FormatMassKg(ScrapProcessingRecipe.DefaultYieldFactor * obj.Mass),
                    obj => (IComparable)(double)obj.Mass),
            };

            _scrapTableComponent = new InventoryTableComponent<PlacedObject>(scrapColumns, gameSkin);
            _scrapTableComponent.OnItemSelected += obj =>
            {
                _selectedScrapObject = obj;
                if (obj != null && _defs.TryGetMaterial(obj.MaterialId, out var mat))
                {
                    var yieldMass = obj.Mass * ScrapProcessingRecipe.DefaultYieldFactor;
                    _scrapRecipeLabel?.SetText($"Yields {PhysicalQuantityFormatter.FormatMassKg(yieldMass)} of {mat.DisplayName}");
                }
                else
                {
                    _scrapRecipeLabel?.SetText("");
                }
            };
            _scrapTableComponent.SetItems(_availableScrap);

            var scrapTable = _scrapTableComponent.Build();
            box.Add(scrapTable).Fill().Expand();
            box.Row().SetPadTop(5);

            _scrapRecipeLabel = new FancyLabel("", gameSkin);
            _scrapRecipeLabel.SetFontColor(Color.LightGreen);
            box.Add(_scrapRecipeLabel).Left();
            box.Row().SetPadTop(5);

            var buttonStyle = baseSkin.Get<TextButtonStyle>().Clone();
            buttonStyle.Font = _font22Style?.Font;
            buttonStyle.FontColor = Color.White;

            var reprocessButton = new AtlasTextButton("Reprocess Scrap", buttonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            reprocessButton.OnClicked += _ => ReprocessSelectedScrap();
            box.Add(reprocessButton).SetMinWidth(160).SetMinHeight(45).SetMaxHeight(45).Left();

            return box;
        }

        private void ReprocessSelectedScrap()
        {
            if (_selectedScrapObject == null)
            {
                Debug.Warn("[ProcessingScene] No scrap selected.");
                return;
            }

            if (_character == null)
            {
                Debug.Warn("[ProcessingScene] No character available.");
                return;
            }

            var obj = _selectedScrapObject;
            if (!_defs.TryGetMaterial(obj.MaterialId, out var matDef))
            {
                Debug.Warn($"[ProcessingScene] Material '{obj.MaterialId.Value}' not found ù cannot reprocess scrap.");
                return;
            }

            var recipe = ScrapProcessingRecipe.FromScrap(obj.MaterialId, obj.Mass);
            var outputMass = recipe.OutputMassKg;
            var density = matDef.BaseProps.Density;

            var chunk = ResourceChunkService.CreateFromMass(
                recipe.MaterialId,
                outputMass,
                density > 0 ? density : 1.0,
                purity: 0.85,
                yield: 1.0);

            _character.AddResourceChunk(chunk);

            // Mark scrap as consumed and notify caller
            obj.IsActive = false;
            _onScrapConsumed?.Invoke(obj);

            // Refresh local scrap list
            _availableScrap.Remove(obj);
            _selectedScrapObject = null;
            _scrapTableComponent?.SetItems(_availableScrap);
            _scrapRecipeLabel?.SetText("");

            // Reload material inventory so the new chunk shows up
            _materialInventory.Clear();
            LoadInventoryFromCharacter();
            ConsolidateInventory();
            UpdateInventoryDisplay();

            _ = _characterService?.SaveCurrentCharacterAsync();
            Debug.Log($"[ProcessingScene] Reprocessed scrap: {PhysicalQuantityFormatter.FormatMassKg(outputMass)} of {matDef.DisplayName} added to inventory.");
        }

        private Table CreateProcessingQueueBox(GameSkin gameSkin, NinePatchDrawable border)
        {
            var box = new Table();
            box.Pad(15);
            if (border != null) box.SetBackground(border);

            var queueColumns = new ColumnDefinition<MaterialInstance>[]
            {
                new("Name",  150, m => _defs.TryGetMaterial(m.MaterialId, out var d) ? d.DisplayName : m.MaterialId.Value, m => _defs.TryGetMaterial(m.MaterialId, out var d) ? (IComparable)d.DisplayName : m.MaterialId.Value),
                new("Tier",   50, m => m.ProcessedTier.ToString(), m => (IComparable)m.ProcessedTier),
                new("Volume", 85, m => PhysicalQuantityFormatter.FormatVolumeM3(m.Volume), m => (IComparable)m.Volume),
                new("Weight", 85, m => PhysicalQuantityFormatter.FormatMassKg(m.MassKg),    m => (IComparable)m.MassKg),
            };
            _processingQueueTableComponent = new InventoryTableComponent<MaterialInstance>(queueColumns, gameSkin);
            _processingQueueTableComponent.OnItemSelected += _ => { };

            var queueTable = _processingQueueTableComponent.Build();
            box.Add(queueTable).Fill().Expand();

            return box;
        }

        private Table CreateOutputImagePanelsRow()
        {
            var row = new Table();

            _primaryOutputImagePanel = new ImagePanel(_font22Style, "Primary Output", _font22Style);
            _primaryOutputImagePanel.OnClicked += () => OnImagePanelClicked(_lastProcessingResult?.PrimaryOutput);
            row.Add(_primaryOutputImagePanel.Build()).SetMinHeight(180).Expand().Fill().Uniform();

            _wasteOutputImagePanel = new ImagePanel(_font22Style, "Waste", _font22Style);
            _wasteOutputImagePanel.OnClicked += () => OnImagePanelClicked(_lastProcessingResult?.WasteOutput);
            row.Add(_wasteOutputImagePanel.Build()).SetMinHeight(180).Expand().Fill().Uniform().SetPadLeft(5);

            _byproductOutputImagePanel = new ImagePanel(_font22Style, "Byproduct", _font22Style);
            _byproductOutputImagePanel.OnClicked += () => OnImagePanelClicked(_lastProcessingResult?.ByproductOutput);
            row.Add(_byproductOutputImagePanel.Build()).SetMinHeight(180).Expand().Fill().Uniform().SetPadLeft(5);

            return row;
        }

        private Table CreateStateDetailsPanel(NinePatchDrawable border, GameSkin gameSkin)
        {
            var panel = new Table();
            panel.Pad(15).PadLeft(20);
            if (border != null) panel.SetBackground(border);

            // ?? Normal content (hidden when essence extraction overlay is shown) ??????
            _stateNormalContent = new Table();

            // Top row: image on left, basic info on right
            var topRow = new Table();

            _largeImagePanel = new ImagePanel(_font22Style, showBorder: false);
            _largeImagePanel.OnClicked += () => {};
            topRow.Add(_largeImagePanel.Build()).SetMinWidth(120).SetMinHeight(120).Fill().Top();

            var basicInfoTable = new Table();
            basicInfoTable.PadLeft(10);

            _stateNameLabel = new FancyLabel("Name: --", gameSkin);
            basicInfoTable.Add(_stateNameLabel).Left();
            basicInfoTable.Row();

            _stateTierLabel = new FancyLabel("Tier: --", gameSkin);
            basicInfoTable.Add(_stateTierLabel).Left();
            basicInfoTable.Row();

            _stateQtyLabel = new FancyLabel("Qty: --", gameSkin);
            basicInfoTable.Add(_stateQtyLabel).Left();
            basicInfoTable.Row();

            _stateStateLabel = new FancyLabel("--", gameSkin);
            basicInfoTable.Add(_stateStateLabel).Left();

            topRow.Add(basicInfoTable).Expand().Fill().Top().Left();

            _stateNormalContent.Add(topRow).Fill();
            _stateNormalContent.Row().SetPadTop(5);

            AddSectionHeader(_stateNormalContent, "Properties", gameSkin);
            _stateNormalContent.Row().SetPadTop(3);

            _stateFlexibilityLabel = new FancyLabel("Flexibility: --", gameSkin);
            _stateNormalContent.Add(_stateFlexibilityLabel).Left();
            _stateNormalContent.Row();

            _statePurityLabel = new FancyLabel("Purity: --", gameSkin);
            _stateNormalContent.Add(_statePurityLabel).Left();
            _stateNormalContent.Row();

            _stateStabilityLabel = new FancyLabel("Stability: --", gameSkin);
            _stateNormalContent.Add(_stateStabilityLabel).Left();
            _stateNormalContent.Row();

            _stateDensityLabel = new FancyLabel("Density: --", gameSkin);
            _stateNormalContent.Add(_stateDensityLabel).Left();
            _stateNormalContent.Row();

            _stateStrengthLabel = new FancyLabel("Strength: --", gameSkin);
            _stateNormalContent.Add(_stateStrengthLabel).Left();
            _stateNormalContent.Row();

            _stateDurabilityLabel = new FancyLabel("Durability: --", gameSkin);
            _stateNormalContent.Add(_stateDurabilityLabel).Left();
            _stateNormalContent.Row().SetPadTop(5);

            AddSectionHeader(_stateNormalContent, "Magic", gameSkin);
            _stateNormalContent.Row().SetPadTop(3);

            _stateEssenceLabel = new FancyLabel("Essence: --", gameSkin);
            _stateNormalContent.Add(_stateEssenceLabel).Left();
            _stateNormalContent.Row();

            _stateMagicAffinityLabel = new FancyLabel("Magic Affinity: --", gameSkin);
            _stateNormalContent.Add(_stateMagicAffinityLabel).Left();
            _stateNormalContent.Row();

            _stateMagicConductivityLabel = new FancyLabel("Magic Conductivity: --", gameSkin);
            _stateNormalContent.Add(_stateMagicConductivityLabel).Left();

            // ?? Essence extraction overlay ????????????????????????????????????????????
            // The overlay Table is populated lazily in ShowEssenceExtractionDisplay so the
            // Image is created with a real texture (avoids zero-size layout from null drawable).
            _essenceOverlay = new Table();
            _essenceOverlay.SetVisible(false);

            // Placeholder labels created now so references are valid at show-time.
            _essenceExtractedAmountLabel = new Label("", _font48Style ?? _font28Style ?? _font22Style);
            _essenceExtractedAmountLabel.SetColor(new Color(60, 140, 255));
            _essenceExtractedAmountLabel.SetAlignment(Align.Center);

            // ?? Use a Stack so overlay sits over normal content ???????????????????????
            var stack = new Stack();
            stack.Add(_stateNormalContent);
            stack.Add(_essenceOverlay);

            panel.Add(stack).Expand().Fill();

            return panel;
        }

        private void AddSectionHeader(Table table, string headerText, GameSkin gameSkin)
        {
            var headerLabel = new FancyLabel(headerText, gameSkin, showBackground: true);
            table.Add(headerLabel).Left();
        }
        
        private Table CreateResourceBar(Skin skin, TextButtonStyle baseButtonStyle)
        {
            var table = new Table();
            table.Pad(10);

            var backButtonStyle = baseButtonStyle.Clone();
            backButtonStyle.Font = _font22Style.Font;
            backButtonStyle.FontColor = Color.White;

            var backButton = new AtlasTextButton("Back", backButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            backButton.OnClicked += _ =>
            {
                ConsolidateInventory();
                SaveInventoryToCharacter();
                _onBack();
            };
            table.Add(backButton).SetMinWidth(100).SetMinHeight(40);

            table.Add().Expand();

            // Essence display at bottom-right
            var essenceAmount = _character?.Essence ?? 0.0;
            _essenceLabel = new Label($"Essence: {essenceAmount:F1}", _font22Style);
            _essenceLabel.SetColor(new Color(180, 120, 255));
            table.Add(_essenceLabel).Right().SetPadRight(10);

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
        }

        private void UpdateMagicDisplay()
        {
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
                return;

            var firstMaterial = _processingQueue.First();
            if (firstMaterial == null) return;

            var request = _currentRecipe.ProcessType == ProcessType.Mechanical
                ? new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Inputs: new List<MaterialInstance> { firstMaterial },
                    RecipeId: _currentRecipe.Id,
                    ForceSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic)
                : new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Inputs: new List<MaterialInstance> { firstMaterial },
                    RecipeId: _currentRecipe.Id,
                    HeatSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic);

            var metrics = _processingService.PredictOutcome(request, _defs);

            if (metrics != null)
            {
                var expectedYield = firstMaterial.MassKg * metrics.QualityFactor;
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

            var combineOutputs = _processAllCheckbox?.IsChecked == true;

            // Validate same-type rule before combining
            if (combineOutputs)
            {
                var distinctIds = _processingQueue.Select(m => m.MaterialId).Distinct().ToList();
                if (distinctIds.Count > 1)
                {
                    _combinePurityErrorLabel?.SetText("Error: Can only combine like materials.");
                    return;
                }
            }

            _combinePurityErrorLabel?.SetText("");

            // Check essence cost for magic infusion
            if (_currentMagic > 0)
            {
                var essenceCost = _currentMagic;
                if (_character == null || _character.Essence < essenceCost)
                {
                    _combinePurityErrorLabel?.SetText("Not Enough Essence");
                    return;
                }
            }

            // Single path: always send the queue as the Inputs list.
            // When CombineOutputs=false the service processes only the first item.
            // When CombineOutputs=true the service processes all items and merges outputs.
            var inputs = combineOutputs
                ? _processingQueue.ToList()
                : new List<MaterialInstance> { _processingQueue.First() };

            var request = _currentRecipe.ProcessType == ProcessType.Mechanical
                ? new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Inputs: inputs,
                    RecipeId: _currentRecipe.Id,
                    CombineOutputs: combineOutputs,
                    ForceSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic)
                : new Stage1ProcessRequest(
                    ProcessorId: EntityId.New(),
                    Inputs: inputs,
                    RecipeId: _currentRecipe.Id,
                    CombineOutputs: combineOutputs,
                    HeatSetting: _currentHeat,
                    MagicAugmentationAmount: _currentMagic);

            var result = _processingService.Process(request, _defs);

            if (result == null)
            {
                Debug.Error("[BeginProcessing] Processing service returned null result!");
                return;
            }

            Debug.Log($"[BeginProcessing] Result: {result.Outcome} (combine={combineOutputs})");

            ShowProcessingResult(result);

            // Deduct essence cost for magic infusion after successful processing
            if (_currentMagic > 0 && _character != null)
            {
                _character.Essence -= _currentMagic;
                UpdateEssenceDisplay();
                Debug.Log($"[BeginProcessing] Deducted {_currentMagic:F1} essence for magic infusion (remaining: {_character.Essence:F1})");
            }

            // Remove processed items from queue
            if (combineOutputs)
                _processingQueue.Clear();
            else
                _processingQueue.RemoveAt(0);

            UpdateProcessingQueueDisplay();

            if (result.PrimaryOutput != null && result.PrimaryOutput.MassKg > 0)
            {
                // Extraction produces essence energy ù add to player instead of inventory
                if (_currentRecipe.ProcessType == ProcessType.Extraction && result.PrimaryOutput.State == MaterialState.Energy)
                {
                    if (_character != null)
                    {
                        _character.Essence += result.PrimaryOutput.MassKg;
                        UpdateEssenceDisplay();
                        Debug.Log($"[BeginProcessing] Added {result.PrimaryOutput.MassKg:F2} essence to player (total: {_character.Essence:F2})");
                    }
                }
                else
                {
                    _materialInventory.Add(result.PrimaryOutput);
                }
            }
            if (result.WasteOutput != null && result.WasteOutput.MassKg > 0)
                _materialInventory.Add(result.WasteOutput);
            if (result.ByproductOutput != null && result.ByproductOutput.MassKg > 0)
                _materialInventory.Add(result.ByproductOutput);

            ConsolidateInventory();
            SaveInventoryToCharacter();
            UpdateInventoryDisplay();
            UpdateAllDisplays();

            Debug.Log("[BeginProcessing] Complete");
        }

        private void ShowProcessingResult(Stage1ProcessResult result)
        {
            _lastProcessingResult = result;

            var outcomeText = result.Outcome switch
            {
                ProcessOutcome.Success => "SUCCESS",
                ProcessOutcome.Destabilised => "DESTABILISED",
                ProcessOutcome.Catastrophic => "CATASTROPHIC FAILURE",
                ProcessOutcome.FailedInputPreserved => "FAILED (Input Preserved)",
                ProcessOutcome.FailedInputRuined => "FAILED (Input Ruined)",
                _ => "UNKNOWN OUTCOME"
            };

            Debug.Log($"Processing Result: {outcomeText}");

            // Clear previous status messages
            _primaryOutputImagePanel?.ClearStatus();
            _wasteOutputImagePanel?.ClearStatus();
            _byproductOutputImagePanel?.ClearStatus();

            // Show error/warning in primary output panel for non-success outcomes
            if (!result.IsSuccess)
            {
                _primaryOutputImagePanel?.SetStatus(outcomeText, Color.Red);
            }

            // Update the three output ImagePanels
            UpdateOutputImagePanel(_primaryOutputImagePanel, result.PrimaryOutput);
            UpdateOutputImagePanel(_wasteOutputImagePanel, result.WasteOutput);
            UpdateOutputImagePanel(_byproductOutputImagePanel, result.ByproductOutput);

            // Check if this is an essence extraction result
            if (_currentRecipe?.ProcessType == ProcessType.Extraction
                && result.PrimaryOutput != null
                && result.PrimaryOutput.State == MaterialState.Energy)
            {
                ShowEssenceExtractionDisplay(result.PrimaryOutput.MassKg);
            }
            else if (result.PrimaryOutput != null)
            {
                UpdateStateDetails(result.PrimaryOutput);
                UpdateLargeImage(result.PrimaryOutput);
            }
        }

        private void ShowEssenceExtractionDisplay(double essenceAmount)
        {
            if (_essenceOverlay == null) return;

            // Rebuild the overlay contents every call so the Image is created with a
            // real texture ù a null-drawable Image gets 0ù0 layout and never shows.
            _essenceOverlay.Clear();

            // Row 1: image (created fresh with the loaded texture)
            try
            {
                var essenceTexture = Content.LoadTexture("Images/UI/EssenceWithoutBackground");
                var essenceImage = new Image(essenceTexture, Scaling.Fit);
                _essenceOverlay.Add(essenceImage).Expand().Fill().Center();
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load essence image: {ex.Message}");
            }

            _essenceOverlay.Row();

            // Row 2: amount label (re-use the field reference, just update text)
            _essenceExtractedAmountLabel?.SetText($"{essenceAmount:F0} Essence Extracted");
            if (_essenceExtractedAmountLabel != null)
                _essenceOverlay.Add(_essenceExtractedAmountLabel).Center().SetPadTop(8);

            _essenceOverlay.Row();

            // Row 3: subtitle
            var subtitleStyle = new LabelStyle(_font22Style?.Font, new Color(150, 200, 255));
            var subtitleLabel = new Label("?  Essence Energy  ?", subtitleStyle);
            subtitleLabel.SetAlignment(Align.Center);
            _essenceOverlay.Add(subtitleLabel).Center().SetPadTop(4);

            // Show overlay, hide normal content
            _showingEssenceOverlay = true;
            _essenceOverlay.SetVisible(true);
            _stateNormalContent?.SetVisible(false);
        }

        private void UpdateInventoryDisplay()
        {
            if (_inventoryTableComponent == null) return;
            _inventoryTableComponent.SetItems(_materialInventory);
        }

        private void UpdateEssenceDisplay()
        {
            if (_essenceLabel == null) return;
            var essenceAmount = _character?.Essence ?? 0.0;
            _essenceLabel.SetText($"Essence: {essenceAmount:F1}");
        }

        private void UpdateProcessingQueueDisplay()
        {
            if (_processingQueueTableComponent == null) return;
            _processingQueueTableComponent.SetItems(_processingQueue);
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
            if (_selectedMaterialId == default || _selectedMaterialInstance == null) return;

            // Find how many total instances of this material we have available
            var availableInstances = _materialInventory
                .Where(m => m.MaterialId == _selectedMaterialId)
                .ToList();
            
            if (availableInstances.Count == 0) return;

            double totalAvailableQty = availableInstances.Sum(m => m.MassKg);
            var amountToAdd = Math.Min(amount, totalAvailableQty);
            
            if (amountToAdd <= 0) return;

            Debug.Log($"[AddMaterialToProcessing] Adding {amountToAdd} kg of {_selectedMaterialId.Value}");

            // Remove materials from inventory starting with the selected instance
            double remainingToRemove = amountToAdd;
            
            foreach (var instance in availableInstances)
            {
                if (remainingToRemove <= 0) break;

                if (instance.MassKg <= remainingToRemove)
                {
                    // Remove entire instance
                    remainingToRemove -= instance.MassKg;
                    _materialInventory.Remove(instance);
                    _processingQueue.Add(instance);
                    Debug.Log($"[AddMaterialToProcessing] Queued entire stack: massKg={instance.MassKg}");
                }
                else
                {
                    // Partial removal - split mass and volume proportionally
                    var takeMass = remainingToRemove;
                    var takeVol = instance.MassKg > 0
                        ? instance.Volume * (takeMass / instance.MassKg)
                        : 0.0;
                    var queuedInstance = instance with { MassKg = takeMass, Volume = takeVol };
                    _processingQueue.Add(queuedInstance);
                    
                    var idx = _materialInventory.IndexOf(instance);
                    _materialInventory[idx] = instance with
                    {
                        MassKg = instance.MassKg - takeMass,
                        Volume = Math.Max(0.0, instance.Volume - takeVol)
                    };
                    Debug.Log($"[AddMaterialToProcessing] Queued partial: massKg={takeMass}, remaining in inventory: {instance.MassKg - takeMass}");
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

        private MaterialInstance CreateMaterialInstance(DefinitionId materialId, double massKg, MaterialState? overrideState = null)
        {
            if (!_defs.TryGetMaterial(materialId, out var materialDef))
            {
                return null;
            }

            var baseProps = materialDef.BaseProps;
            
            // Use override state if provided (e.g., from recipe output), otherwise default to Solid
            var materialState = overrideState ?? MaterialState.Solid;
            var volume = baseProps.Density > 0 ? massKg / baseProps.Density : 0.0;
            
            return new MaterialInstance(
                MaterialId: materialId,
                State: materialState,
                MassKg: massKg,
                Volume: volume,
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
            if (_showingEssenceOverlay) return;
            if (_currentInput == null || _selectedMaterialId == default) return;

            MaterialDef materialDef = null;
            _defs?.TryGetMaterial(_selectedMaterialId, out materialDef);

            var displayName = materialDef?.DisplayName ?? _selectedMaterialId.Value;
            _selectedMaterialImagePanel?.SetCaption(displayName);

            UpdateSelectedMaterialImage(materialDef);

            if (_selectedMaterialInstance != null)
            {
                UpdateStateDetails(_selectedMaterialInstance);
                UpdateLargeImage(_selectedMaterialInstance);
            }
        }

        private void UpdateSelectedMaterialImage(MaterialDef materialDef)
        {
            if (_selectedMaterialImagePanel == null) return;

            if (materialDef != null && !string.IsNullOrEmpty(materialDef.IconPath))
            {
                var sprite = UIDrawableManager.GetSprite("Content/Images/UI/MaterialAtlas.atlas", materialDef.IconPath);
                _selectedMaterialImagePanel.SetImage(sprite);
            }
            else
            {
                _selectedMaterialImagePanel.SetImage((Nez.UI.IDrawable)null);
            }
        }

        private void UpdateLargeImage(MaterialInstance material)
        {
            if (_largeImagePanel == null || material == null) return;

            MaterialDef materialDef = null;
            _defs?.TryGetMaterial(material.MaterialId, out materialDef);

            if (materialDef != null && !string.IsNullOrEmpty(materialDef.IconPath))
            {
                var sprite = UIDrawableManager.GetSprite("Content/Images/UI/MaterialAtlas.atlas", materialDef.IconPath);
                _largeImagePanel.SetImage(sprite);
                _largeImagePanel.SetImageScale(1.0f);
            }
            else
            {
                _largeImagePanel.SetImage((Nez.UI.IDrawable)null);
            }
        }

        private void UpdateStateDetails(MaterialInstance material)
        {
            if (material == null) return;

            // Restore normal content if essence overlay is showing
            _showingEssenceOverlay = false;
            _essenceOverlay?.SetVisible(false);
            _stateNormalContent?.SetVisible(true);

            MaterialDef materialDef = null;
            _defs?.TryGetMaterial(material.MaterialId, out materialDef);
            var displayName = materialDef?.DisplayName ?? material.MaterialId.Value;

            _stateNameLabel?.SetText($"Name: {displayName}");
            _stateTierLabel?.SetText($"Tier: {material.ProcessedTier}");
            _stateQtyLabel?.SetText($"Volume: {PhysicalQuantityFormatter.FormatVolumeM3(material.Volume)}   Weight: {PhysicalQuantityFormatter.FormatMassKg(material.MassKg)}");
            _stateStateLabel?.SetText($"{material.State}");

            var props = material.EffectiveProps;
            _stateFlexibilityLabel?.SetText($"Flexibility: {props.Flexibility:F1}");
            _statePurityLabel?.SetText($"Purity: {material.Purity:P0}");
            _stateStabilityLabel?.SetText($"Stability: {props.Stability:F0}%");
            _stateDensityLabel?.SetText($"Density: {props.Density:F1}");
            _stateStrengthLabel?.SetText($"Strength: {props.StructuralStrength:F1}");
            _stateDurabilityLabel?.SetText($"Durability: {props.Durability:F1}");
            _stateEssenceLabel?.SetText($"Essence: {props.InherentEssence:F1}");
            _stateMagicAffinityLabel?.SetText($"Magic Affinity: {props.MagicalAffinity:F1}");
            _stateMagicConductivityLabel?.SetText($"Magic Conductivity: {props.MagicalConductivity:F1}");
        }

        private void UpdateOutputImagePanel(ImagePanel panel, MaterialInstance material)
        {
            if (panel == null) return;

            if (material == null)
            {
                panel.SetImage((Nez.UI.IDrawable)null);
                panel.SetCaption("None");
                return;
            }

            MaterialDef materialDef = null;
            _defs?.TryGetMaterial(material.MaterialId, out materialDef);

            var displayName = materialDef?.DisplayName ?? material.MaterialId.Value;
            panel.SetCaption(displayName);

            if (materialDef != null && !string.IsNullOrEmpty(materialDef.IconPath))
            {
                var sprite = UIDrawableManager.GetSprite("Content/Images/UI/MaterialAtlas.atlas", materialDef.IconPath);
                panel.SetImage(sprite);
            }
            else
            {
                panel.SetImage((Nez.UI.IDrawable)null);
            }
        }

        private void OnImagePanelClicked(MaterialInstance material)
        {
            if (material == null) return;

            UpdateStateDetails(material);
            UpdateLargeImage(material);
        }

        private void SaveInventoryToCharacter()
        {
            if (_character == null || _characterService == null) return;

            _character.ClearResourceChunks();
            foreach (var m in _materialInventory)
            {
                if (m.MassKg <= 0) continue;
                var density = _defs.TryGetMaterial(m.MaterialId, out var matDef)
                    ? matDef.BaseProps.Density : 1.0;
                var chunk = ResourceChunkService.CreateFromMass(
                    m.MaterialId, m.MassKg, density,
                    purity: m.Purity, yield: m.Yield);
                _character.AddResourceChunk(chunk);
            }

            _ = _characterService.SaveCurrentCharacterAsync();
            Debug.Log($"[ProcessingScene] Saved {_materialInventory.Count} stack(s) to character '{_character.Name}'");
        }

        private void ConsolidateInventory()
        {
            // Use custom equality comparer for floating-point tolerance
            var comparer = new MaterialStackKeyEqualityComparer();

            // Group materials by their properties (everything except MassKg / Volume)
            var grouped = _materialInventory
                .GroupBy(m => new MaterialStackKey(
                    m.MaterialId,
                    m.State,
                    m.Purity,
                    m.ProcessedTier,
                    m.Tags,
                    m.WarpedSeverity,
                    m.Yield),
                comparer)
                .ToList();

            // Rebuild inventory with consolidated stacks
            _materialInventory.Clear();

            foreach (var group in grouped)
            {
                var totalMassKg = group.Sum(m => m.MassKg);
                var totalVolume = group.Sum(m => m.Volume);
                var firstInstance = group.First();

                var consolidatedInstance = firstInstance with { MassKg = totalMassKg, Volume = totalVolume };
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
            double? WarpedSeverity,
            double Yield)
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
                    // Round yield to 4 decimal places for hashing
                    hash = hash * 31 + Math.Round(Yield, 4).GetHashCode();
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
                       EqualNullableDouble(x.WarpedSeverity, y.WarpedSeverity) &&
                       Math.Abs(x.Yield - y.Yield) < Tolerance;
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
