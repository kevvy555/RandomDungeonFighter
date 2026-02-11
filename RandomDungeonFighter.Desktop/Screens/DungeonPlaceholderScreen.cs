using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.Core.Dungeon;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class DungeonPlaceholderScreen : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action _backToLobby;

    private readonly DungeonWorld _world;
    private readonly DungeonSession _session;

    private Texture2D? _px;
    private float _tileSize = 12f;
    private float _speedTilesPerSecond = 6f;

    private KeyboardState _prevKeyboard;

    public DungeonPlaceholderScreen(SpriteFont? font, Action backToLobby)
    {
        _font = font;
        _backToLobby = backToLobby;

        _session = DungeonSessionStore.Current
                   ?? DungeonSessionStore.StartNew(Guid.Empty, new DungeonSessionConfig(
                       Width: 64,
                       Height: 40,
                       Seed: Environment.TickCount,
                       PlayerSpeedTilesPerSecond: _speedTilesPerSecond));

        _world = _session.World;
    }

    private void EnsurePixel(GraphicsDevice device)
    {
        if (_px is not null)
            return;

        _px = new Texture2D(device, 1, 1);
        _px.SetData([Color.White]);
    }

    public void Update(GameTime gameTime)
    {
        var k = Keyboard.GetState();
        if (k.IsKeyDown(Keys.Back) && !_prevKeyboard.IsKeyDown(Keys.Back))
            _backToLobby.Invoke();

        if (k.IsKeyDown(Keys.Escape) && !_prevKeyboard.IsKeyDown(Keys.Escape))
            _backToLobby.Invoke();

        var input = new DungeonInputState(
            Up: k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up),
            Down: k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down),
            Left: k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left),
            Right: k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right));

        DungeonMovement.Step(_world, input, _speedTilesPerSecond, (float)gameTime.ElapsedGameTime.TotalSeconds);

        _prevKeyboard = k;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        EnsurePixel(spriteBatch.GraphicsDevice);

        spriteBatch.Begin();

        var origin = new Vector2(20, 90);
        var map = _world.Map;

        // Draw map.
        if (_px is not null)
        {
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var solid = map.Sample(x, y) > 0;
                var col = solid ? new Color(35, 35, 45) : new Color(15, 15, 20);
                var r = new Rectangle(
                    (int)(origin.X + (x * _tileSize)),
                    (int)(origin.Y + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);
                spriteBatch.Draw(_px, r, col);
            }

            // Player.
            var pr = new Rectangle(
                (int)(origin.X + (_world.PlayerX * _tileSize) - (_tileSize * 0.25f)),
                (int)(origin.Y + (_world.PlayerY * _tileSize) - (_tileSize * 0.25f)),
                (int)(_tileSize * 0.5f),
                (int)(_tileSize * 0.5f));
            spriteBatch.Draw(_px, pr, Color.Orange);
        }

        if (_font is not null)
        {
            spriteBatch.DrawString(_font, "Dungeon", new Vector2(20, 20), Color.White);
            spriteBatch.DrawString(_font, "WASD/Arrows to move. Esc/Backspace to return", new Vector2(20, 50), Color.LightGray);
        }

        spriteBatch.End();
    }
}
