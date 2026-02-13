using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop.Api;
using RandomDungeonFighter.Desktop.Screens;
using System;
using System.Net.Http;

namespace RandomDungeonFighter.Desktop
{
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        private readonly DesktopApiClient _api;
        private readonly CharacterService _characterService;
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

            var baseUrl = Environment.GetEnvironmentVariable("RDF_API_BASEURL") ?? "https://localhost:7159/";

#if DEBUG
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            var http = new HttpClient(handler) { BaseAddress = new Uri(baseUrl, UriKind.Absolute) };
#else
            var http = new HttpClient { BaseAddress = new Uri(baseUrl, UriKind.Absolute) };
#endif
            _api = new DesktopApiClient(http);
            _characterService = new CharacterService(_api.CharacterStore);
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

            GoToStart();
        }

        private void GoToStart()
            => _screens.Set(new MainMenu(_defaultFont, StartSinglePlayer, () => GoToMultiplayer(), () => GoToCharacterCreationAndSelection()));

        private void GoToCharacterCreationAndSelection()
            => _screens.Set(new CharacterCreationAndSelection(_defaultFont, _api, _characterService, GraphicsDevice, GoToStart));

        private void GoToMultiplayer()
            => _screens.Set(new MultiplayerLobby(_api, _defaultFont, _multiplayer, GoToDungeonGeneration));

        private void GoToDungeonGeneration(Guid characterId)
            => _screens.Set(new DungeonGeneration(_defaultFont, _characterService, characterId, config => GoToDungeon(config), () => GoToMultiplayer()));

        private void GoToDungeon(DungeonSessionConfig? config = null)
        {
            if (config != null)
            {
                DungeonSessionStore.StartNew(Guid.NewGuid(), config);
            }
            _screens.Set(new GameScreen(_defaultFont, _multiplayer, () => GoToStart()));
        }

        private void StartSinglePlayer()
        {
            var currentCharacter = _characterService.GetCurrentCharacter();
            if (currentCharacter != null)
            {
                GoToDungeonGeneration(currentCharacter.Id);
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
    }
}