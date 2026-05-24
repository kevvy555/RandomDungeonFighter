using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Commands;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.DAL.Storage;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.ControlTesting;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CreateSelectCharacter;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Settings;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Services.GameInput;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Arena;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Multiplayer;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.SinglePlayer;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop;

namespace RandomDungeonFighter.GraphicsEngine
{
    public class Game1 : Core
    {
        // Services
        private StubPartDefinitionService _partService;
        private TemplateStorageService _templateStorage;
        private IDefinitionStore _definitionStore;
        
        // Core item assembly services
        private IItemAssemblyService _assemblyService;
        private IAssemblyQueryService _queryService;
        private IValidationService _validationService;
        private IMaterialAggregationService _materialAggregationService;
        private IDerivedStatsService _derivedStatsService;
        private IPartFabricationService _fabricationService;
        private IAssemblyAnalysisService _analysisService;
        private SnapBuilderFacade _snapFacade;
        
        // Processing service
        private IStage1ProcessingService _processingService;

        // Character services
        private DesktopStorageClient _desktopStorage;
        private ICharacterStore _characterStore;
        private CharacterService _characterService;

        // Species definitions (shared across character creation and dungeon)
        private SpeciesDefinitionStore _speciesStore;

        // Save system
        private GameTimeService _gameTimeService;
        private GameSaveService _saveService;
        private GameDefinitionsStorage _definitionsStorage;
        private GameDefinitionsDocument _definitionsDocument;

        // Audio settings (cached for quick access; persisted via DesktopStorageClient)
        private GameSettings _gameSettings = new();

        // Multiplayer
        private MultiplayerManager _multiplayer;

        // Fullscreen toggle state
        private bool _isFullscreenBorderless;
        private int _windowedWidth = 1920;
        private int _windowedHeight = 1000;
        private KeyboardState _previousKeyboardState;

        /// <summary>When true, crafting hub Back returns to the active dungeon instead of the main menu.</summary>
        private bool _craftingReturnToGameplay;
        private CoreGameEngine.Items.Common.EntityId _craftingReturnCharacterId;

        public Game1() : base(
            width: 1920,
            height: 1000,
            isFullScreen: false,
            windowTitle: "Random Dungeon Fighter",
            contentDirectory: "Content"
        )
        {
        }

