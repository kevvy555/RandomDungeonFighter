using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using Clipboard = System.Windows.Forms.Clipboard;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.Desktop;
using RandomDungeonFighter.Desktop.Rendering.Sdf;
using RandomDungeonFighter.Desktop.Rendering.Contour;
using RandomDungeonFighter.Desktop.Input;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class GameScreen : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action _backToDungeonGen;
    private readonly MultiplayerManager _multiplayer;
    private readonly CharacterService _characterService;
    private readonly DesktopInputActionSource _input = new();

    private readonly GameSessionController _sessionController;
    private readonly DungeonWorld _world;

    private Texture2D? _px;
    private Texture2D? _floorTex;
    private Texture2D? _wallTex;
    private Texture2D?[] _brokenRockStages = new Texture2D?[4];
    private Texture2D? _doorTex;
    private Texture2D? _doorOpenTex;
    private Texture2D? _playerTex;
    
    // Tile variant textures (6 different tiles for visual variety)
    private Texture2D?[] _tileVariants = new Texture2D?[6];
    private bool _tileVariantsLoadAttempted;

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

    private Vector2 _cameraPx;

    private int _prevScrollValue;
    private MouseState _prevMouse;
    private KeyboardState _prevKeyboard;

    private bool _showDebugWindow;
    private bool _showDebugInfo = true;
    private bool _showDebugWarnings = true;
    private bool _showDebugErrors = true;
    private int _debugViewLayer = -1;
    private bool _showCellDebug = true;

    private Rectangle _debugPanelRect;
    private Rectangle _debugCopyRect;
    private Rectangle _debugInfoRect;
    private Rectangle _debugWarningRect;
    private Rectangle _debugErrorRect;
    private Rectangle _debugLayerUpRect;
    private Rectangle _debugLayerDownRect;
    private Rectangle _debugCellInfoRect;

    // UI button area
    private Rectangle _backButtonRect;
    private Rectangle _playButtonRect;
    private (int X, int Y)? _hoverTile;

    public GameScreen(SpriteFont? font, CharacterService characterService, MultiplayerManager multiplayer, Action backToDungeonGen)
    {
        _font = font;
        _characterService = characterService;
        _backToDungeonGen = backToDungeonGen;
        _multiplayer = multiplayer;

        var session = DungeonSessionStore.Current
                   ?? throw new InvalidOperationException("No active dungeon session. Please start from the lobby.");

        _sessionController = new GameSessionController(session, _multiplayer);
        _sessionController.SetCollisionRadius(_playerSizeMultiplier * 0.5f);
        _world = _sessionController.World;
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
        var mouse = Mouse.GetState();
        var keyboard = Keyboard.GetState();

        _input.Update();

        if (keyboard.IsKeyDown(Keys.F12) && _prevKeyboard.IsKeyUp(Keys.F12))
        {
            _showDebugWindow = !_showDebugWindow;
            if (!_showDebugWindow)
                _debugViewLayer = -1;
        }

        var scrollDelta = mouse.ScrollWheelValue - _prevScrollValue;
        if (scrollDelta != 0)
        {
            _tileSize = Math.Clamp(_tileSize + (MathF.Sign(scrollDelta) * ZoomStep), MinTileSize, MaxTileSize);
        }

        UpdateHoverTile(mouse);

        // Check for button click
        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_showDebugWindow && _debugPanelRect.Contains(mouse.Position))
            {
                if (_debugCopyRect.Contains(mouse.Position))
                {
                    try
                    {
                        Clipboard.SetText(DebugLog.GetAllText());
                        DebugLog.Log("Copied debug log to clipboard.");
                    }
                    catch (Exception ex)
                    {
                        DebugLog.Log("Failed to copy debug log to clipboard.", DebugLogSeverity.Error, ex);
                    }
                }
                else if (_debugInfoRect.Contains(mouse.Position))
                {
                    _showDebugInfo = !_showDebugInfo;
                }
                else if (_debugWarningRect.Contains(mouse.Position))
                {
                    _showDebugWarnings = !_showDebugWarnings;
                }
                else if (_debugErrorRect.Contains(mouse.Position))
                {
                    _showDebugErrors = !_showDebugErrors;
                }
                else if (_debugLayerUpRect.Contains(mouse.Position))
                {
                    var maxLayer = _sessionController.Session.TotalLayers - 1;
                    if (_debugViewLayer < 0)
                        _debugViewLayer = GetPlayerLayer();
                    _debugViewLayer = Math.Max(0, _debugViewLayer - 1);
                    DebugLog.Log($"[DEBUG VIEW] Layer view set to {_debugViewLayer}/{maxLayer}");
                }
                else if (_debugLayerDownRect.Contains(mouse.Position))
                {
                    var maxLayer = _sessionController.Session.TotalLayers - 1;
                    if (_debugViewLayer < 0)
                        _debugViewLayer = GetPlayerLayer();
                    _debugViewLayer = Math.Min(maxLayer, _debugViewLayer + 1);
                    DebugLog.Log($"[DEBUG VIEW] Layer view set to {_debugViewLayer}/{maxLayer}");
                }
                else if (_debugCellInfoRect.Contains(mouse.Position))
                {
                    _showCellDebug = !_showCellDebug;
                }
            }
            else if (_playButtonRect.Contains(mouse.Position))
            {
                _sessionController.IsPlaying = true;
            }
            else if (_backButtonRect.Contains(mouse.Position))
            {
                _backToDungeonGen();
            }
            else
            {
                var damage = _characterService.GetCurrentCharacter()?.BaseDamage ?? 10f;
                if (_hoverTile is { } target)
                    _sessionController.TryAttackAt(target.X, target.Y, damage);
                else
                    _sessionController.TryAttack(damage);
            }
        }

        var input = new DungeonInputState(
            Up: _input.IsPressed(InputAction.MoveUp),
            Down: _input.IsPressed(InputAction.MoveDown),
            Left: _input.IsPressed(InputAction.MoveLeft),
            Right: _input.IsPressed(InputAction.MoveRight));

        _sessionController.Update(input, (float)gameTime.ElapsedGameTime.TotalSeconds);

        // Check for keyboard shortcuts
        if (_input.WasPressed(InputAction.ToggleSdf)) _useSdf = !_useSdf;
        if (_input.WasPressed(InputAction.ToggleContours)) _useContours = !_useContours;
        if (_input.WasPressed(InputAction.ToggleMask)) _useContourMask = !_useContourMask;
        if (_input.WasPressed(InputAction.ToggleDistanceField)) _showDistanceField = !_showDistanceField;
        if (_input.WasPressed(InputAction.ToggleFloor)) _showFloor = !_showFloor;
        if (_input.WasPressed(InputAction.ToggleInteriorWalls)) _showInteriorWalls = !_showInteriorWalls;
        if (_input.WasPressed(InputAction.ToggleExteriorWalls)) _showExteriorWalls = !_showExteriorWalls;
        if (_input.WasPressed(InputAction.TogglePlayer)) _showPlayer = !_showPlayer;
        if (_input.WasPressed(InputAction.LevelUp)) _sessionController.TryChangePlayerLayer(-1);
        if (_input.WasPressed(InputAction.LevelDown)) _sessionController.TryChangePlayerLayer(1);

        if (_input.WasPressed(InputAction.Cancel))
        {
            _backToDungeonGen();
        }

        _prevScrollValue = mouse.ScrollWheelValue;
        _prevMouse = mouse;
        _prevKeyboard = keyboard;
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
            (_world.Player.X + 0.5f) * _tileSize,
            (_world.Player.Y + 0.5f) * _tileSize);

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

        if (_debugViewLayer >= 0)
        {
            DrawLayerDebugView(spriteBatch, origin, _debugViewLayer);
            DrawAttackFocus(spriteBatch, origin);
            DrawTileDurability(spriteBatch, origin);
            DrawUi(spriteBatch);
            return;
        }

        var playerLayer = GetPlayerLayer();
        if (playerLayer > 0 && !_useSdf && !(_useContourMask && _contour is not null))
        {
            DrawLayerDebugView(spriteBatch, origin, playerLayer);

            if (_useContours && _contour is not null)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                _contour.Draw(spriteBatch, _world, origin, _tileSize);
                spriteBatch.End();
            }

            if (_showPlayer)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                var playerRect = new Rectangle(
                    (int)(origin.X + (_world.Player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                    (int)(origin.Y + (_world.Player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                    (int)(_tileSize * _playerSizeMultiplier),
                    (int)(_tileSize * _playerSizeMultiplier));

                if (_playerTex is not null)
                    spriteBatch.Draw(_playerTex, playerRect, Color.White);
                else if (_px is not null)
                    spriteBatch.Draw(_px, playerRect, Color.Orange);
                spriteBatch.End();
            }

            DrawAttackFocus(spriteBatch, origin);
            DrawTileDurability(spriteBatch, origin);
            DrawUi(spriteBatch);
            return;
        }

        if (_useSdf && _sdf is not null)
        {
            _sdf.SetCamera(_cameraPx, vp, _world, _tileSize);
            _sdf.Draw(_world, vp, _cameraPx, _tileSize);

            DrawDoorOverlays(spriteBatch, origin);

            // Player still drawn as sprite in world-space.
            spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            var pr = new Rectangle(
                (int)(origin.X + (_world.Player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(origin.Y + (_world.Player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                (int)(_tileSize * _playerSizeMultiplier),
                (int)(_tileSize * _playerSizeMultiplier));

            if (_playerTex is not null)
                spriteBatch.Draw(_playerTex, pr, Color.White);
            else if (_px is not null)
                spriteBatch.Draw(_px, pr, Color.Orange);
            spriteBatch.End();

            DrawAttackFocus(spriteBatch, origin);
            DrawTileDurability(spriteBatch, origin);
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

            DrawDoorOverlays(spriteBatch, origin, stencilInside);
            DrawFloorHoles(spriteBatch, origin, stencilInside);
            DrawAttackFocus(spriteBatch, origin, stencilInside);

            // Player on top
            if (_showPlayer)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                var playerRect = new Rectangle(
                    (int)(origin.X + (_world.Player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                    (int)(origin.Y + (_world.Player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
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

            DrawAttackFocus(spriteBatch, origin);
            DrawTileDurability(spriteBatch, origin);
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

            DrawDoorOverlays(spriteBatch, origin);
            DrawFloorHoles(spriteBatch, origin);

             // Player.
            if (_showPlayer)
            {
                var pr = new Rectangle(
                    (int)(origin.X + (_world.Player.X * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
                    (int)(origin.Y + (_world.Player.Y * _tileSize) - (_tileSize * _playerSizeMultiplier * 0.5f)),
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

        DrawAttackFocus(spriteBatch, origin);
        DrawTileDurability(spriteBatch, origin);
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
        var currentLayerDisplay = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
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
            ("F8 - Player", _showPlayer ? "ON" : "OFF", _showPlayer ? Color.LightGreen : Color.Gray),
            ("", "", Color.Transparent), // Spacer
            ("Debug Layer", $"L{currentLayerDisplay}", Color.LightGray),
            ("", "", Color.Transparent), // Spacer
            ("Controls", "", Color.White),
            ("Click to attack", "", Color.LightGray),
            ("F12 - Toggle debug", "", Color.LightGray),
            ("Esc - Back to lobby", "", Color.LightGray)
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

        var playText = _sessionController.IsPlaying ? "Playing" : "Play";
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

        DrawDebugWindow(spriteBatch, viewport);

        spriteBatch.End();
    }

    private void DrawDebugWindow(SpriteBatch spriteBatch, Viewport viewport)
    {
        if (!_showDebugWindow || _font is null || _px is null)
            return;

        var panelWidth = (int)(viewport.Width * 0.2f);
        var panelRect = new Rectangle(viewport.Width - panelWidth, 0, panelWidth, viewport.Height);
        _debugPanelRect = panelRect;

        spriteBatch.Draw(_px, panelRect, new Color(0, 0, 0, 200));

        var padding = 8;
        var buttonPadding = 6;
        var buttonHeight = (int)(_font.LineSpacing * 0.9f) + buttonPadding * 2;
        var buttonY = panelRect.Y + padding;
        var buttonX = panelRect.X + padding;

        DrawDebugButton(spriteBatch, "Copy", ref buttonX, buttonY, buttonPadding, Color.LightGray, out _debugCopyRect);
        DrawDebugToggle(spriteBatch, "Info", _showDebugInfo, ref buttonX, buttonY, buttonPadding, Color.LightGray, out _debugInfoRect);
        DrawDebugToggle(spriteBatch, "Warn", _showDebugWarnings, ref buttonX, buttonY, buttonPadding, Color.Khaki, out _debugWarningRect);
        DrawDebugToggle(spriteBatch, "Error", _showDebugErrors, ref buttonX, buttonY, buttonPadding, Color.LightCoral, out _debugErrorRect);
        DrawDebugButton(spriteBatch, "Layer Up", ref buttonX, buttonY, buttonPadding, Color.LightGray, out _debugLayerUpRect);
        DrawDebugButton(spriteBatch, "Layer Down", ref buttonX, buttonY, buttonPadding, Color.LightGray, out _debugLayerDownRect);

        buttonY += buttonHeight + padding;
        buttonX = panelRect.X + padding;
        DrawDebugToggle(spriteBatch, "Cell Debug", _showCellDebug, ref buttonX, buttonY, buttonPadding, Color.LightGray, out _debugCellInfoRect);

        var infoY = buttonY + buttonHeight + padding;
        var layerInfo = GetDebugLayerInfo();
        var infoScale = 0.75f;
        foreach (var line in layerInfo)
        {
            spriteBatch.DrawString(_font, line, new Vector2(panelRect.X + padding, infoY), Color.LightGray, 0f, Vector2.Zero, infoScale, SpriteEffects.None, 0f);
            infoY += (int)(_font.LineSpacing * infoScale) + 2;
        }

        var logsTop = infoY + padding;
        var logsBottom = panelRect.Bottom - padding;
        var availableHeight = logsBottom - logsTop;
        var textScale = 0.7f;
        var lineHeight = (int)(_font.LineSpacing * textScale) + 2;
        var maxLines = Math.Max(1, availableHeight / lineHeight);

        var entries = DebugLog.GetSnapshot();
        var filtered = new List<DebugLogEntry>(maxLines);
        for (var i = entries.Count - 1; i >= 0 && filtered.Count < maxLines; i--)
        {
            var entry = entries[i];
            if (!IsSeverityVisible(entry.Severity))
                continue;
            filtered.Add(entry);
        }
        filtered.Reverse();

        var textY = logsTop;
        foreach (var entry in filtered)
        {
            var color = entry.Severity switch
            {
                DebugLogSeverity.Error => Color.OrangeRed,
                DebugLogSeverity.Warning => Color.Khaki,
                _ => Color.LightGray
            };
            spriteBatch.DrawString(_font, entry.ToSingleLineString(), new Vector2(panelRect.X + padding, textY), color, 0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            textY += lineHeight;
        }
    }

    private void DrawDebugButton(SpriteBatch spriteBatch, string text, ref int x, int y, int padding, Color textColor, out Rectangle rect)
    {
        var size = _font.MeasureString(text);
        var width = (int)size.X + padding * 2;
        var height = (int)size.Y + padding * 2;
        rect = new Rectangle(x, y, width, height);
        spriteBatch.Draw(_px!, rect, new Color(40, 40, 60));
        spriteBatch.DrawString(_font, text, new Vector2(x + padding, y + padding), textColor);
        x += width + padding;
    }

    private void DrawDebugToggle(SpriteBatch spriteBatch, string text, bool enabled, ref int x, int y, int padding, Color textColor, out Rectangle rect)
    {
        var size = _font.MeasureString(text);
        var width = (int)size.X + padding * 2;
        var height = (int)size.Y + padding * 2;
        rect = new Rectangle(x, y, width, height);
        var bg = enabled ? new Color(50, 70, 50) : new Color(50, 50, 50);
        spriteBatch.Draw(_px!, rect, bg);
        spriteBatch.DrawString(_font, text, new Vector2(x + padding, y + padding), textColor);
        x += width + padding;
    }

    private bool IsSeverityVisible(DebugLogSeverity severity)
    {
        return severity switch
        {
            DebugLogSeverity.Error => _showDebugErrors,
            DebugLogSeverity.Warning => _showDebugWarnings,
            _ => _showDebugInfo
        };
    }

    private void EnsureLoadedContent(SpriteBatch spriteBatch)
    {
        // Check if tile variants are all loaded
        bool allTileVariantsLoaded = true;
        for (int i = 0; i < 6; i++)
        {
            if (_tileVariants[i] is null)
            {
                allTileVariantsLoaded = false;
                break;
            }
        }

        if (_floorTex is not null && _wallTex is not null && _brokenRockStages[0] is not null && _brokenRockStages[3] is not null && _playerTex is not null && _jfaStepFx is not null && _shadeFx is not null && _solidFx is not null && allTileVariantsLoaded)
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
        _brokenRockStages[0] ??= ContentCache.TryGet<Texture2D>("images/BrokenRock1")
                        ?? ContentCache.TryGet<Texture2D>("BrokenRock1");
        _brokenRockStages[1] ??= ContentCache.TryGet<Texture2D>("images/BrokenRock2")
                        ?? ContentCache.TryGet<Texture2D>("BrokenRock2");
        _brokenRockStages[2] ??= ContentCache.TryGet<Texture2D>("images/BrokenRock3")
                        ?? ContentCache.TryGet<Texture2D>("BrokenRock3");
        _brokenRockStages[3] ??= ContentCache.TryGet<Texture2D>("images/BrokenRock4")
                        ?? ContentCache.TryGet<Texture2D>("BrokenRock4");
        _doorTex ??= ContentCache.TryGet<Texture2D>("images/DoorTop")
                    ?? ContentCache.TryGet<Texture2D>("DoorTop");
        _doorOpenTex ??= ContentCache.TryGet<Texture2D>("images/DoorTopRight")
                        ?? ContentCache.TryGet<Texture2D>("DoorTopRight");
        
        // Load player texture based on current character
        _playerTex ??= GetPlayerTexture();

        // Load 6 tile variants from RepeatingTiles folder
        if (!_tileVariantsLoadAttempted)
        {
            _tileVariantsLoadAttempted = true;
            _tileVariants[0] ??= ContentCache.TryGet<Texture2D>("images/Tiles/RepeatingTiles/A_digital_pixel_art_top-down_seamless_texture_show");
            _tileVariants[1] ??= ContentCache.TryGet<Texture2D>("images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_depicts_an");
            _tileVariants[2] ??= ContentCache.TryGet<Texture2D>("images/Tiles/RepeatingTiles/A_pixel_art_top-down_dungeon_floor_tile_features_w");
            _tileVariants[3] ??= ContentCache.TryGet<Texture2D>("images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_dungeon_floor_tile_f");
            _tileVariants[4] ??= ContentCache.TryGet<Texture2D>("images/Tiles/RepeatingTiles/A_pixel_art_top-down_seamless_texture_of_stone_dun");
            _tileVariants[5] ??= ContentCache.TryGet<Texture2D>("images/Tiles/RepeatingTiles/MarbleTile");
        }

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
            DebugLog.Log($"Character texture not found: {imagePath}, using fallback", DebugLogSeverity.Warning);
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

    private void DrawDoorOverlays(SpriteBatch spriteBatch, Vector2 origin, DepthStencilState? stencilState = null)
    {
        if (_doorTex is null && _doorOpenTex is null)
            return;

        var tileLayer = _sessionController.Session.TileLayer;
        var exposedLayerDepth = _sessionController.Session.ExposedLayerDepth;
        if (tileLayer.Tiles.Count == 0)
            return;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: stencilState);
        foreach (var tile in tileLayer.Tiles.Values)
        {
            if (tile.ObjectType != "Door")
                continue;

            // Only draw if this tile is at the exposed layer
            var currentExposed = exposedLayerDepth[tile.GridY][tile.GridX];
            if (tile.LayerDepth != currentExposed)
                continue;

            var tex = tile.IsOpen ? _doorOpenTex : _doorTex;
            if (tex is null)
                continue;

            var r = new Rectangle(
                (int)(origin.X + (tile.GridX * _tileSize)),
                (int)(origin.Y + (tile.GridY * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            spriteBatch.Draw(tex, r, Color.White);
        }
        spriteBatch.End();
    }

    private void DrawFloorHoles(SpriteBatch spriteBatch, Vector2 origin, DepthStencilState? stencilState = null)
    {
        var tileLayer = _sessionController.Session.TileLayer;
        var exposedLayerDepth = _sessionController.Session.ExposedLayerDepth;
        if (tileLayer.Tiles.Count == 0)
            return;

        var depthState = stencilState ?? DepthStencilState.None;
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, depthStencilState: depthState);
        foreach (var tile in tileLayer.Tiles.Values)
        {
            // Only consider visible tiles for the exposed layer.
            if (tile.ObjectType != "Floor" && tile.ObjectType != "Wall" && tile.ObjectType != "Door" && tile.ObjectType != "BrokenRock")
                continue;

            var currentExposed = exposedLayerDepth[tile.GridY][tile.GridX];
            if (tile.LayerDepth != currentExposed)
                continue;

            // Only render overlays for deeper layers; layer 0 uses base tiles.
            if (tile.LayerDepth == 0)
                continue;

            var brightness = MathF.Max(0.15f, 0.6f - (tile.LayerDepth * 0.25f));
            var color = new Color(brightness, brightness, brightness);

            var r = new Rectangle(
                (int)(origin.X + (tile.GridX * _tileSize)),
                (int)(origin.Y + (tile.GridY * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            var viewLayer = GetPlayerLayer();
            var isMapLayer = _sessionController.Session.IsMapLayer(tile.LayerDepth);
            if (tile.ObjectType == "BrokenRock")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null)
                    spriteBatch.Draw(brokenTex, r, color);
            }
            else if (isMapLayer && tile.ObjectType == "Floor" && tile.LayerDepth == viewLayer)
            {
                var layerVariant = _sessionController.Session.GetLayerTileVariant(tile.LayerDepth);
                var variantTex = _tileVariants[layerVariant] ?? _wallTex;
                if (variantTex is not null)
                    spriteBatch.Draw(variantTex, r, color);
            }
            else if (isMapLayer && tile.ObjectType == "Floor")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null)
                    spriteBatch.Draw(brokenTex, r, color);
            }
            else if (!isMapLayer && tile.ObjectType == "Floor")
            {
                var brokenTex = _brokenRockStages[3] ?? _wallTex;
                if (brokenTex is not null)
                    spriteBatch.Draw(brokenTex, r, color);
            }
            else if (!isMapLayer && tile.ObjectType == "Wall")
            {
                var damageTex = GetRockDamageTexture(tile) ?? _wallTex;
                if (damageTex is not null)
                    spriteBatch.Draw(damageTex, r, color);
            }
            else
            {
                if (_wallTex is not null)
                    spriteBatch.Draw(_wallTex, r, color);
            }
        }
        spriteBatch.End();
    }

    private Texture2D? GetRockDamageTexture(DungeonTile tile)
    {
        if (tile.MaxDurability <= 0)
            return _wallTex;

        var percent = tile.Durability / tile.MaxDurability;
        if (percent <= 0.25f)
            return _brokenRockStages[3] ?? _wallTex;
        if (percent <= 0.5f)
            return _brokenRockStages[2] ?? _wallTex;
        if (percent <= 0.75f)
            return _brokenRockStages[1] ?? _wallTex;
        if (percent <= 0.99f)
            return _brokenRockStages[0] ?? _wallTex;

        return _wallTex;
    }

    private void DrawTileDurability(SpriteBatch spriteBatch, Vector2 origin)
    {
        if (_font is null || !_showCellDebug)
            return;

        var tileLayer = _sessionController.Session.TileLayer;
        var map = _world.Map;
        if (tileLayer.Tiles.Count == 0)
            return;

        var targetLayer = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
        var isMapLayer = _sessionController.Session.IsMapLayer(targetLayer);

        const float debugScale = 0.9f;
        var lineHeight = _font.LineSpacing * debugScale;

        spriteBatch.Begin();
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var isWall = true;
            if (isMapLayer && _sessionController.Session.GeneratedLayers[targetLayer])
            {
                var layerMap = _sessionController.Session.LevelMaps[targetLayer];
                if (layerMap is not null)
                    isWall = layerMap.Sample(x, y) > 0f;
            }

            var textColor = isMapLayer
                ? (isWall ? Color.Yellow : Color.LimeGreen)
                : Color.OrangeRed;

            var pos = new Vector2(
                origin.X + (x * _tileSize) + 2,
                origin.Y + (y * _tileSize) + 2);

            spriteBatch.DrawString(_font, $"L{targetLayer}", pos, textColor, 0f, Vector2.Zero, debugScale, SpriteEffects.None, 0f);

            if (tileLayer.TryGetTile(x, y, targetLayer, out var tile))
            {
                var durText = $"{tile.Durability:0}";
                spriteBatch.DrawString(_font, durText, new Vector2(pos.X, pos.Y + lineHeight), textColor, 0f, Vector2.Zero, debugScale, SpriteEffects.None, 0f);
            }
        }
        spriteBatch.End();
    }

    private void UpdateHoverTile(MouseState mouse)
    {
        var map = _world.Map;
        var worldX = (mouse.X + _cameraPx.X) / _tileSize;
        var worldY = (mouse.Y + _cameraPx.Y) / _tileSize;
        var x = (int)MathF.Floor(worldX);
        var y = (int)MathF.Floor(worldY);

        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height)
        {
            _hoverTile = null;
            return;
        }

        _hoverTile = (x, y);
    }

    private void DrawAttackFocus(SpriteBatch spriteBatch, Vector2 origin, DepthStencilState? stencilState = null)
    {
        if (_px is null || _hoverTile is null)
            return;

        var (x, y) = _hoverTile.Value;
        var r = new Rectangle(
            (int)(origin.X + (x * _tileSize)),
            (int)(origin.Y + (y * _tileSize)),
            (int)_tileSize,
            (int)_tileSize);

        const int border = 2;
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_px, new Rectangle(r.X, r.Y, r.Width, border), Color.Red);
        spriteBatch.Draw(_px, new Rectangle(r.X, r.Bottom - border, r.Width, border), Color.Red);
        spriteBatch.Draw(_px, new Rectangle(r.X, r.Y, border, r.Height), Color.Red);
        spriteBatch.Draw(_px, new Rectangle(r.Right - border, r.Y, border, r.Height), Color.Red);
        spriteBatch.End();
    }

    private int GetPlayerLayer()
    {
        return _sessionController.PlayerLayer;
    }

    private void DrawLayerDebugView(SpriteBatch spriteBatch, Vector2 origin, int layerDepth)
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var clampedLayer = Math.Clamp(layerDepth, 0, maxLayer);

        if (!session.GeneratedLayers[clampedLayer])
            session.GenerateLayer(clampedLayer);

        var map = session.LevelMaps[clampedLayer];
        if (map is null)
            return;

        var isMapLayer = session.IsMapLayer(clampedLayer);
        var layerVariant = session.GetLayerTileVariant(clampedLayer);
        var floorTex = isMapLayer
            ? (_tileVariants[layerVariant] ?? _floorTex ?? _wallTex)
            : (_brokenRockStages[3] ?? _wallTex ?? _floorTex);
        var wallTex = _wallTex ?? _floorTex;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var solid = map.Sample(x, y) > 0f;
            var tex = solid ? wallTex : floorTex;
            if (!solid && session.TileLayer.TryGetTile(x, y, clampedLayer, out var overrideTile) && overrideTile.ObjectType == "BrokenRock")
                tex = _brokenRockStages[3] ?? wallTex;
            if (tex is null)
                continue;

            var r = new Rectangle(
                (int)(origin.X + (x * _tileSize)),
                (int)(origin.Y + (y * _tileSize)),
                (int)_tileSize,
                (int)_tileSize);

            spriteBatch.Draw(tex, r, Color.White);
        }
        spriteBatch.End();
    }

    private List<string> GetDebugLayerInfo()
    {
        var session = _sessionController.Session;
        var maxLayer = session.TotalLayers - 1;
        var currentLayer = _debugViewLayer >= 0 ? _debugViewLayer : GetPlayerLayer();
        var layerVariant = session.GetLayerTileVariant(currentLayer);
        var variantName = session.GetLayerTileVariantName(currentLayer);
        var map = session.LevelMaps[currentLayer];
        var tileCount = map is null ? 0 : map.Width * map.Height;
        var layerType = session.IsMapLayer(currentLayer) ? "Map" : "Rock";

        return new List<string>
        {
            $"View Layer: {currentLayer}/{maxLayer}",
            $"Type: {layerType}",
            $"Texture: {variantName} (#{layerVariant})",
            $"Tiles: {tileCount}"
        };
    }
}
