using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.BitmapFonts;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.Desktop.Screens;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.ControlTesting;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Settings;
using System;
using System.IO;
using System.Threading.Tasks;

namespace RandomDungeonFighter.Desktop
{
    public class Game1 : Core
    {
        private readonly DesktopStorageClient _storage = new();
        private readonly LocalCharacterStore _characterStore;
        private readonly CharacterService _characterService;
        private readonly IGameSettingsStore _gameSettingsStore;
        private readonly GameAppController _app;
        private readonly StubPartDefinitionService _partService = new();
        private readonly StubMaterialDefinitionService _materialService = new();
        private readonly TemplateStorageService _templateStorage = new();
        private readonly CraftingSession _craftingSession = new();
        
        // Core crafting services
        private StubDefinitionStore? _definitionStore;
        private SnapBuilderFacade? _snapFacade;
        private ItemSystemFacade? _itemFacade;
        private ValidationService? _validationService;

        private SpriteFont? _defaultFont;
        private SpriteBatch? _spriteBatch;

        // Fullscreen toggle state
        private bool _isFullscreenBorderless = false;
        private int _windowedWidth = 2580;
        private int _windowedHeight = 1440;
        private KeyboardState _previousKeyboardState;

        public Game1() : base(width: 2580, height: 1440, isFullScreen: false, windowTitle: "RandomDungeonFighter", contentDirectory: "Content")
        {
            ContentCache.Content = Content;

            // Initialize local storage
            _characterStore = new LocalCharacterStore(_storage);
            _characterService = new CharacterService(_characterStore, new ItemStorageService());
            _gameSettingsStore = new LocalGameSettingsStore(_storage);
            _app = new GameAppController(_characterService, _gameSettingsStore);
            
            IsMouseVisible = true;
            Window.AllowUserResizing = false;
        }

        protected override void Initialize()
        {
            base.Initialize();
            
            Scene.SetDefaultDesignResolution(2580, 1440, Scene.SceneResolutionPolicy.None);
            
            // Initialize Core crafting services
            InitializeCraftingServices();

            // Set up state change handler to navigate scenes
            _app.Flow.StateChanged += OnGameFlowStateChanged;

            _ = _app.InitializeAsync();

            _app.Flow.GoToMainMenu();
        }

        private void InitializeCraftingServices()
        {
            // Create definition store from stub services
            _definitionStore = new StubDefinitionStore(_partService, _materialService);
            
            // Create Core services
            var materialAggregation = new MaterialAggregationService();
            var assembly = new ItemAssemblyService();
            _validationService = new ValidationService();
            var derived = new DerivedStatsService(materialAggregation);
            var query = new AssemblyQueryService();
            
            // Create facades
            _snapFacade = new SnapBuilderFacade(query, assembly, _validationService, derived);
            _itemFacade = new ItemSystemFacade(
                assembly,
                derived,
                null, // IStructuralStressService - not needed for crafting UI
                null, // IMagicCollapseService - not needed for crafting UI
                null, // IEffectsEngine - not needed for crafting UI
                null  // IItemSerializer - we'll use templates instead
            );
        }

        private void OnGameFlowStateChanged(GameFlowState state)
        {
            Debug.Log($"GameFlow state changed to: {state.Screen}");
            
            var scene = CreateSceneForState(state);
            if (scene != null)
            {
                Debug.Log($"Starting scene transition to: {scene.GetType().Name}");
                StartSceneTransition(new FadeTransition(() => scene));
            }
            else
            {
                Debug.Warn($"No Nez scene available for state: {state.Screen}");
            }
        }

