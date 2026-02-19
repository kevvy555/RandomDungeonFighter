using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Textures;
using System;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Custom renderer that delegates rendering to an IScreen implementation.
    /// This allows IScreen to work within Nez's rendering pipeline.
    /// </summary>
    public sealed class ScreenRenderer : Renderer
    {
        private readonly IScreen _screen;
        private SpriteBatch _spriteBatch;
        private GameTime _gameTime;

        public ScreenRenderer(IScreen screen) : base(0)
        {
            _screen = screen;
            _spriteBatch = null;
        }

        public override void OnAddedToScene(Scene scene)
        {
            base.OnAddedToScene(scene);
            if (_spriteBatch == null)
                _spriteBatch = new SpriteBatch(Nez.Core.GraphicsDevice);
        }

        public override void Render(Scene scene)
        {
            // Create GameTime from Nez's Time system
            _gameTime = new GameTime(
                TimeSpan.FromSeconds(Nez.Time.TotalTime),
                TimeSpan.FromSeconds(Nez.Time.DeltaTime)
            );

            // Clear the render target
            Nez.Core.GraphicsDevice.Clear(scene.ClearColor);

            // Render the screen
            _screen.Draw(_gameTime, _spriteBatch);
        }

        public override void Unload()
        {
            _spriteBatch?.Dispose();
            base.Unload();
        }
    }

    /// <summary>
    /// Wraps an IScreen to work with Nez's Scene system.
    /// </summary>
    public sealed class ScreenWrapperScene : Scene
    {
        private readonly IScreen _screen;
        private GameTime _gameTime;

        public ScreenWrapperScene(IScreen screen)
        {
            _screen = screen;
            ClearColor = Color.Black;
        }

        public override void Initialize()
        {
            base.Initialize();
            // Add the custom renderer that will render our screen
            AddRenderer(new ScreenRenderer(_screen));
        }

        public override void Update()
        {
            // Update game time from Nez's Time system
            _gameTime = new GameTime(
                TimeSpan.FromSeconds(Nez.Time.TotalTime),
                TimeSpan.FromSeconds(Nez.Time.DeltaTime)
            );
            
            _screen.Update(_gameTime);
        }

        public override void Unload()
        {
            base.Unload();
        }
    }
}
