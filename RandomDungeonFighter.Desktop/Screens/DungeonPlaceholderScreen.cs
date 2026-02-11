using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class DungeonPlaceholderScreen : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action _backToLobby;

    private readonly DungeonWorld _world;
    private readonly DungeonSession _session;

    private Texture2D? _px;
    private Texture2D? _floorTex;
    private Texture2D? _wallTex;
    private Texture2D? _playerTex;
    private float _tileSize = 144f;
    private float _speedTilesPerSecond = 6f;

    private Vector2 _cameraPx;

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
        EnsureLoadedContent(spriteBatch);

        spriteBatch.Begin();

        var map = _world.Map;
        var vp = spriteBatch.GraphicsDevice.Viewport;

        var viewW = vp.Width;
        var viewH = vp.Height;
        var mapWpx = map.Width * _tileSize;
        var mapHpx = map.Height * _tileSize;

        // Camera tries to center the player, but clamps to the map bounds.
        var playerCenterPx = new Vector2(
            (_world.PlayerX + 0.5f) * _tileSize,
            (_world.PlayerY + 0.5f) * _tileSize);

        var desiredCam = playerCenterPx - new Vector2(viewW * 0.5f, viewH * 0.5f);
        var maxCam = new Vector2(
            MathF.Max(0, mapWpx - viewW),
            MathF.Max(0, mapHpx - viewH));

        desiredCam.X = Math.Clamp(desiredCam.X, 0f, maxCam.X);
        desiredCam.Y = Math.Clamp(desiredCam.Y, 0f, maxCam.Y);

        // Small smoothing so it doesn't feel jittery.
        _cameraPx = Vector2.Lerp(_cameraPx, desiredCam, 0.20f);

        var origin = -_cameraPx;

        // Draw map.
        if (_px is not null)
        {
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var solid = map.Sample(x, y) > 0;
                var r = new Rectangle(
                    (int)(origin.X + (x * _tileSize)),
                    (int)(origin.Y + (y * _tileSize)),
                    (int)_tileSize,
                    (int)_tileSize);

                var tex = solid ? _wallTex : _floorTex;
                if (tex is not null)
                    spriteBatch.Draw(tex, r, Color.White);
                else
                    spriteBatch.Draw(_px, r, solid ? new Color(35, 35, 45) : new Color(15, 15, 20));
            }

            // Player.
            var pr = new Rectangle(
                (int)(origin.X + (_world.PlayerX * _tileSize) - (_tileSize * 0.25f)),
                (int)(origin.Y + (_world.PlayerY * _tileSize) - (_tileSize * 0.25f)),
                (int)(_tileSize * 0.5f),
                (int)(_tileSize * 0.5f));

            if (_playerTex is not null)
                spriteBatch.Draw(_playerTex, pr, Color.White);
            else
                spriteBatch.Draw(_px, pr, Color.Orange);
        }

        spriteBatch.End();

        // UI overlay (not affected by camera).
        if (_font is not null)
        {
            spriteBatch.Begin();
            spriteBatch.DrawString(_font, "Dungeon", new Vector2(20, 20), Color.White);
            spriteBatch.DrawString(_font, "WASD/Arrows to move. Esc/Backspace to return", new Vector2(20, 50), Color.LightGray);
            spriteBatch.End();
        }
    }

    private void EnsureLoadedContent(SpriteBatch spriteBatch)
    {
        if (_floorTex is not null && _wallTex is not null && _playerTex is not null)
            return;

        if (spriteBatch.GraphicsDevice is null)
            return;

        // We don't have direct access to Game.Content here, so use a simple global cache via tags.
        // Textures are loaded through the ContentManager in Game1 and injected via static cache.
        _floorTex ??= ContentCache.TryGet<Texture2D>("images/Tiles")
                     ?? ContentCache.TryGet<Texture2D>("Tiles")
                     ?? ContentCache.TryGet<Texture2D>("images/Rock")
                     ?? ContentCache.TryGet<Texture2D>("Rock");
        _wallTex ??= ContentCache.TryGet<Texture2D>("images/Rock")
                    ?? ContentCache.TryGet<Texture2D>("Rock");
        _playerTex ??= ContentCache.TryGet<Texture2D>("images/Dwarf_transparent")
                      ?? ContentCache.TryGet<Texture2D>("Dwarf_transparent");
    }
}