        private Scene? CreateSceneForState(GameFlowState state)
        {
            return state.Screen switch
            {
                GameFlowScreen.MainMenu => new RandomDungeonFighter.GraphicsEngine.Scenes.MainMenuScene(
                    continueGame: () => { /* Continue - not yet wired in Desktop */ },
                    startSinglePlayer: _app.Flow.StartSinglePlayer,
                    startMultiplayer: _app.Flow.GoToMultiplayerLobby,
                    createSelectCharacter: _app.Flow.GoToCharacterSelection,
                    openSettings: _app.Flow.GoToSettings,
                    openControlTesting: OnOpenControlTesting,
                    quit: Exit),

                GameFlowScreen.CraftingHub => new RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop.CraftingHubScene(
                    _app.Flow.GoToPartLibrary,
                    _app.Flow.GoToTemplateBrowser,
                    () => { /* Manage materials - Phase 4 */ },
                    _app.Flow.GoToPartAuthoring,
                    _app.Flow.GoToForge,
                    _app.Flow.BackFromCrafting),

                GameFlowScreen.PartLibrary => new RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop.PartLibraryScene(
                    _partService,
                    part => {
                        _craftingSession.SelectedPartForCanvas = part;
                        _app.Flow.GoToAssemblyCanvas();
                    },
                    _app.Flow.GoToCraftingHub),

                GameFlowScreen.PartAuthoring => new RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop.PartAuthoringScene(
                    _partService,
                    _app.Flow.BackFromPartAuthoring),

                GameFlowScreen.Forge => new RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop.ForgeScene(
                    _app.Flow.BackFromForge),

                GameFlowScreen.Settings => new SettingsScene(
                    _app.Flow.GoToMainMenu),

                // Other screens not yet converted to Nez - return null
                _ => null
            };
        }

        protected override void OnExiting(object? sender, ExitingEventArgs args)
        {
            _ = _app.PersistAsync();
            base.OnExiting(sender, args);
        }

        private void OnOpenButtonTesting()
        {
            StartSceneTransition(new FadeTransition(() => new ButtonTestingScene(
                onBack: OnOpenControlTesting)));
        }

        private void OnOpenSelectBoxTesting()
        {
            StartSceneTransition(new FadeTransition(() => new SelectBoxTestingScene(
                onBack: OnOpenControlTesting)));
        }

        private void OnOpenControlTesting()
        {
            StartSceneTransition(new FadeTransition(() => new ControlTestingScene(
                onBack: _app.Flow.GoToMainMenu,
                onButtonTesting: OnOpenButtonTesting,
                onSelectBoxTesting: OnOpenSelectBoxTesting)));
        }

        protected override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // Get current keyboard state
            var currentKeyboard = Microsoft.Xna.Framework.Input.Keyboard.GetState();
            
            // Check for F12 key press (not hold)
            if (currentKeyboard.IsKeyDown(Keys.F12) && !_previousKeyboardState.IsKeyDown(Keys.F12))
            {
                Debug.Log("F12 pressed - toggling fullscreen");
                ToggleBorderlessFullscreen();
            }
            
            // Store keyboard state for next frame
            _previousKeyboardState = currentKeyboard;
        }

        private void ToggleBorderlessFullscreen()
        {
            _isFullscreenBorderless = !_isFullscreenBorderless;

            if (_isFullscreenBorderless)
            {
                // Store current windowed dimensions
                if (!Screen.IsFullscreen)
                {
                    _windowedWidth = Screen.Width;
                    _windowedHeight = Screen.Height;
                }

                // Set to borderless fullscreen
                var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                Screen.SetSize(displayMode.Width, displayMode.Height);
                Window.IsBorderless = true;
                Window.Position = Point.Zero;
                
                Debug.Log($"Switched to borderless fullscreen: {displayMode.Width}x{displayMode.Height}");
            }
            else
            {
                // Restore windowed mode
                Window.IsBorderless = false;
                Screen.SetSize(_windowedWidth, _windowedHeight);
                
                // Center the window
                var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                Window.Position = new Point(
                    (displayMode.Width - _windowedWidth) / 2,
                    (displayMode.Height - _windowedHeight) / 2
                );
                
                Debug.Log($"Switched to windowed mode: {_windowedWidth}x{_windowedHeight}");
            }
        }
    }
}
