using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop;
using RandomDungeonFighter.Desktop.Rendering.Sdf;
using RandomDungeonFighter.Desktop.Rendering.Contour;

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
    private Effect? _jfaStepFx;
    private Effect? _shadeFx;
    private Effect? _solidFx;
    private SdfRenderer? _sdf;
    private ContourRenderer? _contour;

    private bool _useSdf = false;  // SDF disabled until shader pipeline is fixed
    private bool _useContours = true; // Smooth contours enabled by default
    private bool _useContourMask = true; // Use contour mask to draw floor/walls
    private bool _showDistanceField = false;
    private int _pendingShadeDebugMode;
    private float _tileSize = 72f;
    private const float MinTileSize = 12f;
    private const float MaxTileSize = 200f;
    private const float ZoomStep = 4f;
    private float _playerSizeMultiplier = 2; // Character size as fraction of tile (0.5 = half tile)
    private float _speedTilesPerSecond = 6f;

    private Vector2 _cameraPx;

    private KeyboardState _prevKeyboard;
    private int _prevScrollValue;
    private MouseState _prevMouse;

    // UI button area
    private Rectangle _backButtonRect;

    public DungeonPlaceholderScreen(SpriteFont? font, Action backToLobby)
    {
        _font = font;
        _backToLobby = backToLobby;

        // Use the session created in LobbyScreen (don't clear it!)
        _session = DungeonSessionStore.Current
                   ?? throw new InvalidOperationException("No active dungeon session. Please start from the lobby.");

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
        var mouse = Mouse.GetState();
        
        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        if (scrollDelta != 0)
        {
            _tileSize = Math.Clamp(_tileSize + (MathF.Sign(scrollDelta) * ZoomStep), MinTileSize, MaxTileSize);
        }

        // Check for button click
        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_backButtonRect.Contains(mouse.Position))
            {
                _backToLobby.Invoke();
                return;
            }
        }

        if (k.IsKeyDown(Keys.Back) && !_prevKeyboard.IsKeyDown(Keys.Back))
            _backToLobby.Invoke();

        if (k.IsKeyDown(Keys.Escape) && !_prevKeyboard.IsKeyDown(Keys.Escape))
            _backToLobby.Invoke();

        if (k.IsKeyDown(Keys.F1) && !_prevKeyboard.IsKeyDown(Keys.F1))
            _useSdf = !_useSdf;

        if (k.IsKeyDown(Keys.F2) && !_prevKeyboard.IsKeyDown(Keys.F2))
            _useContours = !_useContours;

        if (k.IsKeyDown(Keys.F3) && !_prevKeyboard.IsKeyDown(Keys.F3))
            _useContourMask = !_useContourMask;

        if (k.IsKeyDown(Keys.F4) && !_prevKeyboard.IsKeyDown(Keys.F4))
            _showDistanceField = !_showDistanceField;

        var input = new DungeonInputState(
            Up: k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up),
            Down: k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down),
            Left: k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left),
            Right: k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right));

        DungeonMovement.Step(_world, input, _speedTilesPerSecond, (float)gameTime.ElapsedGameTime.TotalSeconds);

        _prevKeyboard = k;
        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        EnsurePixel(spriteBatch.GraphicsDevice);
        EnsureLoadedContent(spriteBatch);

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

        if (_useSdf && _sdf is not null)
        {
            _sdf.SetCamera(_cameraPx, vp, _world, _tileSize);
            _sdf.Draw(_world, vp, _cameraPx, _tileSize);

            // Player still drawn as sprite in world-space.
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            var pr = new Rectangle(
                (int)(origin.X + (_world.PlayerX * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(origin.Y + (_world.PlayerY * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(_tileSize * _playerSizeMultiplier),
                (int)(_tileSize * _playerSizeMultiplier));

            if (_playerTex is not null)
                spriteBatch.Draw(_playerTex, pr, Color.White);
            else if (_px is not null)
                spriteBatch.Draw(_px, pr, Color.Orange);
            spriteBatch.End();

            DrawUi(spriteBatch);
            return;
        }

        if (_useContourMask && _contour is not null)
        {
            var device = spriteBatch.GraphicsDevice;
            device.Clear(ClearOptions.Target | ClearOptions.Stencil, Color.Black, 0f, 0);

            var stencilWrite = new DepthStencilState
            {
                StencilEnable = true,
                StencilFunction = CompareFunction.Always,
                StencilPass = StencilOperation.Replace,
                ReferenceStencil = 1,
                StencilMask = 0xFF,
                StencilWriteMask = 0xFF,
                DepthBufferEnable = false
            };

            var stencilClear = new DepthStencilState
            {
                StencilEnable = true,
                StencilFunction = CompareFunction.Always,
                StencilPass = StencilOperation.Replace,
                ReferenceStencil = 0,  // Clear back to 0
                StencilMask = 0xFF,
                StencilWriteMask = 0xFF,
                DepthBufferEnable = false
            };

            device.BlendState = BlendState.Opaque;
            device.RasterizerState = RasterizerState.CullNone;

            // First pass: fill exterior contours with stencil value 1
            device.DepthStencilState = stencilWrite;
            _contour.DrawStencilMask(_world, origin, _tileSize, isExterior: true);

            // Second pass: clear interior island contours back to stencil value 0 (creating holes)
            device.DepthStencilState = stencilClear;
            _contour.DrawStencilMask(_world, origin, _tileSize, isExterior: false);

            var stencilInside = new DepthStencilState
            {
                StencilEnable = true,
                StencilFunction = CompareFunction.Equal,
                StencilPass = StencilOperation.Keep,
                ReferenceStencil = 1,
                DepthBufferEnable = false
            };

            var stencilOutside = new DepthStencilState
            {
                StencilEnable = true,
                StencilFunction = CompareFunction.NotEqual,
                StencilPass = StencilOperation.Keep,
                ReferenceStencil = 1,
                DepthBufferEnable = false
            };

            // Draw floor only inside contour where tiles are walkable
            spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var isSolid = map.Sample(x, y) > 0;
                    if (isSolid)
                        continue; // Skip walls, only draw floor

                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _floorTex;
                    if (tex is not null)
                        spriteBatch.Draw(tex, r, Color.White);
                    else
                        spriteBatch.Draw(_px, r, new Color(15, 15, 20));
                }
            }
            spriteBatch.End();

            // Draw interior walls (solid tiles inside the walkable contour)
            spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var isSolid = map.Sample(x, y) > 0;
                    if (!isSolid)
                        continue; // Skip floor, only draw walls

                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _wallTex;
                    if (tex is not null)
                        spriteBatch.Draw(tex, r, Color.White);
                    else
                        spriteBatch.Draw(_px, r, new Color(35, 35, 45));
                }
            }
            spriteBatch.End();

            // Draw exterior walls (outside contour)
            spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilOutside);
            if (_px is not null)
            {
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    var tex = _wallTex;
                    if (tex is not null)
                        spriteBatch.Draw(tex, r, Color.White);
                    else
                        spriteBatch.Draw(_px, r, new Color(35, 35, 45));
                }
            }
            spriteBatch.End();

            if (_showDistanceField && _px is not null)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                const float maxDist = 3f;
                for (var y = 0; y < map.Height; y++)
                for (var x = 0; x < map.Width; x++)
                {
                    var cx = x + 0.5f;
                    var cy = y + 0.5f;
                    var dist = _world.GetDistanceToWall(cx, cy);
                    var t = Math.Clamp(1f - (dist / maxDist), 0f, 1f);
                    if (t <= 0f)
                        continue;

                    var r = new Rectangle(
                        (int)(origin.X + (x * _tileSize)),
                        (int)(origin.Y + (y * _tileSize)),
                        (int)_tileSize,
                        (int)_tileSize);

                    spriteBatch.Draw(_px, r, new Color(1f, 0f, 0f, t * 0.6f));
                }
                spriteBatch.End();
            }

            // Player on top
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            var playerRect = new Rectangle(
                (int)(origin.X + (_world.PlayerX * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(origin.Y + (_world.PlayerY * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(_tileSize * _playerSizeMultiplier),
                (int)(_tileSize * _playerSizeMultiplier));

            if (_playerTex is not null)
                spriteBatch.Draw(_playerTex, playerRect, Color.White);
            else if (_px is not null)
                spriteBatch.Draw(_px, playerRect, Color.Orange);
            spriteBatch.End();

            // Reset depth stencil state before drawing contours
            device.DepthStencilState = DepthStencilState.None;

            if (_useContours)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                _contour.Draw(spriteBatch, _world, origin, _tileSize);
                spriteBatch.End();
            }

            DrawUi(spriteBatch);
            return;
        }

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);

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
                (int)(origin.X + (_world.PlayerX * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(origin.Y + (_world.PlayerY * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(_tileSize * _playerSizeMultiplier),
                (int)(_tileSize * _playerSizeMultiplier));

            if (_playerTex is not null)
                spriteBatch.Draw(_playerTex, pr, Color.White);
            else
                spriteBatch.Draw(_px, pr, Color.Orange);
        }

        spriteBatch.End();

        // Draw smooth contours over the tile grid
        if (_useContours && _contour is not null)
        {
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            _contour.Draw(spriteBatch, _world, origin, _tileSize);
            spriteBatch.End();
        }

        DrawUi(spriteBatch);
    }

    private void DrawUi(SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        var mouse = Mouse.GetState();

        spriteBatch.Begin();
        
        spriteBatch.DrawString(_font, "Dungeon", new Vector2(20, 20), Color.White);
        spriteBatch.DrawString(_font, $"Map Size: {_world.Map.Width}x{_world.Map.Height} | Tile Size: {_tileSize:F0}px", new Vector2(20, 35), Color.Yellow);
        spriteBatch.DrawString(_font, "WASD/Arrows to move. Esc/Backspace to return", new Vector2(20, 50), Color.LightGray);
        spriteBatch.DrawString(
            _font,
            $"SDF(F1): {(_useSdf ? "ON" : "OFF")}  |  Contours(F2): {(_useContours ? "ON" : "OFF")}  |  Mask(F3): {(_useContourMask ? "ON" : "OFF")}  |  DistField(F4): {(_showDistanceField ? "ON" : "OFF")}",
            new Vector2(20, 80),
            Color.LightGray);

        // Draw back to lobby button
        var buttonText = "Back to Lobby";
        var textSize = _font.MeasureString(buttonText);
        var padding = 10;
        var buttonX = 20;
        var buttonY = 110;
        
        _backButtonRect = new Rectangle(
            buttonX - padding,
            buttonY - padding,
            (int)textSize.X + padding * 2,
            (int)textSize.Y + padding * 2);

        var isHovered = _backButtonRect.Contains(mouse.Position);
        var buttonColor = isHovered ? new Color(60, 60, 80) : new Color(40, 40, 60);
        var textColor = isHovered ? Color.Yellow : Color.White;

        // Draw button background
        if (_px is not null)
        {
            spriteBatch.Draw(_px, _backButtonRect, buttonColor);
            
            // Draw button border
            var borderColor = isHovered ? Color.Yellow : Color.Gray;
            var borderThickness = isHovered ? 2 : 1;
            
            // Top border
            spriteBatch.Draw(_px, new Rectangle(_backButtonRect.X, _backButtonRect.Y, _backButtonRect.Width, borderThickness), borderColor);
            // Bottom border
            spriteBatch.Draw(_px, new Rectangle(_backButtonRect.X, _backButtonRect.Bottom - borderThickness, _backButtonRect.Width, borderThickness), borderColor);
            // Left border
            spriteBatch.Draw(_px, new Rectangle(_backButtonRect.X, _backButtonRect.Y, borderThickness, _backButtonRect.Height), borderColor);
            // Right border
            spriteBatch.Draw(_px, new Rectangle(_backButtonRect.Right - borderThickness, _backButtonRect.Y, borderThickness, _backButtonRect.Height), borderColor);
        }

        // Draw button text
        spriteBatch.DrawString(_font, buttonText, new Vector2(buttonX, buttonY), textColor);

        spriteBatch.End();
    }

    private void EnsureLoadedContent(SpriteBatch spriteBatch)
    {
        if (_floorTex is not null && _wallTex is not null && _playerTex is not null && _jfaStepFx is not null && _shadeFx is not null && _solidFx is not null)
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

        _jfaStepFx ??= ContentCache.TryGet<Effect>("effects/SdfJfaStep");
        _shadeFx ??= ContentCache.TryGet<Effect>("effects/SdfShade");
        _solidFx ??= ContentCache.TryGet<Effect>("effects/SolidColor");

        if (_sdf is null && _jfaStepFx is not null && _shadeFx is not null)
            _sdf = new SdfRenderer(spriteBatch.GraphicsDevice, spriteBatch, _jfaStepFx, _shadeFx);

        if (_sdf is not null)
            _sdf.DebugShadeMode = _pendingShadeDebugMode;

        _contour ??= new ContourRenderer(spriteBatch.GraphicsDevice);
    }
}