        protected override void Initialize()
        {
            base.Initialize();

            RegisterGlobalManager(new MouseViewportAlignmentManager());

            // Disable Nez's built-in "Escape quits the game" so we can use Esc for our own pause/save screen
            ExitOnEscapeKeypress = false;

            // Set point filtering to prevent texture bleeding in sprite atlas
            GraphicsDevice.SamplerStates[0] = SamplerState.PointClamp;

            // Initialize services
            System.Diagnostics.Debug.WriteLine("Game1.Initialize(): Starting service initialization...");
            try
            {
                _partService = new StubPartDefinitionService();
                _templateStorage = new TemplateStorageService();

                // Load game definitions from JSON (seed on first run, or re-seed if stale).
                // Dev note: BaseProps.Density is SI kg/m3. If you change density units or seed tuning in code,
                // delete or hand-edit persisted definitions.json (see GameDefinitionsStorage.GetDefaultPath)
                // so old values are not loaded; there is no migration path.
                _definitionsStorage = new GameDefinitionsStorage(GameDefinitionsStorage.GetDefaultPath());
                _definitionsDocument = _definitionsStorage.Load();
                var seedDoc = GameDataSeeder.CreateSeedDocument();
                if (GameBootstrapPolicy.ShouldReseedDefinitions(_definitionsDocument, seedDoc))
                {
                    _definitionsDocument = seedDoc;
                    _definitionsStorage.Save(_definitionsDocument);
                }
                _definitionStore = new GameDefinitionStore(_definitionsDocument, _partService);

                // Seed species definitions (shared for character creation and dungeon scenes)
                _speciesStore = new SpeciesDefinitionStore();
                InitialSpeciesData.SeedAll(_speciesStore);

                // Initialize Core services
                _assemblyService = new ItemAssemblyService();
                _queryService = new AssemblyQueryService();
                _validationService = new ValidationService();
                _materialAggregationService = new MaterialAggregationService();
                _derivedStatsService = new DerivedStatsService(_materialAggregationService);
                _snapFacade = new SnapBuilderFacade(_queryService, _assemblyService, _validationService, _derivedStatsService);
                _fabricationService = new PartFabricationService(_validationService);
                _analysisService = new AssemblyAnalysisService(_materialAggregationService);
                
                // Initialize processing service
                _processingService = new Stage1ProcessingService();

                // Initialize character services (includes item storage)
                _desktopStorage = new DesktopStorageClient();
                _characterStore = new LocalCharacterStore(_desktopStorage);
                var itemStore = new LocalItemStore(_desktopStorage);
                var persistenceWriteGate = new PersistenceWriteGate();
                var itemStorage = new ItemStorageService(itemStore, _definitionStore, persistenceWriteGate);
                _characterService = new CharacterService(_characterStore, itemStorage, _definitionStore, persistenceWriteGate);
                _multiplayer = new MultiplayerManager();
                _gameTimeService = new GameTimeService(new GameTimeSettings());
                _saveService = new GameSaveService(
                    _characterService,
                    _definitionsStorage,
                    _definitionsDocument,
                    saveSaveGame: (doc, ct) => _desktopStorage.SaveSaveGameAsync(doc, ct),
                    gameTimeService: _gameTimeService,
                    saveSessionBundle: (session, world, ct) => _desktopStorage.SaveSessionBundleAsync(session, world, ct));

                // Load persisted items
                _ = itemStorage.LoadAsync();

                // Restore the persisted current-character selection
                _ = _characterService.RestoreCurrentCharacterAsync();

                // Load persisted game settings and apply windowed client size (settings.json) before first frame
                LoadAndApplyGameSettingsFromDisk();

                System.Diagnostics.Debug.WriteLine("Game1.Initialize(): All services created successfully!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Game1.Initialize(): FAILED to initialize services!");
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }

            Window.AllowUserResizing = true;
            IsMouseVisible = true;
            GoToMainMenu();
        }

        private void GoToMainMenu()
        {
            var hasSaveGame = GameBootstrapPolicy.HasContinueSave(
                _desktopStorage.SplitSaveGameExists(),
                _desktopStorage.SaveGameExists());
            Scene = new MainMenuScene(
                hasSaveGame: hasSaveGame,
                continueGame: OnContinueGame,
                startSinglePlayer: OnStartSinglePlayer,
                startMultiplayer: OnStartMultiplayer,
                createSelectCharacter: OnCreateSelectCharacter,
                openSettings: OnOpenSettings,
                openControlTesting: OnOpenControlTesting,
                openGraphicsTester: OnOpenParticleGraphicsTest,
                quit: Exit,
                openArena: GoToArenaSetup
            );
        }

        private void GoToArenaSetup()
        {
            Scene = new ArenaSetupScene(
                onFight: (request, config) => GoToArenaFight(request, config),
                onCancel: GoToMainMenu,
                definitionStore: _definitionStore,
                derivedStatsService: _derivedStatsService,
                characterStore: _characterStore,
                characterService: _characterService,
                speciesStore: _speciesStore);
        }

