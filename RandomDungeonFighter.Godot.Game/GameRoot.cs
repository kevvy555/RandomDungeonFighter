using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Arena;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;
using RandomDungeonFighter.Godot.GraphicsEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.Godot.Game.Input;
using RandomDungeonFighter.Godot.UI.Navigation;
using RandomDungeonFighter.Godot.UI.Controls;
using RandomDungeonFighter.Godot.UI.Screens;
using RandomDungeonFighter.Godot.UI.World;
using RandomDungeonFighter.Godot.Game.Application;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Game;

public partial class GameRoot : Node
{
    private readonly CancellationTokenSource _lifetime = new();
    private GameServices? _services;
    private SceneHost? _scenes;
    private Task? _startup;
    private Task? _shutdown;
    private Task<SaveResult>? _deathSave;
    private GameOverScreen? _gameOverScreen;
    private ProcessingScreen? _processingScreen;
    private AssemblyCanvasScreen? _assemblyScreen;
    private bool _deathSaved;
    private Task<GameSession>? _resume;
    private Task<GameSession>? _networkStart;
    private EntityId? _networkCharacter;
    private readonly System.Collections.Concurrent.ConcurrentQueue<SessionConfig> _pendingNetworkStarts = new();
    private DungeonHud? _hud;
    private ArenaRuntime? _arena;
    private ArenaFightScreen? _arenaScreen;
    private ArenaConfig _arenaConfig=new();
    private GameSession? _browserSession;
    private WorldCameraState? _campaignCamera;
    private bool _campaignDiagnosticsVisible;
    private PhysicalDungeonId? _trackedEntrance;
    private DefinitionId? _selectedLibraryPart;
    private DefinitionId? _assemblyInitialPart;
    private PhysicalAssemblyDraft? _pendingAssemblyDraft;
    private readonly HashSet<PhysicalDungeonId> _knownCompletedDungeons=new();
    private float _completionSeconds;
    private string _completionMessage=string.Empty;
    private PhysicalSaveBinding? _saveBinding;
    private bool _initialized;
    private bool _startupValidation;
    private GameFlowScreen? _mountedScreen;
    private PhysicalWorldPresentation? _physicalPresentation;
    private LegacyWorldTextures? _worldTextures;
    private LegacyCreatureTextures? _creatureTextures;
    private LegacyWorldTextures WorldTextures => _worldTextures ??= new(Path.Combine(AppContext.BaseDirectory,"Textures"));
    private LegacyCreatureTextures CreatureTextures => _creatureTextures ??= new(Path.Combine(AppContext.BaseDirectory,"Textures"));
    private WorldDebugOverlay? _worldDiagnostics;
    private LimbInspectionPreview? _limbPreview;
    private PhysicalSoundPlayer? _sound;
    private FloatingCombatFeedback? _feedback;
    private readonly System.Collections.Concurrent.ConcurrentQueue<GameFlowState> _pendingFlow = new();

    public ScreenRoutes<Control> Routes { get; } = new();
    public GodotInputActionSource DungeonInput { get; } = new(new DungeonKeyMap());
    public GodotInputActionSource AssemblyInput { get; } = new(new AssemblyKeyMap());
    public GodotInputActionSource ProcessingInput { get; } = new(new ProcessingKeyMap());
    public bool WorldInputBlocked { get; set; }
    private bool _attackHeld;
    private bool _mouseLookRequested=true;

    private Control CreateBodyDamageScreen()
    {
        var character=Services.Characters.CurrentCharacter??throw new InvalidOperationException("No current character.");
        var catalog=Services.Catalog??throw new InvalidOperationException("Character definitions unavailable.");
        var palette=new TerrainMaterialPalette(new MaterialColorLookup(catalog.Definitions),CreatureTextures);
        return new BodyDamageScreen(character,Services.App.Flow.BackFromBodyDamage,(organs,select)=>
        {
            var preview=new AnatomyInspectionPreview(character,catalog.SpeciesDefinitions.GetDefinition(character.SpeciesId),
                palette,Services.Items.GetItem,organs,BodyDamageScreen.ConditionColor,select);
            return new AnatomyPreviewBinding(preview.Root,preview.SetSelection,preview.ResetView,preview.SetEquipmentVisible);
        }).Root;
    }

    private Control CreateCharacterPreview(RandomDungeonFighter.CoreGameEngine.Models.Character character)
    {
        var catalog = Services.Catalog ?? throw new InvalidOperationException("Character definitions unavailable.");
        var preview = new LimbInspectionPreview(character,
            catalog.SpeciesDefinitions.GetDefinition(character.SpeciesId),
            new TerrainMaterialPalette(new MaterialColorLookup(catalog.Definitions),CreatureTextures), Services.Items.GetItem);
        return preview.Root;
    }

    private IEnumerable<GodotInputActionSource> InputSources
    {
        get
        {
            yield return DungeonInput;
            yield return AssemblyInput;
            yield return ProcessingInput;
        }
    }

    public override void _Input(InputEvent inputEvent)
    {
        if(TryHandleBodyShortcut(inputEvent)||TryHandleDungeonMouseLook(inputEvent))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (inputEvent is not InputEventKey key || key.Echo)
            return;
        var physical = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
        if (GodotPhysicalKeyTranslator.Translate(physical, key.Location) is { } gameKey)
            foreach (var source in InputSources)
                source.SetKey(gameKey, key.Pressed);
    }

    private bool TryHandleBodyShortcut(InputEvent inputEvent)
    {
        if(!_initialized||_services is null||_mountedScreen!=GameFlowScreen.Dungeon||
            Services.App.Flow.State.Screen!=GameFlowScreen.Dungeon||WorldInputBlocked||
            GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit||
            inputEvent is not InputEventKey {Pressed:true,Echo:false} key)return false;
        var physical=key.PhysicalKeycode!=Key.None?key.PhysicalKeycode:key.Keycode;
        if(physical!=Key.B)return false;
        ReleaseMouseCapture();
        ResetInput();
        Services.App.Flow.GoToBodyDamage();
        return true;
    }

    private GameSessionController? ActiveGroundController()
    {
        if(!_initialized||_services is null||_mountedScreen!=Services.App.Flow.State.Screen)return null;
        var controller=_mountedScreen switch
        {
            GameFlowScreen.Dungeon=>Services.Session.Controller,
            GameFlowScreen.ArenaFight when _arena?.Fight.Outcome is null=>_arena?.Controller,
            _=>null
        };
        return controller is {IsPlaying:true}&&controller.GetPhysicalPlayerView().Context is (PhysicalMovementContext.Underground or PhysicalMovementContext.Surface)
            ?controller:null;
    }

    private bool MouseCaptured=>global::Godot.Input.MouseMode==global::Godot.Input.MouseModeEnum.Captured;

    private void RefreshMouseCapture()
    {
        var controller=ActiveGroundController();
        var desired=_mouseLookRequested&&controller is not null&&_physicalPresentation is { } presentation&&
            (presentation.CameraControls.Cinematic||DungeonMouseLook.SupportsMouseLook(controller.GetPhysicalPlayerView().Context,presentation.CameraControls.FirstPerson))&&
            !WorldInputBlocked&&_worldDiagnostics?.Root.Visible!=true;
        if(desired==MouseCaptured)return;
        if(desired)
        {
            GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
            global::Godot.Input.MouseMode=global::Godot.Input.MouseModeEnum.Captured;
        }
        else ReleaseMouseCapture();
    }

    private void ReleaseMouseCapture()
    {
        if(MouseCaptured)global::Godot.Input.MouseMode=global::Godot.Input.MouseModeEnum.Visible;
        _attackHeld=false;
    }

    private void OnWorldFocusExited()
    {
        _mouseLookRequested=false;
        ReleaseMouseCapture();
        ResetInput();
    }

