using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Models;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop.Storage;
using RandomDungeonFighter.Desktop.Screens;
using System;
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
        private readonly LocalGameSettingsStore _gameSettingsStore;
        private readonly ScreenManager _screens = new();
        private readonly RandomDungeonFighter.Desktop.Networking.MultiplayerManager _multiplayer = new();
        private SpriteFont? _defaultFont;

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
        }

        protected override void Initialize()
        {
            // TODO: Add your initialization logic here

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            try
            {
                _defaultFont = Content.Load<SpriteFont>("DefaultFont");
            }
            catch
            {
                _defaultFont = null;
            }

            // Load game settings asynchronously
            _ = LoadGameSettingsAsync();

            GoToStart();
        }

        private async Task LoadGameSettingsAsync()
        {
            try
            {
                await _gameSettingsStore.LoadAsync();
                System.Diagnostics.Debug.WriteLine("Game settings loaded");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading game settings: {ex.Message}");
            }
        }

        private void GoToStart()
            => _screens.Set(new MainMenu(_defaultFont, StartSinglePlayer, () => GoToMultiplayer(), () => GoToCharacterCreationAndSelection(), () => Exit()));

        private void GoToCharacterCreationAndSelection()
            => _screens.Set(new CharacterCreationAndSelection(_defaultFont, _characterStore, _characterService, GraphicsDevice, GoToStart));

        private void GoToMultiplayer()
            => _screens.Set(new MultiplayerLobby(_characterStore, _defaultFont, _multiplayer, GoToDungeonGeneration));

        private void GoToDungeonGeneration(Guid characterId)
            => _screens.Set(new DungeonGeneration(_defaultFont, _characterService, characterId, config => GoToDungeon(config), () => GoToMultiplayer()));

        private void GoToDungeonGenerationSinglePlayer(Guid characterId)
            => _screens.Set(new DungeonGeneration(_defaultFont, _characterService, characterId, config => GoToDungeon(config), () => GoToStart()));

        private void GoToDungeon(DungeonSessionConfig? config = null)
        {
            if (config != null)
            {
                DungeonSessionStore.StartNew(Guid.NewGuid(), config);
            }
            _screens.Set(new GameScreen(_defaultFont, _characterService, _multiplayer, () => GoToDungeonGeneration(Guid.Empty)));
        }

        private void StartSinglePlayer()
        {
            var currentCharacter = _characterService.GetCurrentCharacter();
            if (currentCharacter != null)
            {
                GoToDungeonGenerationSinglePlayer(currentCharacter.Id);
            }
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
            // Persist game settings on exit
            _ = PersistGameSettingsOnExitAsync();
            base.OnExiting(sender, args);
        }

        private async Task PersistGameSettingsOnExitAsync()
        {
            try
            {
                var settings = _gameSettingsStore.GetCached();
                await _gameSettingsStore.SaveAsync(settings);
                System.Diagnostics.Debug.WriteLine("Game settings persisted on exit");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error persisting game settings on exit: {ex.Message}");
            }
        }
    }
}