        private async void GoToArenaFight(GameStartRequest request, CoreGameEngine.Arena.ArenaConfig config)
        {
            try
            {
                await _characterService.ItemStorage.LoadAsync().ConfigureAwait(true);

                var all = await _characterService.GetAllAsync().ConfigureAwait(true);
                var found = all.FirstOrDefault(c => c.Id == request.CharacterId);
                if (GameBootstrapPolicy.ShouldAbortArenaFightToSetup(found is not null))
                {
                    System.Diagnostics.Debug.WriteLine($"GoToArenaFight: roster character {request.CharacterId} not found");
                    GoToArenaSetup();
                    return;
                }

                _characterService.SetCurrentCharacterLocal(found);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GoToArenaFight: failed to prepare roster character: {ex.Message}");
                GoToArenaSetup();
                return;
            }

            var pipeline = new GameStartPipeline(_characterService);
            var session = await pipeline.ExecuteAsync(request);
            GameSessionStore.Current = session;

            var scene = new DungeonGameScene(
                characterService: _characterService,
                multiplayer: _multiplayer,
                backToDungeonGen: GoToMainMenu,
                definitionStore: _definitionStore,
                derivedStatsService: _derivedStatsService,
                audioSettings: _gameSettings,
                gameTimeService: _gameTimeService,
                arenaConfig: config,
                onReturnToArenaSetup: GoToArenaSetup);

            Scene = scene;
        }

        protected override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            var currentKeyboard = Keyboard.GetState();

            if (currentKeyboard.IsKeyDown(Keys.F11) && !_previousKeyboardState.IsKeyDown(Keys.F11))
            {
                ToggleBorderlessFullscreen();
            }

            _previousKeyboardState = currentKeyboard;
        }

        private void ToggleBorderlessFullscreen()
        {
            SetBorderlessFullscreen(!_isFullscreenBorderless);
        }

        private void SetBorderlessFullscreen(bool fullscreen)
        {
            if (_isFullscreenBorderless == fullscreen) return;
            _isFullscreenBorderless = fullscreen;

            try
            {
                if (fullscreen)
                {
                    _windowedWidth = Screen.Width;
                    _windowedHeight = Screen.Height;

                    var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                    Screen.SetSize(displayMode.Width, displayMode.Height);
                    Window.IsBorderless = true;
                    Window.Position = Point.Zero;
                }
                else
                {
                    Window.IsBorderless = false;
                    Screen.SetSize(_windowedWidth, _windowedHeight);

                    var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                    Window.Position = new Point(
                        (displayMode.Width - _windowedWidth) / 2,
                        (displayMode.Height - _windowedHeight) / 2);
                }
            }
            catch (Exception ex)
            {
                _isFullscreenBorderless = !fullscreen;
                System.Diagnostics.Debug.WriteLine($"SetBorderlessFullscreen failed: {ex.Message}");
            }
        }

        // ── Game settings persistence ───────────────────────────────────

        /// <summary>Loads settings from disk (main thread) and resizes the windowed client area to match, without re-saving.</summary>
        private void LoadAndApplyGameSettingsFromDisk()
        {
            try
            {
                _gameSettings = _desktopStorage.LoadSettingsAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load settings: {ex.Message}");
                _gameSettings = new GameSettings();
            }

            _gameSettings.NormalizeWindowSize();
            _windowedWidth = _gameSettings.WindowWidth;
            _windowedHeight = _gameSettings.WindowHeight;
            if (!_isFullscreenBorderless)
                SetWindowedResolution(_windowedWidth, _windowedHeight, persist: false);
        }

