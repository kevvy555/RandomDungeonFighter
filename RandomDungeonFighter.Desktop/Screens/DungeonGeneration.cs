using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Desktop.UI;
using RandomDungeonFighter.Desktop.Input;
using System;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class DungeonGeneration : IScreen
{
    private readonly SpriteFont? _font;
    private readonly CharacterService _characterService;
    private readonly Action<DungeonSessionConfig> _onComplete;
    private readonly Action _onCancel;
    private readonly ControlDrawer _controlDrawer = new();
    private readonly KeyboardManager _keyboard = new();
    private readonly MouseManager _mouse = new();
    private Guid _characterId;

    // Dungeon generation settings
    private int _mapWidth = 128;
    private int _mapHeight = 128;
    private int _roomCount = 20;
    private int _minRoomSize = 8;   // Diameter (full width)
    private int _maxRoomSize = 24;  // Diameter (full width)

    // Room type toggles
    private bool _enableCircles = true;
    private bool _enableSquares = true;
    private bool _enableRectangles = true;
    private bool _enablePolygons = true;
    
    // Passage settings
    private int _minPassageWidth = 2;
    private int _maxPassageWidth = 6;

    // UI state
    private int _settingIndex = 0; // Which setting is currently selected
    private Rectangle _startGameButtonRect;
    private Rectangle _backButtonRect;

    // Slider interaction
    private int _draggedSliderIndex = -1;
    
    // Checkbox bounds for click detection
    private Rectangle _circlesCheckbox;
    private Rectangle _squaresCheckbox;
    private Rectangle _rectanglesCheckbox;
    private Rectangle _polygonsCheckbox;

    public DungeonGeneration(SpriteFont? font, CharacterService characterService, Guid characterId, Action<DungeonSessionConfig> onComplete, Action onCancel)
    {
        _font = font;
        _characterService = characterService;
        _characterId = characterId;
        _onComplete = onComplete;
        _onCancel = onCancel;
    }

    public void Update(GameTime gameTime)
    {
        var k = Keyboard.GetState();
        var mouse = Mouse.GetState();

        _keyboard.Update(k);
        _mouse.Update(mouse);

        // Handle mouse slider interaction
        if (!_mouse.IsPressed(mouse))
        {
            _draggedSliderIndex = -1;
        }

        // Handle checkbox clicks
        if (_mouse.WasClicked(mouse))
        {
            // Check which checkbox was clicked using bounds set during Draw
            if (_circlesCheckbox.Contains(mouse.Position))
                _enableCircles = !_enableCircles;
            if (_squaresCheckbox.Contains(mouse.Position))
                _enableSquares = !_enableSquares;
            if (_rectanglesCheckbox.Contains(mouse.Position))
                _enableRectangles = !_enableRectangles;
            if (_polygonsCheckbox.Contains(mouse.Position))
                _enablePolygons = !_enablePolygons;

            if (_startGameButtonRect.Contains(mouse.Position))
            {
                StartGame();
            }

            if (_backButtonRect.Contains(mouse.Position))
            {
                _onCancel();
            }
        }

        if (_keyboard.WasPressed(k, Keys.Down))
            _settingIndex = Math.Min(_settingIndex + 1, 6); // 7 settings total (5 room + 2 passage)

        if (_keyboard.WasPressed(k, Keys.Up))
            _settingIndex = Math.Max(_settingIndex - 1, 0);

        var shift = k.IsKeyDown(Keys.LeftShift) || k.IsKeyDown(Keys.RightShift);
        var increment = shift ? 10 : 1;

        if (_keyboard.WasPressed(k, Keys.Left) || _keyboard.WasPressed(k, Keys.Right))
        {
            var delta = _keyboard.WasPressed(k, Keys.Right) ? increment : -increment;
            
            switch (_settingIndex)
            {
                case 0: // Map Width
                    _mapWidth = Math.Clamp(_mapWidth + delta, 16, 512);
                    break;
                case 1: // Map Height
                    _mapHeight = Math.Clamp(_mapHeight + delta, 16, 512);
                    break;
                case 2: // Room Count
                    _roomCount = Math.Clamp(_roomCount + delta, 5, 100);
                    break;
                case 3: // Min Room Size (diameter)
                    _minRoomSize = Math.Clamp(_minRoomSize + delta, 4, _maxRoomSize - 2);
                    break;
                case 4: // Max Room Size (diameter)
                    _maxRoomSize = Math.Clamp(_maxRoomSize + delta, _minRoomSize + 2, 60);
                    break;
                case 5: // Min Passage Width
                    _minPassageWidth = Math.Clamp(_minPassageWidth + delta, 1, _maxPassageWidth - 1);
                    break;
                case 6: // Max Passage Width
                    _maxPassageWidth = Math.Clamp(_maxPassageWidth + delta, _minPassageWidth + 1, 20);
                    break;
            }
        }

        if (_keyboard.WasPressed(k, Keys.Escape))
        {
            _onCancel();
        }
    }

    private void StartGame()
    {
        var config = new DungeonSessionConfig(
            Width: _mapWidth,
            Height: _mapHeight,
            Seed: Environment.TickCount,
            PlayerSpeedTilesPerSecond: 6f,
            RoomCount: _roomCount,
            MinRoomSize: _minRoomSize,
            MaxRoomSize: _maxRoomSize,
            EnableCircles: _enableCircles,
            EnableSquares: _enableSquares,
            EnableRectangles: _enableRectangles,
            EnablePolygons: _enablePolygons,
            MinPassageWidth: _minPassageWidth,
            MaxPassageWidth: _maxPassageWidth);

        DungeonSessionStore.StartNew(_characterId, config);
        _onComplete(config);
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        var mouse = Mouse.GetState();

        spriteBatch.Begin();

        var viewport = spriteBatch.GraphicsDevice.Viewport;

        var y = 130f;
        // Draw title at top
        _controlDrawer.DrawTitle(spriteBatch, _font, "Dungeon Generation", new Vector2(20, 20));
        _controlDrawer.DrawSubtitle(spriteBatch, _font, "Configure your dungeon settings", new Vector2(20, 52));
        _controlDrawer.DrawSecondaryText(spriteBatch, _font, "Arrow keys to adjust, Shift for faster changes", new Vector2(20, 84));

        y = 130f;

        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Map Width", _mapWidth, 16, 512, new Vector2(20, y), 0, _settingIndex, ref _draggedSliderIndex);
        _mapWidth = _controlDrawer.GetSliderValue(mouse, _mapWidth, 16, 512, new Vector2(20, y), _draggedSliderIndex, 0);
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Map Height", _mapHeight, 16, 512, new Vector2(20, y), 1, _settingIndex, ref _draggedSliderIndex);
        _mapHeight = _controlDrawer.GetSliderValue(mouse, _mapHeight, 16, 512, new Vector2(20, y), _draggedSliderIndex, 1);
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Room Count", _roomCount, 5, 100, new Vector2(20, y), 2, _settingIndex, ref _draggedSliderIndex);
        _roomCount = _controlDrawer.GetSliderValue(mouse, _roomCount, 5, 100, new Vector2(20, y), _draggedSliderIndex, 2);
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min Room Size", _minRoomSize, 4, _maxRoomSize - 2, new Vector2(20, y), 3, _settingIndex, ref _draggedSliderIndex);
        _minRoomSize = _controlDrawer.GetSliderValue(mouse, _minRoomSize, 4, _maxRoomSize - 2, new Vector2(20, y), _draggedSliderIndex, 3);
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max Room Size", _maxRoomSize, _minRoomSize + 2, 60, new Vector2(20, y), 4, _settingIndex, ref _draggedSliderIndex);
        _maxRoomSize = _controlDrawer.GetSliderValue(mouse, _maxRoomSize, _minRoomSize + 2, 60, new Vector2(20, y), _draggedSliderIndex, 4);
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min Passage", _minPassageWidth, 1, _maxPassageWidth - 1, new Vector2(20, y), 5, _settingIndex, ref _draggedSliderIndex);
        _minPassageWidth = _controlDrawer.GetSliderValue(mouse, _minPassageWidth, 1, _maxPassageWidth - 1, new Vector2(20, y), _draggedSliderIndex, 5);
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max Passage", _maxPassageWidth, _minPassageWidth + 1, 20, new Vector2(20, y), 6, _settingIndex, ref _draggedSliderIndex);
        _maxPassageWidth = _controlDrawer.GetSliderValue(mouse, _maxPassageWidth, _minPassageWidth + 1, 20, new Vector2(20, y), _draggedSliderIndex, 6);

        y += 60;
        _controlDrawer.DrawLabel(spriteBatch, _font, "Room Types", new Vector2(20, y));
        y += 28;
        _circlesCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Circles", _enableCircles);
        y += 28;
        _squaresCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Squares", _enableSquares);
        y += 28;
        _rectanglesCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Rectangles", _enableRectangles);
        y += 28;
        _polygonsCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Polygons", _enablePolygons);

        // Draw Start Game button (center bottom)
        var buttonText = "Start Game";
        var textSize = _font.MeasureString(buttonText);
        var padding = 12;
        var buttonWidth = textSize.X + padding * 2;
        var buttonHeight = textSize.Y + padding * 2;
        var buttonX = (viewport.Width - buttonWidth) * 0.5f;
        var buttonY = viewport.Height - buttonHeight - 30;

        _startGameButtonRect = new Rectangle((int)buttonX, (int)buttonY, (int)buttonWidth, (int)buttonHeight);
        _controlDrawer.DrawButton(spriteBatch, _font, _startGameButtonRect, buttonText, mouse);

        // Draw Back button (left side, bottom)
        var backText = "Back";
        var backSize = _font.MeasureString(backText);
        var backButtonWidth = backSize.X + padding * 2;
        var backButtonHeight = backSize.Y + padding * 2;
        var backButtonX = 20;
        var backButtonY = viewport.Height - (int)backButtonHeight - 30;

        _backButtonRect = new Rectangle((int)backButtonX, (int)backButtonY, (int)backButtonWidth, (int)backButtonHeight);
        _controlDrawer.DrawButton(spriteBatch, _font, _backButtonRect, backText, mouse);

        spriteBatch.End();
    }
}