    private bool TryHandleDungeonMouseLook(InputEvent inputEvent)
    {
        if(ActiveGroundController() is not { } controller||_physicalPresentation is not { } presentation||
            WorldInputBlocked)return false;
        if(inputEvent is InputEventKey {Pressed:true,Echo:false} key&&
            GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit))
        {
            var physical=key.PhysicalKeycode!=Key.None?key.PhysicalKeycode:key.Keycode;
            if(physical==Key.Tab)
            {
                _mouseLookRequested=!_mouseLookRequested;
                RefreshMouseCapture();
                return true;
            }
            if(physical==Key.M&&!presentation.CameraControls.FirstPerson&&_worldDiagnostics?.Root.Visible!=true)
            {
                presentation.CameraControls.ToggleCinematic();
                ResetInput();
                if(presentation.CameraControls.Cinematic)_mouseLookRequested=true;
                RefreshMouseCapture();
                return true;
            }
            if(physical==Key.C)
            {
                presentation.CameraControls.TogglePerspective();
                RefreshMouseCapture();
                return true;
            }
        }
        var context=controller.GetPhysicalPlayerView().Context;
        if(!MouseCaptured||_worldDiagnostics?.Root.Visible==true)return false;
        if(presentation.CameraControls.Cinematic)
        {
            if(inputEvent is InputEventMouseMotion orbit)
            {
                presentation.CameraControls.OrbitMouse(orbit.Relative.X,orbit.Relative.Y);
                return true;
            }
            if(inputEvent is InputEventMouseButton inspectMouse)
            {
                if(inspectMouse.Pressed&&(inspectMouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown))
                    presentation.CameraControls.ZoomStep(inspectMouse.ButtonIndex==MouseButton.WheelUp?1:-1);
                return true;
            }
            return false;
        }
        if(!DungeonMouseLook.SupportsMouseLook(context,presentation.CameraControls.FirstPerson))return false;
        if(inputEvent is InputEventMouseMotion motion)
        {
            controller.FacingAngle=DungeonMouseLook.Turn(controller.FacingAngle,motion.Relative.X,context);
            presentation.CameraControls.LookVertical(motion.Relative.Y);
            return true;
        }
        if(inputEvent is not InputEventMouseButton mouse)return false;
        if(mouse.ButtonIndex==MouseButton.Left)
        {
            _attackHeld=mouse.Pressed;
            if(mouse.Pressed)
                (_arena?.Frame??Services.PhysicalFrame)?.RequestPlayerAttack(presentation.AimDirection(mouse.Position,controller.FacingAngle));
            return true;
        }
        if(!mouse.Pressed)return false;
        if(mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            presentation.CameraControls.ZoomStep(mouse.ButtonIndex==MouseButton.WheelUp?1:-1);
            return true;
        }
        if(mouse.ButtonIndex==MouseButton.Right)
        {
            if(_mountedScreen==GameFlowScreen.Dungeon)
                Services.PhysicalFrame?.Interact(controller,presentation.AimDirection(mouse.Position,controller.FacingAngle));
            return true;
        }
        return false;
    }

    private void ResetInput()
    {
        _attackHeld=false;
        _services?.PhysicalFrame?.ClearPendingActions();
        _arena?.Frame.ClearPendingActions();
        foreach (var source in InputSources)
            source.Reset();
    }
    public GameServices Services => _services ?? throw new InvalidOperationException("Services are not initialized.");

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        GetWindow().FocusExited += OnWorldFocusExited;
        _scenes = new SceneHost(GetNode<Node3D>("World"), GetNode<Control>("Interface/Screen"));
        GetNode<Control>("Interface/Screen").Theme = GameTheme.Create();
        ShowStatus("Loading game data...");
        try
        {
            _startupValidation=OS.GetCmdlineUserArgs().Contains("--validate-startup");
            // Explicit validation mode never touches the player's normal
            // character/settings store. A fresh disposable store is required.
            var validationPath=_startupValidation?System.Environment.GetEnvironmentVariable("RDF_VALIDATION_STORE"):null;
            if(_startupValidation&&(string.IsNullOrWhiteSpace(validationPath)||!Path.IsPathFullyQualified(validationPath)||
                Directory.Exists(validationPath)&&Directory.EnumerateFileSystemEntries(validationPath).Any()))
                throw new InvalidOperationException("Startup validation requires a new empty absolute RDF_VALIDATION_STORE.");
            _services = GameServices.CreateDesktop(appDataPath:validationPath);
            _sound = new PhysicalSoundPlayer(Path.Combine(AppContext.BaseDirectory,"Sounds"));
            _startup = _services.InitializeAsync(_lifetime.Token);
        }
        catch (Exception error)
        {
            ReportFailure("Startup failed", error);
        }
    }

    public override void _Process(double delta)
    {
        if (_startup is { IsCompleted: true } startup)
        {
            _startup = null;
            if (startup.IsCompletedSuccessfully)
            {
                _initialized = true;
                if (Services.Storage is { } storage && Services.SaveGame is { } saves)
                    _saveBinding = new PhysicalSaveBinding(storage, saves, Services.Session, Services.Characters,Services.PhysicalFrame);
                try { GodotSettingsApplier.Apply(GetWindow(), Services.Settings.GetCached()); }
                catch (Exception error) { GD.PushError("Unable to apply saved settings: " + error); }
                try
                {
                    RegisterMenuRoutes();
                    Routes.RequireCompleteRegistration();
                }
                catch (Exception error)
                {
                    _initialized = false;
                    ReportFailure("Screen registration failed", error);
                    return;
                }
                Services.App.Flow.StateChanged += QueueFlowChange;
                Services.Multiplayer.GameStarted += QueueNetworkStart;
                OnFlowChanged(Services.App.Flow.State);
                if(_startupValidation)
                {
                    if(_mountedScreen!=GameFlowScreen.MainMenu)
                    {
                        ReportFailure("Startup validation failed",new InvalidOperationException("Main menu was not mounted."));
                        return;
                    }
                    if(Services.AnatomyCalibration?.MetresPerTile!=GameServices.ProductionMetresPerTile)
                    {
                        ReportFailure("Startup validation failed",new InvalidOperationException("Production anatomy calibration was not installed."));
                        return;
                    }
                    GD.Print($"RDF_PRODUCTION_METRES_PER_TILE={Services.AnatomyCalibration.MetresPerTile}");
                    GD.Print("RDF_STARTUP_VALIDATION_PASS");
                    GetTree().Quit(0);
                    return;
                }
            }
            else if (startup.Exception is { } error)
                ReportFailure("Startup failed", error.GetBaseException());
        }

        PollDeathSave();
        PollResume();
        if (_initialized) PollNetworkStart();
        while (_pendingFlow.TryDequeue(out var nextState))
            OnFlowChanged(nextState);

        RefreshMouseCapture();
        var focus = GetViewport().GuiGetFocusOwner();
        var textFocus = focus is LineEdit or TextEdit;
        var dungeonUiFocus = !MouseCaptured && focus is not null;
        var hovered=GetViewport().GuiGetHoveredControl();
        var diagnosticHover=!MouseCaptured&&_worldDiagnostics is {Root.Visible:true} debug&&hovered is not null&&
            (hovered==debug.Root||debug.Root.IsAncestorOf(hovered));
        if(dungeonUiFocus||diagnosticHover||(!MouseCaptured&&hovered is BaseButton)||WorldInputBlocked||
            _mountedScreen is not (GameFlowScreen.Dungeon or GameFlowScreen.ArenaFight)||
            !global::Godot.Input.IsMouseButtonPressed(MouseButton.Left))_attackHeld=false;
        DungeonInput.BeginFrame(dungeonUiFocus || diagnosticHover || WorldInputBlocked || _mountedScreen is not (GameFlowScreen.Dungeon or GameFlowScreen.ArenaFight));
        AssemblyInput.BeginFrame(textFocus || _mountedScreen != GameFlowScreen.AssemblyCanvas);
        ProcessingInput.BeginFrame(textFocus || _mountedScreen != GameFlowScreen.Processing);

        if (_arena is not null && _mountedScreen==GameFlowScreen.ArenaFight)
        {
            try{AdvanceArena(delta);}
            catch(Exception error){UnmountPhysicalWorld();_mountedScreen=null;ReportFailure("Unable to update arena",error);}
        }
        else if (_physicalPresentation is not null && _services?.Session.PhysicalWorld is { } physical)
        {
            try
            {
                if (_mountedScreen == GameFlowScreen.Dungeon && _services.Session.Controller is { } controller)
                {
                    if (DungeonInput.WasPressed(InputAction.OpenMenu))
                    {
                        Services.App.Flow.GoToSaveGame();
                        return;
                    }
                    if (DungeonInput.WasPressed(InputAction.ToggleInventory))
                    {
                        Services.App.Flow.GoToInventory();
                        return;
                    }
                    if (DungeonInput.WasPressed(InputAction.OpenCrafting))
                    {
                        Services.App.Flow.GoToCraftingHub();
                        return;
                    }
                    var vertical=(DungeonInput.IsPressed(InputAction.MoveZUp)?1:0)-
                        (DungeonInput.IsPressed(InputAction.MoveZDown)?1:0);
                    var seconds=(float)Math.Clamp(delta,0,.1);
                    var frame = Services.PhysicalFrame ?? throw new InvalidOperationException("Physical frame services are not initialized.");
                    ApplyGameplayShortcuts(controller);
                    SubmitPhysicalActions(frame,controller);
                    frame.Advance(controller, DungeonMouseLook.Movement(DungeonInput.ReadMovement(),controller.GetPhysicalPlayerView().Context), vertical, seconds);
                    if (Services.Characters.CurrentCharacter?.IsDead == true)
                    {
                        _deathSaved = false;
                        ResetInput();
                        Services.App.Flow.GoToGameOver();
                        return;
                    }
                    UpdateCameraControls(seconds);
                }
                physical.Refresh();
                var motion = Services.Session.Controller;
                var animation = new CreatureMotionFrame((float)Math.Clamp(delta, 0, .1),
                    motion?.EffectiveSpeedTilesPerSecond ?? 0, motion?.IsPhysicalGrounded ?? false,
                    motion?.IsJumping == true ? motion.JumpProgress : null);
                _physicalPresentation.Refresh(physical.Player, physical.Origin.Mapper, Services.Characters.CurrentCharacter, animation, Services.Multiplayer.RemotePlayerStates);
                if(_sound is { } sound&&Services.PhysicalFrame is { } soundFrame)
                {
                    sound.Advance(delta,physical.Origin.Mapper);
                    foreach(var cue in soundFrame.DrainSoundCues())
                        sound.Play(cue,_physicalPresentation.Root,physical.Origin.Mapper,physical.Player.Position);
                }
                if(Services.PhysicalFrame is { } feedbackFrame)RefreshFeedback(feedbackFrame,physical,(float)Math.Clamp(delta,0,.1));
                if(_worldDiagnostics?.LimbPreviewActive==true)_limbPreview?.Refresh((float)Math.Clamp(delta,0,.1));
                var diagnosticCharacter=Services.Characters.CurrentCharacter;
                _worldDiagnostics?.Update(physical.Player,physical.Stream,_physicalPresentation.CameraControls.FieldOfView,
                    diagnosticCharacter is null?null:Services.PhysicalFrame?.GetPose(diagnosticCharacter.Id),
                    motion?.IsPhysicalGrounded??false,motion?.EffectiveSpeedTilesPerSecond??0,delta,motion?.CurrentDigState);
                var character = Services.Characters.CurrentCharacter;
                var weapon = character?.MainHandItemId is { } weaponId ? Services.Items.GetItem(weaponId) : null;
                _hud?.Refresh(character, physical.Player, weapon, motion?.SpeedTilesPerSecond,Services.PhysicalFrame?.LastAction);
                if(motion is not null)
                {
                    _physicalPresentation.UpdateDiagnostics(motion,physical.Origin.Mapper,delta);
                    _hud?.RefreshLocation(PhysicalLocationStatus.Describe(motion.Session,physical.Player,
                        motion.EffectiveSpeedTilesPerSecond,motion.IsPhysicalGrounded,motion.PhysicalMotionState));
                    RefreshDungeonStatus(motion.Session,physical.Player,(float)Math.Clamp(delta,0,.1));
                }
            }
            catch (Exception error)
            {
                _mountedScreen = null;
                UnmountPhysicalWorld();
                ReportFailure("Unable to update physical world", error);
            }
        }

        if (_shutdown is not { IsCompleted: true } shutdown)
            return;

        _shutdown = null;
        if (shutdown.IsCompletedSuccessfully)
            GetTree().Quit();
        else
            ReportFailure("Unable to save settings. Close again to retry.",
                shutdown.Exception?.GetBaseException() ?? new OperationCanceledException());
    }

    public override void _Notification(int what)
    {
        if (what != NotificationWMCloseRequest || _shutdown is not null)
            return;

        if (_services?.App.Flow.State.Screen == GameFlowScreen.GameOver && !_deathSaved)
        {
            if (_gameOverScreen is not null && _deathSave is null) BeginDeathSave();
            return;
        }

        if (!_initialized || _services is null)
        {
            _lifetime.Cancel();
            GetTree().Quit();
            return;
        }

        try
        {
            _shutdown = _services.PersistAsync(_lifetime.Token);
        }
        catch (Exception error)
        {
            ReportFailure("Unable to save settings. Close again to retry.", error);
        }
    }

    private void RegisterMenuRoutes()
    {
        var flow = Services.App.Flow;
        Routes.Register(GameFlowScreen.MainMenu, _ => MainMenuScreen.Create(flow,
            Services.Characters.CurrentCharacter is { IsDead: false } selected ? selected.Name : null, _saveBinding?.HasSave == true ? BeginResume : null,
            () => _Notification((int)NotificationWMCloseRequest)));
        Routes.Register(GameFlowScreen.CharacterSelection, _ => new CharacterSelectionScreen(
            Services.CharacterSelection ?? throw new InvalidOperationException("Character definitions are unavailable."),
            flow.GoToMainMenu, CreateCharacterPreview).Root);
        Routes.Register(GameFlowScreen.Settings, _ => new SettingsScreen(
            Services.Settings.GetCached(), GetWindow().Size,
            settings => Services.Settings.SaveAsync(settings, _lifetime.Token),
            settings => GodotSettingsApplier.Apply(GetWindow(), settings), flow.GoToMainMenu).Root);
        Routes.Register(GameFlowScreen.MultiplayerLobby, _ => new MultiplayerLobbyScreen(
            Services.CreateLobby(Services.Multiplayer.IsConnected ? _networkCharacter : null), id => _networkCharacter = id,
            id => flow.GoToDungeonGeneration(id, GameFlowScreen.MultiplayerLobby),
            flow.GoToMainMenu).Root);
        Routes.Register(GameFlowScreen.DungeonGeneration, CreateDungeonGenerationScreen);
        Routes.Register(GameFlowScreen.ArenaSetup,_=>ArenaSetupScreen.Create(_arenaConfig,StartArena,flow.GoToMainMenu,
            Services.Catalog!.Definitions,Services.Crafting.Derived));
        Routes.Register(GameFlowScreen.ArenaFight,_=>CreateArenaFightScreen());
        Routes.Register(GameFlowScreen.BodyGeneration,_=>BodyGenerationRoute.Create(flow.GoToMainMenu));
        Routes.Register(GameFlowScreen.WorldGenerationLab,_=>WorldGenerationLabRoute.Create(flow.GoToMainMenu));
        Routes.Register(GameFlowScreen.Dungeon, _ =>
        {
            _hud = new DungeonHud(flow.GoToSaveGame, flow.GoToCraftingHub, flow.GoToBodyDamage, flow.GoToInventory, Services.Catalog?.Definitions,flow.GoToDungeonBrowser);
            return _hud.Root;
        });
        Routes.Register(GameFlowScreen.DungeonBrowser,_=>
        {
            var session=GameSessionStore.Current??throw new InvalidOperationException("No active dungeon session.");
            EnsureBrowserSession(session);
            var controller=Services.Session.AttachCurrent();
            return new DungeonBrowserScreen(session,Services.Catalog?.Definitions,_trackedEntrance,
                target=>_trackedEntrance=target,flow.BackFromDungeonBrowser,
                controller.GetPhysicalPlayerView(),controller.TryTravelToPhysicalSurfaceEntry).Root;
        });
        Routes.Register(GameFlowScreen.Inventory,_=>CreateInventoryScreen());
        Routes.Register(GameFlowScreen.ControlTesting,_=>ControlTestingScreen.Create(flow.GoToMainMenu));
        Routes.Register(GameFlowScreen.CraftingHub, _ => CraftingHubScreen.Create(flow));
        Routes.Register(GameFlowScreen.PartLibrary,_=>
        {
            var parts=Services.Catalog?.Parts??throw new InvalidOperationException("Part library unavailable.");
            var preview=new PartDefinitionPreview();
            return new PartLibraryScreen(parts,preview.Root,preview.SetPart,_selectedLibraryPart,
                id=>_selectedLibraryPart=id,flow.ReturnToCraftingHub,
                assembly:flow.HasCraftingCharacter?id=>{_assemblyInitialPart=id;flow.GoToAssemblyCanvas();}:null,authoring:flow.GoToPartAuthoring).Root;
        });
        Routes.Register(GameFlowScreen.PartAuthoring,_=>
        {
            var parts=Services.Catalog?.Parts??throw new InvalidOperationException("Part library unavailable.");
            var preview=new PartDefinitionPreview();
            var screen=new PartAuthoringScreen(new RandomDungeonFighter.CoreGameEngine.Items.Definitions.PartAuthoringEditor(parts),
                preview.Root,preview.SetPart,_selectedLibraryPart,id=>_selectedLibraryPart=id,flow.BackFromPartAuthoring);
            preview.AnchorPicked+=screen.SelectAnchor;
            preview.SurfacePicked+=screen.AddAt;
            return screen.Root;
        });
        Routes.Register(GameFlowScreen.AssemblyCanvas,CreateAssemblyScreen);
        Routes.Register(GameFlowScreen.TemplateBrowser,_=>CreateTemplateBrowser());
        Routes.Register(GameFlowScreen.Processing,_=>CreateProcessingScreen());
        Routes.Register(GameFlowScreen.Forge, _ => ForgeScreen.Create(flow));
        Routes.Register(GameFlowScreen.BodyDamage, _ => CreateBodyDamageScreen());
        Routes.Register(GameFlowScreen.SaveGame, _ => new SaveGameScreen(
            () => (_saveBinding ?? throw new InvalidOperationException("Save storage unavailable.")).SaveAsync(_lifetime.Token),
            flow.BackFromSaveGame, flow.GoToMainMenu).Root);
        Routes.Register(GameFlowScreen.GameOver, _ =>
        {
            _deathSaved = false;
            _gameOverScreen = new GameOverScreen(Services.Characters.CurrentCharacter?.DeathState?.CauseOfDeath,
                BeginDeathSave, LeaveGameOver);
            BeginDeathSave();
            return _gameOverScreen.Root;
        });
    }

    private Control CreateProcessingScreen()
    {
        var flow=Services.App.Flow;
        var catalog=Services.Catalog??throw new InvalidOperationException("Definitions unavailable.");
        var character=Services.Characters.CurrentCharacter??throw new InvalidOperationException("Select a character before processing.");
        var session=flow.IsCraftingFromDungeon?GameSessionStore.Current:null;
        // Legacy in-game workshop exposes scrap across the active session's bodies;
        // retain that scope without introducing a new pickup/reach rule.
        var work=new ProcessingWorkspace(character,catalog.Definitions,Services.Crafting.Processing,
            ()=>session?.CharacterId==character.Id?session.SphereDigStates.Values.SelectMany(b=>b.PlacedObjects).ToArray():Array.Empty<PlacedObject>());
        var preview=new MaterialChunkPreview(catalog.Definitions,new TerrainMaterialPalette(new MaterialColorLookup(catalog.Definitions),CreatureTextures));
        _processingScreen = new ProcessingScreen(work,catalog.Definitions,preview.Root,preview.Show,async worldChanged=>
        {
            if(worldChanged)
            {
                var binding=_saveBinding??throw new InvalidOperationException("World save unavailable.");
                var result=await binding.SaveAsync(_lifetime.Token);
                if(!result.Success)throw new InvalidOperationException(string.Join("; ",result.Errors));
            }
            else await Services.Characters.SaveCurrentCharacterAsync(_lifetime.Token);
        },flow.ReturnToCraftingHub);
        return _processingScreen.Root;
    }

    private Control CreateInventoryScreen()
    {
        var catalog=Services.Catalog;
        var flow=Services.App.Flow;
        var drop=(EntityId id)=>Services.PhysicalFrame is { } frame&&Services.Session.Controller is { } controller
            ?frame.DropInventoryObject(controller,id):(false,"No active physical session.");
        if(catalog is null)return new InventoryScreen(Services.Characters,null,flow.BackFromInventory,drop,SaveInventoryWorldAsync).Root;
        var palette=new TerrainMaterialPalette(new MaterialColorLookup(catalog.Definitions),CreatureTextures);
        var assembly=new AssemblyPreview(palette);
        assembly.Root.CustomMinimumSize=new Vector2(300,200);
        var physical=new MaterialChunkPreview(catalog.Definitions,palette);
        var previews=new VBoxContainer();
        previews.AddChild(assembly.Root);previews.AddChild(physical.Root);
        return new InventoryScreen(Services.Characters,catalog.Definitions,flow.BackFromInventory,drop,SaveInventoryWorldAsync,
            Services.Crafting.Derived,previews,(item,chunk,limb)=>
            {
                assembly.Root.Visible=item is not null;physical.Root.Visible=chunk is not null||limb is not null;
                if(item is not null)
                {
                    if(item.Parts.ContainsKey(item.RootPartId))assembly.Show(item,catalog.Definitions,null,false,null);
                    else assembly.Clear();
                }
                else assembly.Clear();
                if(chunk is not null)physical.ShowPhysical(chunk.MaterialId,chunk.Width,chunk.Height,chunk.Depth);
                else if(limb is not null)physical.ShowPhysical(limb.PrimaryMaterialId,limb.Width,limb.Height,limb.Depth);
                else physical.Show(null,0);
            }).Root;
    }

    private async Task SaveInventoryWorldAsync()
    {
        if(Services.Characters.CurrentCharacter is { } character)
            CharacterCarryState.Refresh(character,Services.Characters.GetItem,Services.Crafting.Derived,Services.Catalog?.Definitions);
        var binding=_saveBinding??throw new InvalidOperationException("Save storage unavailable.");
        var result=await binding.SaveAsync(_lifetime.Token);
        if(!result.Success)throw new InvalidOperationException(string.Join("; ",result.Errors));
    }

    private Control CreateAssemblyScreen(GameFlowState state)
    {
        var flow=Services.App.Flow;
        var catalog=Services.Catalog??throw new InvalidOperationException("Definitions unavailable.");
        var character=Services.Characters.CurrentCharacter??throw new InvalidOperationException("Select a character before crafting.");
        var crafting=Services.Crafting;
        var draft=_pendingAssemblyDraft??CreateAssemblyDraft();
        _pendingAssemblyDraft=null;
        var preview=new AssemblyPreview(new TerrainMaterialPalette(new MaterialColorLookup(catalog.Definitions),CreatureTextures));
        var initial=_assemblyInitialPart;_assemblyInitialPart=null;
        var screen=new AssemblyCanvasScreen(draft,character,catalog.Definitions,catalog.Parts,crafting.Derived,crafting.Analysis,
            preview.Root,(item,selected,anchors,snap)=>preview.Show(item,catalog.Definitions,selected,anchors,snap),
            StoreCraftedItem,PersistCraftedItemAsync,
            flow.BackFromAssembly,initial,Services.Storage is null?null:(name,item)=>TemplateStore().Save(name,item,replace:true));
        preview.PartPicked+=screen.SelectPart;
        _assemblyScreen=screen;
        return screen.Root;
    }

    private PhysicalAssemblyDraft CreateAssemblyDraft()
    {
        var catalog=Services.Catalog??throw new InvalidOperationException("Definitions unavailable.");
        var character=Services.Characters.CurrentCharacter??throw new InvalidOperationException("Select a character before crafting.");
        var crafting=Services.Crafting;
        return new PhysicalAssemblyDraft(character,catalog.Definitions,crafting.Fabrication,
            crafting.Assembly,crafting.Queries,crafting.Validation);
    }

    private AssemblyTemplateStore TemplateStore()
    {
        var storage=Services.Storage??throw new InvalidOperationException("Template storage unavailable.");
        return new AssemblyTemplateStore(Path.Combine(storage.AppDataPath,"assembly-templates.json"));
    }

    private Control CreateTemplateBrowser()
    {
        var catalog=Services.Catalog??throw new InvalidOperationException("Definitions unavailable.");
        var flow=Services.App.Flow;var store=TemplateStore();
        var preview=new AssemblyPreview(new TerrainMaterialPalette(new MaterialColorLookup(catalog.Definitions),CreatureTextures));
        return new TemplateBrowserScreen(
            ()=>store.Read().Select(e=>new TemplateBrowserEntry(e.Name,e.CreatedUtc,e.CreatePreview())).ToArray(),
            store.Delete,entry=>
            {
                var draft=CreateAssemblyDraft();
                draft.LoadTemplate(entry.Design);
                _pendingAssemblyDraft=draft;
                _assemblyInitialPart=null;
                flow.GoToAssemblyCanvas();
            },
            preview.Root,item=>
            {
                if(item is null)preview.Clear();
                else preview.Show(item,catalog.Definitions,null,true,null);
            },flow.ReturnToCraftingHub).Root;
    }

    private async Task PersistCraftedItemAsync()
    {
        await Services.Items.FlushToDiskAsync();
        await Services.Characters.SaveCurrentCharacterAsync(_lifetime.Token);
    }

    private bool StoreCraftedItem(ItemInstance item)
    {
        if(Services.Characters.TryStorePickedUpItem(item))return true;
        // Existing pickup stores an unowned record on failure. The draft
        // retains its item, so remove that provisional record before retry.
        Services.Items.RemoveItem(item.ItemId);
        return false;
    }

    private void EnsureBrowserSession(GameSession session)
    {
        if(ReferenceEquals(_browserSession,session))return;
        _browserSession=session;
        _campaignCamera=null;
        _campaignDiagnosticsVisible=false;
        _trackedEntrance=null;
        _knownCompletedDungeons.Clear();
        foreach(var (bodyId,body) in session.SphereDigStates)
            foreach(var scenario in body.DungeonScenarios.Values.Where(x=>x.IsCompleted))
                _knownCompletedDungeons.Add(new(bodyId,scenario.DungeonIndex));
        _completionSeconds=0;
        _completionMessage=string.Empty;
    }

    private void RefreshDungeonStatus(GameSession session,PhysicalPlayerView player,float seconds)
    {
        EnsureBrowserSession(session);
        var objectives=string.Empty;
        if(player.BodyId is { } bodyId && session.GetDigState(bodyId) is { } body)
        {
            var active=body.DungeonScenarios.Values.Where(s=>s.Objective.State!=
                RandomDungeonFighter.CoreGameEngine.Dungeon.ObjectiveState.NotStarted).OrderBy(s=>s.DungeonIndex);
            objectives=string.Join("\n",active.Select(s=>$"{s.DungeonName}: {s.Objective.DisplayText} ({s.Objective.State})"));
            foreach(var scenario in body.DungeonScenarios.Values)
                if(scenario.IsCompleted&&_knownCompletedDungeons.Add(new(bodyId,scenario.DungeonIndex)))
                {
                    _completionMessage=$"Dungeon completed: {scenario.DungeonName}";
                    _completionSeconds=4;
                }
        }
        var navigation=string.Empty;
        if(_trackedEntrance is { } target)
        {
            var direction=PhysicalDungeonBrowser.GetDirection(session,target,player.Position);
            navigation=direction is { } d
                ?$"Tracked entrance: {d.Distance:F1} tiles\nDelta XYZ: {d.X:F1}, {d.Y:F1}, {d.Z:F1}"
                :"Tracked entrance unavailable";
        }
        _completionSeconds=Math.Max(0,_completionSeconds-seconds);
        _hud?.RefreshDungeons(objectives,navigation);
        _hud?.ShowDungeonCompletion(_completionSeconds>0?_completionMessage:string.Empty);
    }

    private void BeginDeathSave()
    {
        if (_deathSave is not null || _deathSaved) return;
        _gameOverScreen?.SetSaveState("Saving character progress...", busy: true, saved: false);
        _deathSave = _saveBinding is { } binding
            ? binding.PersistDeathAsync(_lifetime.Token)
            : Task.FromException<SaveResult>(new InvalidOperationException("Save storage unavailable."));
    }

    private void PollDeathSave()
    {
        if (_deathSave is not { IsCompleted: true } task) return;
        _deathSave = null;
        _deathSaved = task.IsCompletedSuccessfully && task.Result.Success && task.Result.CharacterSaved;
        var message = _deathSaved ? "Character progress saved." :
            task.IsCompletedSuccessfully ? "Save failed: " + string.Join("; ", task.Result.Errors) :
            task.Exception?.GetBaseException().Message ?? "Save cancelled.";
        _gameOverScreen?.SetSaveState(message, busy: false, saved: _deathSaved);
    }

    private void LeaveGameOver()
    {
        if (!_deathSaved) return;
        Services.Characters.SetCurrentCharacterLocal(null);
        GameSessionStore.Clear();
        _gameOverScreen = null;
        Services.App.Flow.GoToMainMenu();
    }

    private void BeginResume()
    {
        if (_resume is not null || _saveBinding is null) return;
        _resume = _saveBinding.LoadAsync(_lifetime.Token);
        ShowStatus("Loading saved world...");
    }

    private void PollResume()
    {
        if (_resume is not { IsCompleted: true } task) return;
        _resume = null;
        if (task.IsCompletedSuccessfully)
        {
            GameSessionStore.Current = task.Result;
            Services.App.Flow.ResumeDungeon(task.Result.CharacterId);
            return;
        }
        var error = task.Exception?.GetBaseException();
        GD.PushError(error?.ToString() ?? "Resume cancelled.");
        ShowRecoverableStatus(error?.Message ?? "Resume cancelled.");
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        // Flow can change in a GUI callback before the queued scene is mounted.
        // Do not dispatch another action into the outgoing world during that gap.
        if(!_initialized||_mountedScreen!=Services.App.Flow.State.Screen)return;
        if (inputEvent is InputEventKey { Pressed: true } workshopKey &&
            GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit))
        {
            var physical = workshopKey.PhysicalKeycode != Key.None ? workshopKey.PhysicalKeycode : workshopKey.Keycode;
            var handled = _mountedScreen == GameFlowScreen.AssemblyCanvas && _assemblyScreen?.ApplyShortcut(physical, workshopKey.Echo) == true;
            if (_mountedScreen == GameFlowScreen.Processing && !workshopKey.Echo &&
                physical >= Key.F1 && physical <= Key.F9)
                handled = _processingScreen?.ApplyDebugShortcut((int)physical - (int)Key.F1 + 1) == true;
            if (handled) { GetViewport().SetInputAsHandled(); return; }
        }
        if(_mountedScreen==GameFlowScreen.GameOver&&inputEvent is InputEventKey{Pressed:true,Echo:false} key&&
           key.Keycode is Key.Enter or Key.KpEnter or Key.Escape)
        {
            LeaveGameOver();
            GetViewport().SetInputAsHandled();
            return;
        }
        if(_mountedScreen is GameFlowScreen.Dungeon or GameFlowScreen.ArenaFight&&
           inputEvent is InputEventMouseButton{Pressed:true} wheel&&
           wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            if(!WorldInputBlocked)_physicalPresentation?.CameraControls.ZoomStep(wheel.ButtonIndex==MouseButton.WheelUp?1:-1);
            GetViewport().SetInputAsHandled();
            return;
        }
        if(_physicalPresentation?.CameraControls.Cinematic==true&&inputEvent is InputEventMouseButton)return;
        if(_mountedScreen==GameFlowScreen.ArenaFight&&_arena is {Fight.Outcome:null} arena&&
            inputEvent is InputEventMouseButton{Pressed:true} arenaMouse)
        {
            GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
            if(!WorldInputBlocked&&_physicalPresentation is { } arenaPresentation&&arenaMouse.ButtonIndex==MouseButton.Left)
            {
                _attackHeld=true;
                arena.Frame.RequestPlayerAttack(arenaPresentation.AimDirection(arenaMouse.Position));
            }
            return;
        }
        if (_mountedScreen == GameFlowScreen.Dungeon && inputEvent is InputEventMouseButton { Pressed: true } mouse)
        {
            GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
            if(!WorldInputBlocked&&_physicalPresentation is { } presentation)
            {
                var direction=presentation.AimDirection(mouse.Position);
                if(mouse.ButtonIndex==MouseButton.Left){_attackHeld=true;_services?.PhysicalFrame?.RequestPlayerAttack(direction);}
                else if(mouse.ButtonIndex==MouseButton.Right&&_services?.Session.Controller is { } controller)
                    _services.PhysicalFrame?.Interact(controller,direction);
            }
        }
    }

    private Control CreateDungeonGenerationScreen(GameFlowState state)
    {
        var characterId = state.CharacterId ?? throw new InvalidOperationException("No character selected for generation.");
        var generation = new GenerationController();
        return new DungeonGenerationScreen(generation, async (seed, startInDungeon) =>
        {
            if (!await Services.Session.ReloadCharacterAsync(characterId, _lifetime.Token))
                throw new InvalidOperationException("Selected character was not found.");
            if (Services.Characters.CurrentCharacter?.IsDead != false)
                throw new InvalidOperationException("Selected character cannot enter the dungeon.");
            var config = await Task.Run(() => Services.Session.StartCelestialSession(generation, characterId, seed, startInDungeon), _lifetime.Token);
            if (state.ReturnScreen == GameFlowScreen.MultiplayerLobby)
            {
                if (!Services.Multiplayer.IsHosting) throw new InvalidOperationException("Hosting was disconnected.");
                Services.Multiplayer.StartGame(config);
            }
            if (Services.Clock is { } clock) clock.TotalGameSeconds = 0;
        }, Services.App.Flow.GoToDungeon, Services.App.Flow.BackFromDungeonGeneration,
            Services.Storage is { } storage?()=>storage.LoadPresetsAsync(_lifetime.Token):null,
            Services.Storage is { } presetStorage?doc=>presetStorage.SavePresetsAsync(doc,_lifetime.Token):null,
            capture=>
            {
                var preview=new DungeonGenerationPreview();
                return new DungeonPreviewPanel(preview.Root,capture,preview.Show,preview.ShowLayer,preview.Reset);
            }).Root;
    }

    private void QueueNetworkStart(SessionConfig config)
    {
        if (_services?.Multiplayer.IsHosting == false)
            _pendingNetworkStarts.Enqueue(config);
    }

    private void PollNetworkStart()
    {
        while (_pendingNetworkStarts.TryDequeue(out var config))
        {
            if (_mountedScreen != GameFlowScreen.MultiplayerLobby || _networkStart is not null ||
                _networkCharacter is not { } id || !Services.Multiplayer.IsConnected) continue;
            _networkStart = CreateNetworkSessionAsync(id, config);
            _mountedScreen = null;
            ShowStatus("Generating shared world...");
        }
        if (_networkStart is not { IsCompleted: true } task) return;
        _networkStart = null;
        if (task.IsCompletedSuccessfully && Services.Multiplayer.IsConnected)
        {
            GameSessionStore.Current = task.Result;
            if (Services.Clock is { } clock) clock.TotalGameSeconds = 0;
            Services.App.Flow.ResumeDungeon(task.Result.CharacterId, GameFlowScreen.MultiplayerLobby);
            return;
        }
        Services.Multiplayer.LeaveGame();
        ShowRecoverableStatus(task.Exception?.GetBaseException().Message ?? "Shared game was disconnected.",
            Services.App.Flow.GoToMultiplayerLobby);
    }

    private async Task<GameSession> CreateNetworkSessionAsync(EntityId id, SessionConfig config)
    {
        if (!config.UseConnectedPhysicalStairs || !SegmentSize.IsValid(config.SegmentSizeTiles) ||
            config.PhysicalMinPlanetRadius is < 1 or > 10 ||
            config.PhysicalMaxPlanetRadius is < 1 or > 10)
            throw new InvalidOperationException("Host sent an unsupported world configuration.");
        if (!await Services.Session.ReloadCharacterAsync(id, _lifetime.Token) ||
            Services.Characters.CurrentCharacter?.IsDead != false)
            throw new InvalidOperationException("Selected character is unavailable.");
        return await Task.Run(() => GameSession.CreateOnCelestialBody(id, config,
            config.PhysicalMinPlanetRadius, config.PhysicalMaxPlanetRadius), _lifetime.Token);
    }

    private void QueueFlowChange(GameFlowState state) => _pendingFlow.Enqueue(state);

    public void ShowWorld(Node3D? world) => _scenes?.ShowWorld(world);

    private void OnFlowChanged(GameFlowState state)
    {
        _mountedScreen = null;
        _processingScreen = null;
        _assemblyScreen = null;
        try
        {
            if (state.Screen == GameFlowScreen.MainMenu)
                Services.Multiplayer.StopNetworking();
            ResetInput();
            if(state.Screen==GameFlowScreen.ArenaFight)
            {
                if(_arena is null)throw new InvalidOperationException("No prepared arena fight.");
            }
            else if(state.Screen!=GameFlowScreen.Dungeon)
                UnmountPhysicalWorld();
            else if(_physicalPresentation is null)
                MountPhysicalWorld();

            _hud = null;
            if (Routes.TryCreate(state, out var screen))
            {
                _scenes?.ShowScreen(screen);
                _mountedScreen = state.Screen;
            }
            else
                ShowUnavailableScreen(state);
        }
        catch (Exception error)
        {
            UnmountPhysicalWorld();
            GD.PushError(error.ToString());
            ShowRecoverableStatus("Unable to open screen: " + error.Message);
        }
    }

    private void StartArena(ArenaConfig config)
    {
        var catalog=Services.Catalog??throw new InvalidOperationException("Arena definitions unavailable.");
        var prepared=new ArenaRuntime(config,catalog,Services.Crafting,Services.Settings.GetCached(),calibration:Services.AnatomyCalibration);
        try
        {
            UnmountPhysicalWorld();
            _arena=prepared;_arenaConfig=config;
            var colors=new MaterialColorLookup(catalog.Definitions);
            var physical=prepared.World;
            _physicalPresentation=new PhysicalWorldPresentation(prepared.Controller.Session,physical.Stream,
                physical.Origin.Mapper,colors,catalog.SpeciesDefinitions,prepared.Items.GetItem,prepared.Frame.GetPose,WorldTextures,CreatureTextures);
            ShowWorld(_physicalPresentation.Root);
            MountDiagnostics(prepared.Player,prepared.Items.GetItem,colors,prepared.Frame.WalkTuning);
            _physicalPresentation.Refresh(physical.Player,physical.Origin.Mapper,prepared.Player);
            ResetInput();
            Services.App.Flow.GoToArenaFight();
        }
        catch
        {
            prepared.Dispose();
            UnmountPhysicalWorld();
            throw;
        }
    }

    private Control CreateArenaFightScreen()
    {
        var run=_arena??throw new InvalidOperationException("No prepared arena.");
        var flow=Services.App.Flow;
        _arenaScreen=new ArenaFightScreen(Services.Catalog!.Definitions,run.Abandon,
            ()=>StartArena(run.Fight.NextConfig()),flow.GoToArenaSetup,flow.GoToMainMenu);
        return _arenaScreen.Root;
    }

    private void AdvanceArena(double delta)
    {
        var run=_arena??throw new InvalidOperationException("No active arena.");
        var seconds=(float)Math.Clamp(delta,0,.1);
        if(DungeonInput.WasPressed(InputAction.OpenMenu))run.Abandon();
        if(run.Fight.Outcome is null)
        {
            ApplyGameplayShortcuts(run.Controller);
            SubmitPhysicalActions(run.Frame,run.Controller);
        }
        run.Advance(DungeonMouseLook.Movement(DungeonInput.ReadMovement(),run.Controller.GetPhysicalPlayerView().Context),seconds);
        UpdateCameraControls(seconds);
        var physical=run.World;physical.Refresh();
        var controller=run.Controller;
        var animation=new CreatureMotionFrame(seconds,controller.EffectiveSpeedTilesPerSecond,
            controller.IsPhysicalGrounded,controller.IsJumping?controller.JumpProgress:null);
        _physicalPresentation?.Refresh(physical.Player,physical.Origin.Mapper,run.Player,animation);
        _physicalPresentation?.UpdateDiagnostics(controller,physical.Origin.Mapper,delta);
        if(_sound is { } sound&&_physicalPresentation is { } presentation)
        {
            sound.Advance(delta,physical.Origin.Mapper);
            foreach(var cue in run.Frame.DrainSoundCues())
                sound.Play(cue,presentation.Root,physical.Origin.Mapper,physical.Player.Position);
        }
        RefreshFeedback(run.Frame,physical,seconds);
        if(_worldDiagnostics?.LimbPreviewActive==true)_limbPreview?.Refresh(seconds);
        _worldDiagnostics?.Update(physical.Player,physical.Stream,_physicalPresentation!.CameraControls.FieldOfView,
            run.Frame.GetPose(run.Player.Id),controller.IsPhysicalGrounded,controller.EffectiveSpeedTilesPerSecond,delta,controller.CurrentDigState);
        var weapon=run.Player.MainHandItemId is { } id?run.Items.GetItem(id):null;
        _arenaScreen?.Hud.Refresh(run.Player,physical.Player,weapon,controller.SpeedTilesPerSecond,run.Frame.LastAction);
        _arenaScreen?.Refresh(run.Fight.Outcome,controller.CurrentDigState?.Monsters.Count(m=>!m.IsDead)??0,
            run.HitCount,run.LogPath,run.LogError);
    }

    private void ApplyGameplayShortcuts(GameSessionController controller)
    {
        if(!controller.IsPlaying)return;
        if(DungeonInput.WasPressed(InputAction.SpeedUp))controller.AdjustWalkSpeed(1);
        if(DungeonInput.WasPressed(InputAction.SpeedDown))controller.AdjustWalkSpeed(-1);
        // R/G are camera inspection actions while diagnostics are open.
        if(controller.IsSurfaceMode&&_worldDiagnostics?.Root.Visible!=true)
        {
            if(DungeonInput.WasPressed(InputAction.CycleEntryNext))controller.CycleSurfaceEntry(1);
            else if(DungeonInput.WasPressed(InputAction.CycleEntryPrev))controller.CycleSurfaceEntry(-1);
        }
    }

    private void SubmitPhysicalActions(PhysicalSessionFrame frame,GameSessionController controller)
    {
        if(WorldInputBlocked||_physicalPresentation is null||!controller.IsPlaying)return;
        var view=controller.GetPhysicalPlayerView();
        if(!_physicalPresentation.CameraControls.Cinematic&&_attackHeld&&view.Context is (PhysicalMovementContext.Underground or PhysicalMovementContext.Surface))
            frame.RequestPlayerAttack(_physicalPresentation.AimDirection(GetViewport().GetMousePosition(),MouseCaptured?controller.FacingAngle:null));
        if(DungeonInput.WasPressed(InputAction.DungeonHeadNod))frame.RequestPlayerNod();
        if(DungeonInput.WasPressed(InputAction.LegKickLeft))frame.RequestPlayerKick(0);
        else if(DungeonInput.WasPressed(InputAction.LegKickRight))frame.RequestPlayerKick(1);
    }

    private void UpdateCameraControls(float seconds)
    {
        if (_physicalPresentation is null || _worldDiagnostics is null) return;
        if (DungeonInput.WasPressed(InputAction.ToggleDebugPanel))
        {
            _worldDiagnostics.Root.Visible = !_worldDiagnostics.Root.Visible;
            if (!_worldDiagnostics.Root.Visible) _physicalPresentation.CameraControls.Reset();
        }
        foreach(var action in new[]{InputAction.MasterDebugToggle,InputAction.CycleEnvironment,
            InputAction.CycleCreatures,InputAction.CycleBlood,InputAction.CycleCorpses,InputAction.CycleCollision,
            InputAction.CycleLos,InputAction.CycleCombatDebug,InputAction.ToggleTileCoords,
            InputAction.ToggleContours,InputAction.ToggleContourMask,InputAction.ToggleDistanceField,
            InputAction.ToggleFloor,InputAction.ToggleInteriorWalls,InputAction.ToggleExteriorWalls})
            if(DungeonInput.WasPressed(action)&&_physicalPresentation.RenderState.Apply(action))
            {
                var state=_physicalPresentation.RenderState;
                if(action is InputAction.ToggleTileCoords or InputAction.ToggleContourMask)
                    _worldDiagnostics.SetCoordinateInspection(state.ShowTileCoordinates||state.ShowContourMask);
                if(action==InputAction.ToggleDistanceField)
                    _worldDiagnostics.SetClearanceInspection(state.ShowDistanceField);
            }
        if (!_worldDiagnostics.Root.Visible) return;
        if(_worldDiagnostics.LimbPreviewActive)
        {
            ProcessLimbInspectionKeys();
            return;
        }
        int Axis(InputAction positive,InputAction negative) => (DungeonInput.IsPressed(positive)?1:0)-(DungeonInput.IsPressed(negative)?1:0);
        var controls=_physicalPresentation.CameraControls;
        if (DungeonInput.WasPressed(InputAction.DebugCamReset)) controls.Reset();
        else controls.Adjust(Axis(InputAction.DebugCamRight,InputAction.DebugCamLeft),
            Axis(InputAction.DebugCamUp,InputAction.DebugCamDown),Axis(InputAction.DebugZUp,InputAction.DebugZDown),seconds);
    }

    private void ProcessLimbInspectionKeys()
    {
        foreach(var (action,command) in new[]
        {
            (InputAction.LimbInspectorRotateLeft,LimbInspectionCommand.RotateLeft),
            (InputAction.LimbInspectorRotateRight,LimbInspectionCommand.RotateRight),
            (InputAction.LimbInspectorPitchUp,LimbInspectionCommand.PitchUp),
            (InputAction.LimbInspectorPitchDown,LimbInspectionCommand.PitchDown),
            (InputAction.LimbInspectorRollLeft,LimbInspectionCommand.RollLeft),
            (InputAction.LimbInspectorRollRight,LimbInspectionCommand.RollRight),
            (InputAction.LimbInspectorResetSelected,LimbInspectionCommand.ResetSelected),
            (InputAction.LimbInspectorResetAll,LimbInspectionCommand.ResetAll),
            (InputAction.LimbInspectorToggleSelectedVisibility,LimbInspectionCommand.ToggleSelected),
            (InputAction.ToggleHeadTorsoVisibility,LimbInspectionCommand.ToggleHeadTorso)
        })
            if(DungeonInput.WasPressed(action))ExecuteLimbInspection(command);
    }

    private void ExecuteLimbInspection(LimbInspectionCommand command)
    {
        if(_limbPreview is not { } preview)return;
        switch(command)
        {
            case LimbInspectionCommand.RotateLeft:preview.Step(0,-1);break;
            case LimbInspectionCommand.RotateRight:preview.Step(0,1);break;
            case LimbInspectionCommand.PitchUp:preview.Step(1,1);break;
            case LimbInspectionCommand.PitchDown:preview.Step(1,-1);break;
            case LimbInspectionCommand.RollLeft:preview.Step(2,-1);break;
            case LimbInspectionCommand.RollRight:preview.Step(2,1);break;
            case LimbInspectionCommand.ResetSelected:preview.ResetSelected();break;
            case LimbInspectionCommand.ResetAll:preview.ResetAll();break;
            case LimbInspectionCommand.ToggleSelected:preview.ToggleSelected();break;
            case LimbInspectionCommand.ToggleHeadTorso:preview.ToggleHeadTorso();break;
        }
    }

    private void MountPhysicalWorld()
    {
        var controller = Services.Session.AttachCurrent();
        EnsureBrowserSession(controller.Session);
        Services.PhysicalFrame?.AttachSession(controller.Session);
        var physical = Services.Session.PhysicalWorld
            ?? throw new InvalidOperationException("Session has no physical world.");
        var colors = Services.Catalog is { } catalog ? new MaterialColorLookup(catalog.Definitions) : null;
        _physicalPresentation = new PhysicalWorldPresentation(controller.Session, physical.Stream, physical.Origin.Mapper, colors, Services.Catalog?.SpeciesDefinitions, Services.Items.GetItem,id=>Services.PhysicalFrame?.GetPose(id),WorldTextures,CreatureTextures);
        ShowWorld(_physicalPresentation.Root);
        MountDiagnostics(Services.Characters.CurrentCharacter,Services.Items.GetItem,colors,Services.PhysicalFrame?.WalkTuning);
        if(_campaignCamera is { } camera)_physicalPresentation.CameraControls.Restore(camera);
        if(_worldDiagnostics is { } debug)debug.Root.Visible=_campaignDiagnosticsVisible;
        _physicalPresentation.Refresh(physical.Player, physical.Origin.Mapper, Services.Characters.CurrentCharacter);
    }

    private void RefreshFeedback(PhysicalSessionFrame frame,PhysicalWorldBinding world,float seconds)
    {
        if(_feedback is not { } feedback||_physicalPresentation is not { } presentation)return;
        feedback.Show(frame.DrainFeedback());
        feedback.Advance(seconds,p=>presentation.ProjectFeedback(p,world.Origin.Mapper));
    }

    private void MountDiagnostics(RandomDungeonFighter.CoreGameEngine.Models.Character? current,
        Func<EntityId,ItemInstance?> items,MaterialColorLookup? colors,WalkTuning? tuning)
    {
        _feedback=new FloatingCombatFeedback();
        GetNode<CanvasLayer>("Interface").AddChild(_feedback.Root);
        Control? inspector=null;
        if(current is not null&&Services.Catalog is { } inspectorCatalog)
        {
            var preview=new LimbInspectionPreview(current,inspectorCatalog.SpeciesDefinitions.GetDefinition(current.SpeciesId),
                new TerrainMaterialPalette(colors,CreatureTextures),items);
            _limbPreview=preview;
            inspector=LimbInspectorPanel.Create(preview.Root,preview.Parts,id=>preview.Selection=id,
                ExecuteLimbInspection,mode=>preview.Playback=mode,speed=>preview.Speed=speed);
        }
        _worldDiagnostics = new WorldDebugOverlay(()=>
        {
            if(_worldDiagnostics is { } debug)debug.Root.Visible=false;
            _physicalPresentation?.CameraControls.Reset();
            GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
            ResetInput();
        },inspector,tuning);
        GetNode<CanvasLayer>("Interface").AddChild(_worldDiagnostics.Root);
    }

    private void UnmountPhysicalWorld()
    {
        if(_arena is null&&_physicalPresentation is { } presentation&&
            _services?.Session.Controller is { } controller&&ReferenceEquals(controller.Session,_browserSession))
        {
            _campaignCamera=presentation.CameraControls.Capture();
            _campaignDiagnosticsVisible=_worldDiagnostics?.Root.Visible==true;
        }
        ResetInput();
        ReleaseMouseCapture();
        _mouseLookRequested=true;
        _sound?.StopAll();
        if(_feedback is { } feedback){feedback.Root.GetParent()?.RemoveChild(feedback.Root);feedback.Root.QueueFree();_feedback=null;}
        _services?.PhysicalFrame?.DrainFeedback();
        _arena?.Dispose();_arena=null;_arenaScreen=null;
        _limbPreview=null;
        _services?.PhysicalFrame?.DrainSoundCues();
        if (_worldDiagnostics is { } diagnostics)
        {
            diagnostics.Root.GetParent()?.RemoveChild(diagnostics.Root);
            diagnostics.Root.QueueFree();
            _worldDiagnostics=null;
        }
        if (_physicalPresentation is null)
        {
            _services?.Session.Suspend();
            return;
        }
        _physicalPresentation.Dispose();
        _physicalPresentation = null;
        _scenes?.ShowWorld(null);
        _services?.Session.Suspend();
    }

    private void ShowUnavailableScreen(GameFlowState state)
    {
        ShowRecoverableStatus($"Screen {state.Screen} is not migrated yet.",
            state.Screen switch
            {
                GameFlowScreen.CraftingHub => Services.App.Flow.BackFromCrafting,
                GameFlowScreen.PartLibrary or GameFlowScreen.PartAuthoring or
                GameFlowScreen.AssemblyCanvas or GameFlowScreen.TemplateBrowser or GameFlowScreen.Processing
                    => Services.App.Flow.ReturnToCraftingHub,
                _ => null
            });
    }

    private void ShowRecoverableStatus(string message, Action? back = null)
    {
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = GameControls.Card(center);
        card.AddChild(GameControls.Text(message));
        card.AddChild(GameControls.ActionButton("Back", back ?? Services.App.Flow.GoToMainMenu));
        _scenes?.ShowScreen(center);
    }

    private void ShowStatus(string message)
    {
        var panel = new CenterContainer();
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        panel.AddChild(new Label { Text = message });
        _scenes?.ShowScreen(panel);
    }

    private void ReportFailure(string message, Exception error)
    {
        GD.PushError($"{message}: {error}");
        if(_startupValidation){GetTree().Quit(1);return;}
        ShowStatus(message);
    }

    public override void _ExitTree()
    {
        GetWindow().FocusExited -= OnWorldFocusExited;
        ResetInput();
        UnmountPhysicalWorld();
        _lifetime.Cancel();
        if (_services is not null)
        {
            _services.App.Flow.StateChanged -= QueueFlowChange;
            _services.Multiplayer.GameStarted -= QueueNetworkStart;
            _services.Dispose();
        }
        _lifetime.Dispose();
    }
}