        private async void SaveGameSettingsAsync()
        {
            try
            {
                await _desktopStorage.SaveSettingsAsync(_gameSettings).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }

        private void SetWindowedResolution(int width, int height, bool persist = true)
        {
            _windowedWidth = width;
            _windowedHeight = height;
            if (persist)
            {
                _gameSettings.WindowWidth = width;
                _gameSettings.WindowHeight = height;
                SaveGameSettingsAsync();
            }

            if (GameBootstrapPolicy.ShouldSkipWindowedResizeWhenFullscreen(_isFullscreenBorderless)) return;

            try
            {
                Screen.SetSize(width, height);
                var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                Window.Position = GameBootstrapPolicy.ComputeCenteredWindowPosition(
                    displayMode.Width, displayMode.Height, width, height);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SetWindowedResolution failed: {ex.Message}");
            }
        }

        private async void OnContinueGame()
        {
            System.Diagnostics.Debug.WriteLine("Continue clicked - loading save game...");
            try
            {
                GameSession session;
                EntityId characterId;

                var splitSave = await _desktopStorage.TryLoadValidSplitSaveAsync();
                if (splitSave is null && _desktopStorage.SplitSaveFilesExist())
                {
                    splitSave = await _desktopStorage.TryLoadSplitSavePairAsync();
                    if (splitSave is not null)
                        System.Diagnostics.Debug.WriteLine("Continue: loaded split save pair without valid manifest.");
                }

                var saveDoc = splitSave is null && !_desktopStorage.SplitSaveFilesExist()
                    ? await _desktopStorage.LoadSaveGameAsync()
                    : null;

                var continueOutcome = GameBootstrapPolicy.ResolveContinueLoad(
                    splitSaveLoaded: splitSave is not null,
                    splitSaveFilesExist: _desktopStorage.SplitSaveFilesExist(),
                    legacySaveLoaded: saveDoc is not null);

                switch (continueOutcome)
                {
                    case GameBootstrapPolicy.ContinueLoadOutcome.SuccessFromSplit:
                    {
                        var (sessionDoc, worldDoc) = splitSave!.Value;
                        session = CoreGameEngine.Gameplay.Persistence.SaveGameSerializer.FromDocuments(sessionDoc, worldDoc, _definitionStore);
                        GameSessionStore.Current = session;
                        characterId = new CoreGameEngine.Items.Common.EntityId(sessionDoc.CharacterId);
                        _saveService.RestoreGameTime(sessionDoc);
                        break;
                    }
                    case GameBootstrapPolicy.ContinueLoadOutcome.SuccessFromLegacy:
                    {
                        session = CoreGameEngine.Gameplay.Persistence.SaveGameSerializer.FromDocument(saveDoc!, _definitionStore);
                        GameSessionStore.Current = session;
                        characterId = new CoreGameEngine.Items.Common.EntityId(saveDoc!.CharacterId);
                        _saveService.RestoreGameTime(saveDoc!);
                        break;
                    }
                    case GameBootstrapPolicy.ContinueLoadOutcome.NoLegacySaveFound:
                        System.Diagnostics.Debug.WriteLine("No save game found.");
                        return;
                    case GameBootstrapPolicy.ContinueLoadOutcome.SplitFilesPresentButUnloadable:
                        System.Diagnostics.Debug.WriteLine("Split save files exist but could not be loaded.");
                        return;
                    default:
                        return;
                }

                // Ensure items are loaded and character is resolved
                await _characterService.ItemStorage.LoadAsync();
                var all = await _characterService.GetAllAsync();
                var character = all.FirstOrDefault(c => c.Id == characterId);
                if (character != null)
                    _characterService.SetCurrentCharacter(character);

                Scene = new DungeonGameScene(
                    characterService: _characterService,
                    multiplayer: _multiplayer,
                    backToDungeonGen: GoToMainMenu,
                    definitionStore: _definitionStore,
                    derivedStatsService: _derivedStatsService,
                    onOpenCrafting: () => GoToCraftingFromGame(characterId),
                    onOpenSaveGame: () => GoToSaveGameScene(characterId),
                    audioSettings: _gameSettings,
                    gameTimeService: _gameTimeService);

                System.Diagnostics.Debug.WriteLine("Save game loaded successfully!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load save game: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            }
        }

        private void OnStartSinglePlayer()
        {
            System.Diagnostics.Debug.WriteLine("Single Player clicked - opening dungeon generation");

            var characterId = GameBootstrapPolicy.ResolveSinglePlayerCharacterId(
                _characterService.GetCurrentCharacter()?.Id);

            GoToDungeonGeneration(characterId);
        }

        private void OnStartMultiplayer()
        {
            System.Diagnostics.Debug.WriteLine("Multiplayer clicked - opening lobby");

            Scene = new MultiplayerLobbyScene(
                characterStore: _characterStore,
                multiplayer: _multiplayer,
                startDungeonGeneration: GoToDungeonGeneration,
                onCancel: GoToMainMenu,
                definitionStore: _definitionStore);
        }

        private void GoToDungeonGeneration(CoreGameEngine.Items.Common.EntityId characterId)
        {
            Scene = new DungeonGenerationScene(
                characterId: characterId,
                onComplete: request => GoToDungeonGame(request),
                onCancel: GoToMainMenu,
                onExplore3D: LaunchStride3D);
        }

        private async void GoToDungeonGame(GameStartRequest request)
        {
            var pipeline = new GameStartPipeline(_characterService);
            var session = await pipeline.ExecuteAsync(request);
            GameSessionStore.Current = session;

            Scene = new DungeonGameScene(
                characterService: _characterService,
                multiplayer: _multiplayer,
                backToDungeonGen: GoToMainMenu,
                definitionStore: _definitionStore,
                derivedStatsService: _derivedStatsService,
                onOpenCrafting: () => GoToCraftingFromGame(request.CharacterId),
                onOpenSaveGame: () => GoToSaveGameScene(request.CharacterId),
                audioSettings: _gameSettings,
                gameTimeService: _gameTimeService);
        }

        private void NavigateBackFromCraftingHub()
        {
            if (_craftingReturnToGameplay && GameSessionStore.Current is not null)
            {
                ReturnToDungeonGame(_craftingReturnCharacterId);
                return;
            }

            if (_craftingReturnToGameplay)
                System.Diagnostics.Debug.WriteLine("Crafting back: no active session; cannot return to dungeon.");

            _craftingReturnToGameplay = false;
            GoToMainMenu();
        }

        private void ReturnToDungeonGame(CoreGameEngine.Items.Common.EntityId characterId)
        {
            _craftingReturnToGameplay = false;

            if (GameSessionStore.Current is null)
            {
                System.Diagnostics.Debug.WriteLine("ReturnToDungeonGame: no active session.");
                GoToMainMenu();
                return;
            }

            Scene = new DungeonGameScene(
                characterService: _characterService,
                multiplayer: _multiplayer,
                backToDungeonGen: GoToMainMenu,
                definitionStore: _definitionStore,
                derivedStatsService: _derivedStatsService,
                onOpenCrafting: () => GoToCraftingFromGame(characterId),
                onOpenSaveGame: () => GoToSaveGameScene(characterId),
                audioSettings: _gameSettings,
                gameTimeService: _gameTimeService);
        }

        private void LaunchStride3D(SessionConfig config)
        {
            try
            {
                var exePath = FindStrideExe();
                if (exePath == null)
                {
                    var searchRoot = FindSolutionRoot(AppContext.BaseDirectory) ?? AppContext.BaseDirectory;
                    System.Console.Error.WriteLine($"[Explore 3D] Stride exe not found. Searched under: {searchRoot}");
                    System.Console.Error.WriteLine($"[Explore 3D] Expected: ThirdPersonPlatformer\\ThirdPersonPlatformer.Windows\\bin\\Debug\\net10.0-windows\\ThirdPersonPlatformer.Windows.exe");
                    Nez.Debug.Error("Explore 3D: Stride exe not found — build ThirdPersonPlatformer.Windows first (see console for details).");
                    return;
                }

                System.Console.WriteLine($"[Explore 3D] Launching: {exePath}");

                var tempFile = Path.Combine(Path.GetTempPath(), $"rdf_stride_{Environment.TickCount}.json");
                File.WriteAllText(tempFile, SessionConfigSerializer.ToJson(config));

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exePath)
                {
                    Arguments = $"--config \"{tempFile}\"",
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(exePath)!
                });
            }
            catch (Exception ex)
            {
                System.Console.Error.WriteLine($"[Explore 3D] Launch failed: {ex}");
                Nez.Debug.Error($"Explore 3D launch failed: {ex.Message}");
            }
        }

        private static string? FindStrideExe()
        {
            return "C:\\Users\\Kevin\\source\\repos\\RandomDungeonFighter2\\ThirdPersonPlatformer\\Bin\\Windows\\Debug\\win-x64\\ThirdPersonPlatformer.Windows.exe";

            //var root = FindSolutionRoot(AppContext.BaseDirectory);
            //if (root == null) return null;

            //foreach (var cfg in new[] { "Debug", "Release" })
            //{
            //    foreach (var rid in new[] { "win-x64", "win-x86", "win" })
            //    {
            //        // Stride Game Studio output path
            //        var stridePath = Path.Combine(root,
            //            "ThirdPersonPlatformer", "Bin", "Windows", cfg, rid,
            //            "ThirdPersonPlatformer.Windows.exe");
            //        if (File.Exists(stridePath)) return stridePath;

            //        // Standard .NET output path (fallback)
            //        var dotnetPath = Path.Combine(root,
            //            "ThirdPersonPlatformer", "ThirdPersonPlatformer.Windows",
            //            "bin", cfg, "net10.0-windows",
            //            "ThirdPersonPlatformer.Windows.exe");
            //        if (File.Exists(dotnetPath)) return dotnetPath;
            //    }
            //}
            //return null;
        }

        private static string? FindSolutionRoot(string startDir)
        {
            var dir = new DirectoryInfo(startDir);
            while (dir != null)
            {
                if (dir.GetFiles("*.sln").Length > 0) return dir.FullName;
                dir = dir.Parent;
            }
            return null;
        }

        private void OnCreateSelectCharacter()
        {
            System.Diagnostics.Debug.WriteLine("Opening Character Creation & Selection");
            Scene = new CharacterCreationAndSelection(
                characterStore: _characterStore,
                characterService: _characterService,
                definitionStore: _definitionStore,
                speciesStore: _speciesStore,
                onBack: GoToMainMenu
            );
        }

        private async Task<bool> OnSaveGame()
        {
            System.Diagnostics.Debug.WriteLine("Save Game clicked");
            var session = GameSessionStore.Current;
            var result = await _saveService.SaveAllAsync(session);
            if (result.Success)
                System.Diagnostics.Debug.WriteLine("Game saved successfully!");
            else
                System.Diagnostics.Debug.WriteLine($"Save completed with errors: {string.Join("; ", result.Errors)}");
            return result.Success;
        }

        private void GoToSaveGameScene(CoreGameEngine.Items.Common.EntityId characterId)
        {
            Scene = new SaveGameScene(
                onSave: OnSaveGame,
                onBack: () => ReturnToDungeonGame(characterId),
                onQuitToLobby: GoToMainMenu);
        }

        private void GoToCraftingFromGame(CoreGameEngine.Items.Common.EntityId characterId)
        {
            System.Diagnostics.Debug.WriteLine("Opening Crafting Hub from gameplay");
            _craftingReturnToGameplay = true;
            _craftingReturnCharacterId = characterId;

            // All sub-scene "Back" buttons must return to this hub (which itself goes back to the dungeon),
            // not the main-menu-targeted GoToCraftingHub().
            void BackToThisHub() => GoToCraftingFromGame(characterId);

            Scene = new CraftingHubScene(
                onCreateNewItem: () =>
                {
                    System.Diagnostics.Debug.WriteLine("Create New Item clicked (from game)");
                    Scene = new AssemblyCanvasScene(
                        partService: _partService,
                        definitionStore: _definitionStore,
                        assemblyService: _assemblyService,
                        queryService: _queryService,
                        snapFacade: _snapFacade,
                        validationService: _validationService,
                        fabricationService: _fabricationService,
                        analysisService: _analysisService,
                        initialPart: null,
                        character: _characterService.GetCurrentCharacter(),
                        onItemComplete: OnItemComplete,
                        onBack: BackToThisHub);
                },
                onBrowseTemplates: () =>
                {
                    System.Diagnostics.Debug.WriteLine("Browse Templates clicked (from game)");
                    Scene = new TemplateBrowserScene(
                        templateStorage: _templateStorage,
                        onTemplateSelected: t => { System.Diagnostics.Debug.WriteLine($"Template selected: {t.Name}"); BackToThisHub(); },
                        onBack: BackToThisHub);
                },
                onManageMaterials: () =>
                {
                    System.Diagnostics.Debug.WriteLine("Manage Materials clicked (from game)");
                    var scrapList = GameSessionStore.Current?.SphereDigStates.Values
                        .SelectMany(s => s.PlacedObjects)
                        .Where(p => p.IsScrap && p.IsActive)
                        .ToList();
                    Scene = new ProcessingScene(
                        onBack: BackToThisHub,
                        defs: _definitionStore,
                        processingService: _processingService,
                        character: _characterService.GetCurrentCharacter(),
                        characterService: _characterService,
                        scrapObjects: scrapList,
                        onScrapConsumed: _ => { });
                },
                onBuildParts: () =>
                {
                    System.Diagnostics.Debug.WriteLine("Build Parts clicked (from game)");
                    Scene = new PartAuthoringScene(_partService, BackToThisHub);
                },
                onForge: () =>
                {
                    System.Diagnostics.Debug.WriteLine("Forge clicked (from game)");
                    Scene = new ForgeScene(onBack: BackToThisHub);
                },
                onBack: NavigateBackFromCraftingHub);
        }

        private void OnOpenSettings()
        {
            System.Diagnostics.Debug.WriteLine("Opening Settings");
            GoToSettings();
        }

        private void OnOpenControlTesting()
        {
            System.Diagnostics.Debug.WriteLine("Opening Control Testing");
            GoToControlTesting();
        }

        private void OnOpenParticleGraphicsTest()
        {
            Scene = new ParticleGraphicsTestScene(onBack: GoToMainMenu);
        }

        private void GoToSettings()
        {
            Scene = new SettingsScene(
                onBack: GoToMainMenu,
                onApplyWindowResolution: (w, h) => SetWindowedResolution(w, h),
                onFullscreenChanged: SetBorderlessFullscreen,
                onMasterVolumeChanged: v => { _gameSettings.MasterVolume = v; SaveGameSettingsAsync(); },
                onMusicVolumeChanged: v => { _gameSettings.MusicVolume = v; SaveGameSettingsAsync(); },
                onEffectsVolumeChanged: v => { _gameSettings.EffectsVolume = v; SaveGameSettingsAsync(); },
                onMuteChanged: m => { _gameSettings.AudioMuted = m; SaveGameSettingsAsync(); },
                currentWidth: _windowedWidth,
                currentHeight: _windowedHeight,
                currentFullscreen: _isFullscreenBorderless,
                currentMasterVolume: _gameSettings.MasterVolume,
                currentMusicVolume: _gameSettings.MusicVolume,
                currentEffectsVolume: _gameSettings.EffectsVolume,
                currentMuted: _gameSettings.AudioMuted
            );
        }

        private void GoToButtonTesting()
        {
            Scene = new ButtonTestingScene(
                onBack: GoToControlTesting
            );
        }

        private void GoToSelectBoxTesting()
        {
            Scene = new SelectBoxTestingScene(
                onBack: GoToControlTesting
            );
        }

        private void GoToControlTesting()
        {
            Scene = new ControlTestingScene(
                onBack: GoToMainMenu,
                onButtonTesting: GoToButtonTesting,
                onSelectBoxTesting: GoToSelectBoxTesting
            );
        }

        private void GoToCraftingHub()
        {
            _craftingReturnToGameplay = false;
            Scene = new CraftingHubScene(
                onCreateNewItem: OnCreateNewItem,
                onBrowseTemplates: OnBrowseTemplates,
                onManageMaterials: OnManageMaterials,
                onBuildParts: OnBuildParts,
                onForge: OnForge,
                onBack: NavigateBackFromCraftingHub
            );
        }

        private void OnCreateNewItem()
        {
            System.Diagnostics.Debug.WriteLine("Create New Item clicked - navigating to Assembly Canvas");
            GoToAssemblyCanvas(null);
        }

        private void GoToPartLibrary()
        {
            Scene = new PartLibraryScene(
                partService: _partService,
                onPartSelected: OnPartSelected,
                onBack: GoToCraftingHub
            );
        }

        private void OnPartSelected(PartAuthoringDefinition part)
        {
            System.Diagnostics.Debug.WriteLine($"Game1.OnPartSelected called");
            System.Diagnostics.Debug.WriteLine($"  Part is null: {part == null}");
            if (part != null)
            {
                System.Diagnostics.Debug.WriteLine($"  Part: {part.DisplayName} ({part.Category})");
            }
            
            GoToAssemblyCanvas(part);
        }

        private void GoToAssemblyCanvas(PartAuthoringDefinition initialPart)
        {
            System.Diagnostics.Debug.WriteLine($"Game1.GoToAssemblyCanvas called");
            System.Diagnostics.Debug.WriteLine($"  initialPart is null: {initialPart == null}");
            if (initialPart != null)
            {
                System.Diagnostics.Debug.WriteLine($"  initialPart: {initialPart.DisplayName}");
            }
            
            Scene = new AssemblyCanvasScene(
                partService: _partService,
                definitionStore: _definitionStore,
                assemblyService: _assemblyService,
                queryService: _queryService,
                snapFacade: _snapFacade,
                validationService: _validationService,
                fabricationService: _fabricationService,
                analysisService: _analysisService,
                initialPart: initialPart,
                character: _characterService.GetCurrentCharacter(),
                onItemComplete: OnItemComplete,
                onBack: GoToCraftingHub
            );
        }

        private async void OnItemComplete(ItemInstance item)
        {
            System.Diagnostics.Debug.WriteLine($"Item completed: {item.ItemId}");

            var currentChar = _characterService.GetCurrentCharacter();
            if (currentChar != null)
            {
                var result = _characterService.Dispatcher.Dispatch<StoreItemCommandResult>(
                    new StoreItemCommand(currentChar.Id, item));

                if (result.Success)
                {
                    System.Diagnostics.Debug.WriteLine($"Item {item.ItemId} added to {currentChar.Name}'s inventory");
                    await _characterService.SaveCurrentCharacterAsync();
                }
                else
                    System.Diagnostics.Debug.WriteLine($"Store failed: {result.Error}");
            }
            else
            {
                _characterService.ItemStorage.StoreItem(item);
                System.Diagnostics.Debug.WriteLine("No current character set - item stored but not assigned");
            }

            if (_craftingReturnToGameplay)
                GoToCraftingFromGame(_craftingReturnCharacterId);
            else
                GoToCraftingHub();
        }

        private void OnBrowseTemplates()
        {
            System.Diagnostics.Debug.WriteLine("Browse Templates clicked - navigating to Template Browser");
            GoToTemplateBrowser();
        }

        private void GoToTemplateBrowser()
        {
            Scene = new TemplateBrowserScene(
                templateStorage: _templateStorage,
                onTemplateSelected: OnTemplateSelected,
                onBack: GoToCraftingHub
            );
        }

        private void OnTemplateSelected(ItemTemplate template)
        {
            System.Diagnostics.Debug.WriteLine($"Template selected: {template.Name}");
            GoToCraftingHub();
        }

        private void OnManageMaterials()
        {
            System.Diagnostics.Debug.WriteLine("Manage Materials clicked - navigating to Processing");
            GoToProcessing();
        }

        private void OnBuildParts()
        {
            System.Diagnostics.Debug.WriteLine("Build Parts clicked");
            
            if (_partService == null)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: _partService is null!");
                return;
            }
            
            Scene = new PartAuthoringScene(_partService, GoToCraftingHub);
        }

        private void OnForge()
        {
            System.Diagnostics.Debug.WriteLine("Forge clicked - navigating to Forge");
            GoToForge();
        }

        private void GoToForge()
        {
            Scene = new ForgeScene(onBack: GoToCraftingHub);
        }
        
        private void GoToProcessing()
        {
            Scene = new ProcessingScene(
                onBack: GoToCraftingHub,
                defs: _definitionStore,
                processingService: _processingService,
                character: _characterService.GetCurrentCharacter(),
                characterService: _characterService
            );
        }
    }
}
