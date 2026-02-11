using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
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
        private readonly ScreenManager _screens = new();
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

            GoToLobby();
        }

        private void GoToLobby()
            => _screens.Set(new LobbyScreen(_api, _defaultFont, () => GoToDungeon()));

        private void GoToDungeon()
            => _screens.Set(new DungeonPlaceholderScreen(_defaultFont, () => GoToLobby()));

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            _screens.Current?.Update(gameTime);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);

            _screens.Current?.Draw(gameTime, _spriteBatch);

            base.Draw(gameTime);
        }
    }
}
