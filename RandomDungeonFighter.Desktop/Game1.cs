using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.BitmapFonts;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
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
using System;
using System.IO;
using System.Threading.Tasks;

namespace RandomDungeonFighter.Desktop
{
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        private readonly DesktopStorageClient _storage = new();
        private readonly LocalCharacterStore _characterStore;
        private readonly CharacterService _characterService;
        private readonly IGameSettingsStore _gameSettingsStore;
        private readonly ScreenManager _screens = new();
        private readonly MultiplayerManager _multiplayer = new();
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
        private BitmapFont? _nezFont;

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            _graphics.PreferredBackBufferWidth = 2580;
            _graphics.PreferredBackBufferHeight = 1440;
            Window.AllowUserResizing = false;
            _graphics.ApplyChanges();
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            ContentCache.Content = Content;

            // Initialize local storage
            _characterStore = new LocalCharacterStore(_storage);
            _characterService = new CharacterService(_characterStore);
            _gameSettingsStore = new LocalGameSettingsStore(_storage);
            _app = new GameAppController(_characterService, _gameSettingsStore);
        }

        protected override void Initialize()
        {
            // TODO: Add your initialization logic here

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            InitializeNezUi();

            try
            {
                _defaultFont = Content.Load<SpriteFont>("DefaultFont");
            }
            catch
            {
                _defaultFont = null;
            }

            // Initialize Core crafting services
            InitializeCraftingServices();

            _app.Flow.StateChanged += state => _screens.Set(CreateScreenForState(state));

            _ = _app.InitializeAsync();

            _app.Flow.GoToMainMenu();
        }

        private void InitializeNezUi()
        {

                var fontPath = Path.Combine(AppContext.BaseDirectory, "NezDefaultBMFont.fnt");
                if (!File.Exists(fontPath))
                    return;

                Nez.Core.GraphicsDevice = GraphicsDevice;
                _nezFont = BitmapFontLoader.LoadFontFromFile(fontPath);
                Nez.Graphics.Instance = new Nez.Graphics(_nezFont);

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

        private IScreen CreateScreenForState(GameFlowState state)
        {
            if (_defaultFont is null)
                return new MainMenu(null, _app.Flow.StartSinglePlayer, _app.Flow.GoToMultiplayerLobby, _app.Flow.GoToCharacterSelection, _app.Flow.GoToCraftingHub, Exit);

            return state.Screen switch
            {
                GameFlowScreen.MainMenu => new MainMenu(
                    _defaultFont, 
                    _app.Flow.StartSinglePlayer, 
                    _app.Flow.GoToMultiplayerLobby, 
                    _app.Flow.GoToCharacterSelection, 
                    _app.Flow.GoToCraftingHub,
                    Exit),
                    
                GameFlowScreen.CharacterSelection => new CharacterCreationAndSelection(
                    _defaultFont, 
                    _characterStore, 
                    _characterService, 
                    GraphicsDevice, 
                    _app.Flow.GoToMainMenu),
                    
                GameFlowScreen.MultiplayerLobby => new MultiplayerLobby(
                    _characterStore, 
                    _defaultFont, 
                    _multiplayer, 
                    characterId => _app.Flow.GoToDungeonGeneration(characterId, GameFlowScreen.MultiplayerLobby)),
                    
                GameFlowScreen.DungeonGeneration => new DungeonGeneration(
                    _defaultFont, 
                    state.CharacterId ?? Guid.Empty, 
                    _ => _app.Flow.GoToDungeon(), 
                    _app.Flow.BackFromDungeonGeneration),
                    
                GameFlowScreen.Dungeon => new GameScreen(
                    _defaultFont, 
                    _characterService, 
                    _multiplayer, 
                    _app.Flow.BackFromDungeon),
                    
                GameFlowScreen.CraftingHub => new CraftingHubScreen(
                    _defaultFont,
                    _app.Flow.GoToPartLibrary,
                    _app.Flow.GoToTemplateBrowser,
                    () => { /* Manage materials - Phase 4 */ },
                    _app.Flow.GoToPartAuthoring,
                    _app.Flow.BackFromCrafting),

                GameFlowScreen.PartAuthoring => new PartAuthoringScreen(
                    _defaultFont,
                    _partService,
                    _app.Flow.BackFromPartAuthoring,
                    GraphicsDevice),

                GameFlowScreen.PartLibrary => new PartLibraryScreen(
                    _defaultFont,
                    _partService,
                    part => { 
                        _craftingSession.SelectedPartForCanvas = part;
                        _app.Flow.GoToAssemblyCanvas(); 
                    },
                    _app.Flow.GoToCraftingHub),

                GameFlowScreen.TemplateBrowser => new TemplateBrowserScreen(
                    _defaultFont,
                    _templateStorage,
                    template => {
                        _craftingSession.SelectedTemplate = template;
                        _app.Flow.GoToAssemblyCanvas();
                    },
                    _app.Flow.GoToCraftingHub),
                    
                GameFlowScreen.AssemblyCanvas => new AssemblyCanvasScreen(
                    _defaultFont,
                    _partService,
                    _materialService,
                    _templateStorage,
                    _definitionStore!,
                    _snapFacade!,
                    _itemFacade!,
                    _validationService!,
                    _craftingSession.SelectedPartForCanvas,
                    _craftingSession.SelectedTemplate,
                    item => { 
                        _craftingSession.Clear();
                        _app.Flow.BackFromCrafting(); 
                    },
                    _app.Flow.GoToCraftingHub),
                _ => new MainMenu(
                    _defaultFont, 
                    _app.Flow.StartSinglePlayer, 
                    _app.Flow.GoToMultiplayerLobby, 
                    _app.Flow.GoToCharacterSelection, 
                    _app.Flow.GoToCraftingHub,
                    Exit)
            };
        }

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            _screens.Current?.Update(gameTime);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            _screens.Current?.Draw(gameTime, _spriteBatch);

            base.Draw(gameTime);
        }

        protected override void OnExiting(object? sender, ExitingEventArgs args)
        {
            _ = _app.PersistAsync();
            base.OnExiting(sender, args);
        }
    }
}
