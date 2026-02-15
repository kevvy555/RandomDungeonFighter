using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop;
using RandomDungeonFighter.Desktop.Models;
using RandomDungeonFighter.Desktop.Rendering.Sdf;
using RandomDungeonFighter.Desktop.Rendering.Contour;
using RandomDungeonFighter.Desktop.Input;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class GameScreen : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action _backToDungeonGen;
    private readonly RandomDungeonFighter.Desktop.Networking.MultiplayerManager _multiplayer;
    private readonly CharacterService _characterService;
    private readonly KeyboardManager _keyboard = new();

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
    private bool _useContours = false; // Smooth contours debug overlay disabled by default
    private bool _useContourMask = true; // Use contour mask to draw floor/walls
    private bool _showDistanceField = false;
    private bool _showFloor = true; // F5: Toggle floor rendering
    private bool _showInteriorWalls = false; // F6: Toggle interior wall islands
    private bool _showExteriorWalls = true; // F7: Toggle exterior perimeter walls
    private bool _showPlayer = true; // F8: Toggle player sprite
    private int _pendingShadeDebugMode;
    private float _tileSize = 72f;
    private const float MinTileSize = 12f;
    private const float MaxTileSize = 200f;
    private const float ZoomStep = 4f;
    private const float CameraSmoothing = 8f;
    private float _playerSizeMultiplier = 2; // Character size as fraction of tile (0.5 = half tile)
    private float _speedTilesPerSecond = 6f;

    private Vector2 _cameraPx;

    private int _prevScrollValue;
    private MouseState _prevMouse;

    // UI button area
    private Rectangle _backButtonRect;
    private Rectangle _playButtonRect;
    private bool _isPlaying = true; // Start with gameplay enabled

    public GameScreen(SpriteFont? font, CharacterService characterService, RandomDungeonFighter.Desktop.Networking.MultiplayerManager multiplayer, Action backToDungeonGen)
    {
        _font = font;
        _characterService = characterService;
        _backToDungeonGen = backToDungeonGen;
        _multiplayer = multiplayer;

        // Use the session created in MultiplayerLobby (don't clear it!)
        _session = DungeonSessionStore.Current
                   ?? throw new InvalidOperationException("No active dungeon session. Please start from the lobby.");

        _world = _session.World;
        _world.CollisionRadiusTiles = _playerSizeMultiplier * 0.5f;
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
        
        _keyboard.Update(k);

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        if (scrollDelta != 0)
        {
            _tileSize = Math.Clamp(_tileSize + (MathF.Sign(scrollDelta) * ZoomStep), MinTileSize, MaxTileSize);
        }

        // Check for button click
        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_playButtonRect.Contains(mouse.Position))
                _isPlaying = true;
        }

        var input = new DungeonInputState(
            Up: k.IsKeyDown(Keys.W) || k.IsKeyDown(Keys.Up),
            Down: k.IsKeyDown(Keys.S) || k.IsKeyDown(Keys.Down),
            Left: k.IsKeyDown(Keys.A) || k.IsKeyDown(Keys.Left),
            Right: k.IsKeyDown(Keys.D) || k.IsKeyDown(Keys.Right));

        if (_isPlaying)
        {
            DungeonMovement.Step(_world, input, _speedTilesPerSecond, (float)gameTime.ElapsedGameTime.TotalSeconds);
            _multiplayer.UpdateLocalPlayer(_world.PlayerX, _world.PlayerY);
        }

        // Check for keyboard shortcuts
        if (_keyboard.WasPressed(k, Keys.F1)) _useSdf = !_useSdf;
        if (_keyboard.WasPressed(k, Keys.F2)) _useContours = !_useContours;
        if (_keyboard.WasPressed(k, Keys.F3)) _useContourMask = !_useContourMask;
        if (_keyboard.WasPressed(k, Keys.F4)) _showDistanceField = !_showDistanceField;
        if (_keyboard.WasPressed(k, Keys.F5)) _showFloor = !_showFloor;
        if (_keyboard.WasPressed(k, Keys.F6)) _showInteriorWalls = !_showInteriorWalls;
        if (_keyboard.WasPressed(k, Keys.F7)) _showExteriorWalls = !_showExteriorWalls;
        if (_keyboard.WasPressed(k, Keys.F8)) _showPlayer = !_showPlayer;

        if (_keyboard.WasPressed(k, Keys.Escape) || _keyboard.WasPressed(k, Keys.Back))
        {
            _backToDungeonGen();
        }

        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_backButtonRect.Contains(mouse.Position))
                _backToDungeonGen();
        }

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
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var smoothing = 1f - MathF.Exp(-CameraSmoothing * dt);
        _cameraPx = Vector2.Lerp(_cameraPx, desiredCam, smoothing);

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

            // FIRST: Fill entire stencil area with floor texture (base layer)
            // This eliminates white gaps and provides a foundation
            if (_showFloor)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
                if (_px is not null)
                {
                    // Fill entire stencil area with floor - no per-tile checking
                    for (var y = 0; y < map.Height; y++)
                    for (var x = 0; x < map.Width; x++)
                    {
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
            }

            // SECOND: Draw rock texture on top where solid (interior wall obstacles)
            if (_showInteriorWalls)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilInside);
                if (_px is not null)
                {
                    for (var y = 0; y < map.Height; y++)
                    for (var x = 0; x < map.Width; x++)
                    {
                        var isSolid = map.Sample(x, y) > 0;
                        if (!isSolid)
                            continue; // Only draw rock on solid tiles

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
            }

            // THIRD: Draw exterior walls (everything outside the smooth contour)
            if (_showExteriorWalls)
            {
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
            }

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
            if (_showPlayer)
            {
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

                foreach (var player in _multiplayer.RemotePlayerStates)
                {
                    if (player.PlayerId == _multiplayer.LocalPlayerId)
                        continue;

                    var remoteRect = new Rectangle(
                        (int)(origin.X + (player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                        (int)(origin.Y + (player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                        (int)(_tileSize * _playerSizeMultiplier),
                        (int)(_tileSize * _playerSizeMultiplier));

                    if (_playerTex is not null)
                        spriteBatch.Draw(_playerTex, remoteRect, Color.LightBlue);
                    else if (_px is not null)
                        spriteBatch.Draw(_px, remoteRect, Color.CornflowerBlue);
                }

                spriteBatch.End();
            }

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
                
                // Skip based on layer visibility (in non-contour mode, walls = exterior)
                if (solid && !_showExteriorWalls)
                    continue;
                if (!solid && !_showFloor)
                    continue;
                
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
            if (_showPlayer)
            {
                var pr = new Rectangle(
                    (int)(origin.X + (_world.PlayerX * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                    (int)(origin.Y + (_world.PlayerY * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                    (int)(_tileSize * _playerSizeMultiplier),
                    (int)(_tileSize * _playerSizeMultiplier));

                if (_playerTex is not null)
                    spriteBatch.Draw(_playerTex, pr, Color.White);
                else
                    spriteBatch.Draw(_px, pr, Color.Orange);

                foreach (var player in _multiplayer.RemotePlayerStates)
                {
                    if (player.PlayerId == _multiplayer.LocalPlayerId)
                        continue;

                    var remoteRect = new Rectangle(
                        (int)(origin.X + (player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                        (int)(origin.Y + (player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                        (int)(_tileSize * _playerSizeMultiplier),
                        (int)(_tileSize * _playerSizeMultiplier));

                    if (_playerTex is not null)
                        spriteBatch.Draw(_playerTex, remoteRect, Color.LightBlue);
                    else
                        spriteBatch.Draw(_px, remoteRect, Color.CornflowerBlue);
                }
            }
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
        var viewport = spriteBatch.GraphicsDevice.Viewport;

        spriteBatch.Begin();
        
        // Draw basic info on left side
        spriteBatch.DrawString(_font, "Dungeon", new Vector2(20, 20), Color.White);
        spriteBatch.DrawString(_font, "WASD/Arrows to move. Esc/Backspace to return", new Vector2(20, 40), Color.LightGray);

        // Draw back to lobby button
        var buttonText = "Back to Lobby";
        var textSize = _font.MeasureString(buttonText);
        var padding = 10;
        var buttonX = 20;
        var buttonY = 70;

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

        // Draw debug panel on right side
        var debugTexts = new[]
        {
            ("Map Info", $"{_world.Map.Width}x{_world.Map.Height} | {_tileSize:F0}px", Color.Yellow),
            ("", "", Color.Transparent), // Spacer
            ("Rendering", "", Color.White),
            ("F1 - SDF", _useSdf ? "ON" : "OFF", _useSdf ? Color.LightGreen : Color.Gray),
            ("F2 - Contours", _useContours ? "ON" : "OFF", _useContours ? Color.LightGreen : Color.Gray),
            ("F3 - Mask", _useContourMask ? "ON" : "OFF", _useContourMask ? Color.LightGreen : Color.Gray),
            ("F4 - DistField", _showDistanceField ? "ON" : "OFF", _showDistanceField ? Color.LightGreen : Color.Gray),
            ("", "", Color.Transparent), // Spacer
            ("Layers", "", Color.White),
            ("F5 - Floor", _showFloor ? "ON" : "OFF", _showFloor ? Color.LightGreen : Color.Gray),
            ("F6 - IntWalls", _showInteriorWalls ? "ON" : "OFF", _showInteriorWalls ? Color.LightGreen : Color.Gray),
            ("F7 - ExtWalls", _showExteriorWalls ? "ON" : "OFF", _showExteriorWalls ? Color.LightGreen : Color.Gray),
            ("F8 - Player", _showPlayer ? "ON" : "OFF", _showPlayer ? Color.LightGreen : Color.Gray)
        };

        // Calculate panel dimensions
        float maxWidth = 0;
        foreach (var (label, value, _) in debugTexts)
        {
            if (string.IsNullOrEmpty(label)) continue;
            var labelSize = _font.MeasureString(label);
            var valueSize = string.IsNullOrEmpty(value) ? Vector2.Zero : _font.MeasureString(value);
            var lineWidth = labelSize.X + (string.IsNullOrEmpty(value) ? 0 : 10 + valueSize.X);
            if (lineWidth > maxWidth) maxWidth = lineWidth;
        }

        var panelPadding = 15;
        var lineHeight = 20;
        var panelWidth = maxWidth + panelPadding * 2;
        var panelHeight = debugTexts.Length * lineHeight + panelPadding * 2;
        var panelX = viewport.Width - panelWidth - 20;
        var panelY = 20;

        // Draw semi-transparent background panel
        if (_px is not null)
        {
            var panelRect = new Rectangle((int)panelX, (int)panelY, (int)panelWidth, (int)panelHeight);
            spriteBatch.Draw(_px, panelRect, new Color(0, 0, 0, 180));
            
            // Draw panel border
            var borderColor = new Color(100, 100, 120);
            var borderThickness = 2;
            
            // Top border
            spriteBatch.Draw(_px, new Rectangle(panelRect.X, panelRect.Y, panelRect.Width, borderThickness), borderColor);
            // Bottom border
            spriteBatch.Draw(_px, new Rectangle(panelRect.X, panelRect.Bottom - borderThickness, panelRect.Width, borderThickness), borderColor);
            // Left border
            spriteBatch.Draw(_px, new Rectangle(panelRect.X, panelRect.Y, borderThickness, panelRect.Height), borderColor);
            // Right border
            spriteBatch.Draw(_px, new Rectangle(panelRect.Right - borderThickness, panelRect.Y, borderThickness, panelRect.Height), borderColor);
        }

        // Draw debug text lines
        var currentY = panelY + panelPadding;
        foreach (var (label, value, color) in debugTexts)
        {
            if (string.IsNullOrEmpty(label))
            {
                currentY += lineHeight;
                continue;
            }

            var textX = panelX + panelPadding;
            
            if (string.IsNullOrEmpty(value))
            {
                // Header
                spriteBatch.DrawString(_font, label, new Vector2(textX, currentY), color);
            }
            else
            {
                // Label: Value format
                spriteBatch.DrawString(_font, label, new Vector2(textX, currentY), Color.LightGray);
                var labelSize = _font.MeasureString(label);
                spriteBatch.DrawString(_font, value, new Vector2(textX + labelSize.X + 10, currentY), color);
            }
            
            currentY += lineHeight;
        }

        var playText = _isPlaying ? "Playing" : "Play";
        var playPadding = 12;
        var playSize = _font.MeasureString(playText);
        var playWidth = playSize.X + playPadding * 2;
        var playHeight = playSize.Y + playPadding * 2;
        var playX = viewport.Width - playWidth - 20;
        var playY = viewport.Height - playHeight - 20;

        _playButtonRect = new Rectangle((int)playX, (int)playY, (int)playWidth, (int)playHeight);
        var playHovered = _playButtonRect.Contains(mouse.Position);
        var playColor = playHovered ? new Color(60, 60, 80) : new Color(40, 40, 60);
        var playTextColor = playHovered ? Color.Yellow : Color.White;

        if (_px is not null)
        {
            spriteBatch.Draw(_px, _playButtonRect, playColor);
            spriteBatch.Draw(_px, new Rectangle(_playButtonRect.X, _playButtonRect.Y, _playButtonRect.Width, 2), Color.Gray);
            spriteBatch.Draw(_px, new Rectangle(_playButtonRect.X, _playButtonRect.Bottom - 2, _playButtonRect.Width, 2), Color.Gray);
            spriteBatch.Draw(_px, new Rectangle(_playButtonRect.X, _playButtonRect.Y, 2, _playButtonRect.Height), Color.Gray);
            spriteBatch.Draw(_px, new Rectangle(_playButtonRect.Right - 2, _playButtonRect.Y, 2, _playButtonRect.Height), Color.Gray);
        }

        spriteBatch.DrawString(_font, playText, new Vector2(playX + playPadding, playY + playPadding), playTextColor);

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
        
        // Load player texture based on current character
        _playerTex ??= GetPlayerTexture();

        _jfaStepFx ??= ContentCache.TryGet<Effect>("effects/SdfJfaStep");
        _shadeFx ??= ContentCache.TryGet<Effect>("effects/SdfShade");
        _solidFx ??= ContentCache.TryGet<Effect>("effects/SolidColor");

        if (_sdf is null && _jfaStepFx is not null && _shadeFx is not null)
            _sdf = new SdfRenderer(spriteBatch.GraphicsDevice, spriteBatch, _jfaStepFx, _shadeFx);

        if (_sdf is not null)
            _sdf.DebugShadeMode = _pendingShadeDebugMode;

        _contour ??= new ContourRenderer(spriteBatch.GraphicsDevice);
    }

    private Texture2D? GetPlayerTexture()
    {
        var currentCharacter = _characterService.GetCurrentCharacter();
        if (currentCharacter == null)
        {
            // Fallback to dwarf if no character selected
            return ContentCache.TryGet<Texture2D>("images/Dwarf_transparent")
                   ?? ContentCache.TryGet<Texture2D>("Dwarf_transparent");
        }

        // Get image path based on character race and class
        var imagePath = GetImagePathForCharacter(currentCharacter.Race, currentCharacter.Class);
        
        // Try to load the texture
        var texture = ContentCache.TryGet<Texture2D>(imagePath);
        
        // Fallback to dwarf if texture not found
        if (texture == null)
        {
            System.Diagnostics.Debug.WriteLine($"Character texture not found: {imagePath}, using fallback");
            texture = ContentCache.TryGet<Texture2D>("images/Dwarf_transparent")
                   ?? ContentCache.TryGet<Texture2D>("Dwarf_transparent");
        }

        return texture;
    }

    private string GetImagePathForCharacter(CharacterRace race, CharacterClass charClass)
    {
        return charClass switch
        {
            CharacterClass.Warrior => race switch
            {
                CharacterRace.Dwarf => "images/Players/DwarfWarriorBack",
                CharacterRace.Elf => "images/Players/ElfWarriorBack",
                CharacterRace.Human => "images/Players/HumanWarriorBack",
                _ => "images/Players/DwarfWarriorBack"
            },
            CharacterClass.Wizard => "images/Old/Wizard",
            _ => "images/Old/Wizard"
        };
    }
}
