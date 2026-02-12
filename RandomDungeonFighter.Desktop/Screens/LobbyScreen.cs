using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.Api;
using System;
using System.Threading.Tasks;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Core.Dungeon;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class LobbyScreen : IScreen
{
    private readonly DesktopApiClient _api;
    private readonly SpriteFont? _font;
    private readonly Action _startDungeon;

    private string _status = "Loading characters...";
    private Task? _loadTask;

    private CharactersDocument? _chars;
    private int _selectedIndex;

    private KeyboardState _prevKeyboard;
    private MouseState _prevMouse;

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
    private enum SettingMode { CharacterSelect, DungeonSettings }
    private SettingMode _mode = SettingMode.CharacterSelect;
    private int _settingIndex = 0; // Which setting is currently selected
    
    // Slider interaction
    private int _draggedSliderIndex = -1; // -1 means no slider is being dragged
    private Texture2D? _px;
    
    // Checkbox bounds for click detection
    private Rectangle _circlesCheckbox;
    private Rectangle _squaresCheckbox;
    private Rectangle _rectanglesCheckbox;
    private Rectangle _polygonsCheckbox;

    public LobbyScreen(DesktopApiClient api, SpriteFont? font, Action startDungeon)
    {
        _api = api;
        _font = font;
        _startDungeon = startDungeon;

        StartLoad();
    }

    private void StartLoad()
    {
        _loadTask = Task.Run(async () =>
        {
            try
            {
                _chars = await _api.CharacterStore.GetAsync();
                _selectedIndex = 0;
                _status = _chars.Characters.Count == 0
                    ? "No characters found. Create one in the Blazor UI for now."
                    : "Select a character and press Enter to start.";
            }
            catch (Exception ex)
            {
                _status = $"API error: {ex.Message}";
            }
        });
    }

    public void Update(GameTime gameTime)
    {
        var k = Keyboard.GetState();
        var mouse = Mouse.GetState();

        if (WasPressed(k, Keys.R))
        {
            _status = "Retrying...";
            _chars = null;
            StartLoad();
        }

        if (_mode == SettingMode.CharacterSelect)
        {
            if (_chars is not null && _chars.Characters.Count > 0)
            {
                if (WasPressed(k, Keys.Down))
                    _selectedIndex = Math.Min(_selectedIndex + 1, _chars.Characters.Count - 1);

                if (WasPressed(k, Keys.Up))
                    _selectedIndex = Math.Max(_selectedIndex - 1, 0);

                if (WasPressed(k, Keys.Enter))
                {
                    _mode = SettingMode.DungeonSettings;
                    _settingIndex = 0;
                }
            }
        }
        else // DungeonSettings mode
        {
            // Handle mouse slider interaction
            if (mouse.LeftButton == ButtonState.Released)
            {
                _draggedSliderIndex = -1;
            }

            // Handle checkbox clicks in Update (before _prevMouse is updated)
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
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
            }

            if (WasPressed(k, Keys.Down))
                _settingIndex = Math.Min(_settingIndex + 1, 6); // 7 settings total (5 room + 2 passage)

            if (WasPressed(k, Keys.Up))
                _settingIndex = Math.Max(_settingIndex - 1, 0);

            var shift = k.IsKeyDown(Keys.LeftShift) || k.IsKeyDown(Keys.RightShift);
            var increment = shift ? 10 : 1;

            if (WasPressed(k, Keys.Left) || WasPressed(k, Keys.Right))
            {
                var delta = WasPressed(k, Keys.Right) ? increment : -increment;
                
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

            if (WasPressed(k, Keys.Enter))
            {
                var selected = _chars!.Characters[_selectedIndex];
                DungeonSessionStore.StartNew(
                    selected.Id,
                    new DungeonSessionConfig(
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
                        MaxPassageWidth: _maxPassageWidth));

                _startDungeon();
            }

            if (WasPressed(k, Keys.Escape))
            {
                _mode = SettingMode.CharacterSelect;
            }
        }

        _prevKeyboard = k;
        _prevMouse = mouse;
    }

    private bool WasPressed(KeyboardState current, Keys key)
        => current.IsKeyDown(key) && !_prevKeyboard.IsKeyDown(key);

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        EnsurePixel(spriteBatch.GraphicsDevice);
        var mouse = Mouse.GetState();

        spriteBatch.Begin();

        if (_mode == SettingMode.CharacterSelect)
        {
            spriteBatch.DrawString(_font, "Game Lobby - Character Selection", new Vector2(20, 20), Color.White);
            spriteBatch.DrawString(_font, _status, new Vector2(20, 52), Color.LightGray);

            spriteBatch.DrawString(_font, "Controls: Up/Down select, Enter continue, R retry", new Vector2(20, 84), Color.Gray);

            var y = 130f;
            if (_chars is null)
            {
                spriteBatch.DrawString(_font, "Loading...", new Vector2(20, y), Color.White);
            }
            else if (_chars.Characters.Count == 0)
            {
                spriteBatch.DrawString(_font, "(empty)", new Vector2(20, y), Color.White);
            }
            else
            {
                for (var i = 0; i < _chars.Characters.Count; i++)
                {
                    var c = _chars.Characters[i];
                    var isSelected = i == _selectedIndex;
                    var prefix = isSelected ? "> " : "  ";
                    var color = isSelected ? Color.Yellow : Color.White;
                    spriteBatch.DrawString(_font, $"{prefix}{c.Name}", new Vector2(20, y), color);
                    y += 26;
                }
            }
        }
        else // DungeonSettings mode
        {
            spriteBatch.DrawString(_font, "Dungeon Generation Settings", new Vector2(20, 20), Color.White);
            spriteBatch.DrawString(_font, "Controls: Click/drag sliders, Up/Down/Left/Right keys, Enter start, Esc back", new Vector2(20, 52), Color.Gray);

            var y = 100f;
            var sliderX = 250f;
            var sliderWidth = 300f;
            
            // Map Width
            DrawSlider(spriteBatch, mouse, 0, "Map Width", _mapWidth, 16, 512, sliderX, y, sliderWidth);
            y += 50;
            
            // Map Height
            DrawSlider(spriteBatch, mouse, 1, "Map Height", _mapHeight, 16, 512, sliderX, y, sliderWidth);
            y += 50;
            
            // Room Count
            DrawSlider(spriteBatch, mouse, 2, "Room Count", _roomCount, 5, 100, sliderX, y, sliderWidth);
            y += 50;
            
            // Min Room Size
            DrawSlider(spriteBatch, mouse, 3, "Min Room Size", _minRoomSize, 4, _maxRoomSize - 2, sliderX, y, sliderWidth);
            y += 50;
            
            // Max Room Size
            DrawSlider(spriteBatch, mouse, 4, "Max Room Size", _maxRoomSize, _minRoomSize + 2, 60, sliderX, y, sliderWidth);
            y += 50;

            // Room Type Toggles
            y += 10;
            spriteBatch.DrawString(_font, "Room Types:", new Vector2(20, y), Color.White);
            y += 30;
            
            _circlesCheckbox = DrawCheckbox(spriteBatch, mouse, "Circles", _enableCircles, 40, y);
            y += 30;
            _squaresCheckbox = DrawCheckbox(spriteBatch, mouse, "Squares", _enableSquares, 40, y);
            y += 30;
            _rectanglesCheckbox = DrawCheckbox(spriteBatch, mouse, "Rectangles", _enableRectangles, 40, y);
            y += 30;
            _polygonsCheckbox = DrawCheckbox(spriteBatch, mouse, "Polygons", _enablePolygons, 40, y);
            y += 30;

            // Passage Settings
            y += 10;
            spriteBatch.DrawString(_font, "Passage Settings:", new Vector2(20, y), Color.White);
            y += 30;
            DrawSlider(spriteBatch, mouse, 5, "Min Passage Width", _minPassageWidth, 1, _maxPassageWidth - 1, sliderX, y, sliderWidth);
            y += 50;
            DrawSlider(spriteBatch, mouse, 6, "Max Passage Width", _maxPassageWidth, _minPassageWidth + 1, 20, sliderX, y, sliderWidth);
            y += 50;

            y += 10;
            spriteBatch.DrawString(_font, "Note: More rooms = smaller individual room sizes", new Vector2(20, y), Color.Gray);
        }

        spriteBatch.End();
    }

    private void EnsurePixel(GraphicsDevice device)
    {
        if (_px is not null)
            return;

        _px = new Texture2D(device, 1, 1);
        _px.SetData(new[] { Color.White });
    }

    private void DrawSlider(SpriteBatch spriteBatch, MouseState mouse, int sliderIndex, string label, int currentValue, int minValue, int maxValue, float sliderX, float y, float sliderWidth)
    {
        if (_px is null || _font is null)
            return;

        var labelColor = _settingIndex == sliderIndex ? Color.Yellow : Color.White;
        spriteBatch.DrawString(_font, label, new Vector2(20, y), labelColor);

        var sliderHeight = 10f;
        var sliderY = y + 5;

        // Slider track background
        var trackRect = new Rectangle((int)sliderX, (int)sliderY, (int)sliderWidth, (int)sliderHeight);
        spriteBatch.Draw(_px, trackRect, new Color(60, 60, 70));

        // Calculate handle position
        var range = maxValue - minValue;
        var normalizedValue = (float)(currentValue - minValue) / range;
        var handleX = sliderX + (normalizedValue * sliderWidth);
        var handleWidth = 8f;
        var handleHeight = 20f;
        var handleY = sliderY - 5;

        var handleRect = new Rectangle((int)(handleX - handleWidth / 2), (int)handleY, (int)handleWidth, (int)handleHeight);

        // Check for mouse interaction
        var isHovered = handleRect.Contains(mouse.Position) || (_draggedSliderIndex == sliderIndex);
        
        if (mouse.LeftButton == ButtonState.Pressed)
        {
            // Start dragging if clicked on handle
            if (_prevMouse.LeftButton == ButtonState.Released && handleRect.Contains(mouse.Position))
            {
                _draggedSliderIndex = sliderIndex;
                _settingIndex = sliderIndex;
            }
            // Continue dragging or click anywhere on the track
            else if (_draggedSliderIndex == sliderIndex || trackRect.Contains(mouse.Position))
            {
                _draggedSliderIndex = sliderIndex;
                _settingIndex = sliderIndex;
                
                // Calculate new value from mouse position
                var relativeX = Math.Clamp(mouse.X - sliderX, 0, sliderWidth);
                var newNormalizedValue = relativeX / sliderWidth;
                var newValue = (int)(minValue + (newNormalizedValue * range));
                newValue = Math.Clamp(newValue, minValue, maxValue);

                // Update the appropriate setting
                switch (sliderIndex)
                {
                    case 0: _mapWidth = newValue; break;
                    case 1: _mapHeight = newValue; break;
                    case 2: _roomCount = newValue; break;
                    case 3: 
                        _minRoomSize = Math.Min(newValue, _maxRoomSize - 2);
                        break;
                    case 4: 
                        _maxRoomSize = Math.Max(newValue, _minRoomSize + 2);
                        break;
                    case 5: 
                        _minPassageWidth = Math.Min(newValue, _maxPassageWidth);
                        break;
                    case 6:
                        _maxPassageWidth = Math.Max(newValue, _minPassageWidth);
                        break;
                }
            }
        }

        // Draw filled portion of track
        var filledWidth = normalizedValue * sliderWidth;
        if (filledWidth > 0)
        {
            var filledRect = new Rectangle((int)sliderX, (int)sliderY, (int)filledWidth, (int)sliderHeight);
            spriteBatch.Draw(_px, filledRect, new Color(100, 150, 200));
        }

        // Draw handle
        var handleColor = isHovered ? Color.Yellow : Color.White;
        spriteBatch.Draw(_px, handleRect, handleColor);

        // Draw border around handle
        DrawRectBorder(spriteBatch, handleRect, Color.Black, 1);

        // Draw value text
        var valueText = $"{currentValue}";
        var valueSize = _font.MeasureString(valueText);
        spriteBatch.DrawString(_font, valueText, new Vector2(sliderX + sliderWidth + 10, y), labelColor);
    }

    private Rectangle DrawCheckbox(SpriteBatch spriteBatch, MouseState mouse, string label, bool isChecked, float x, float y)
    {
        if (_px is null || _font is null)
            return Rectangle.Empty;

        var labelColor = Color.White;
        spriteBatch.DrawString(_font, label, new Vector2(x, y), labelColor);

        var boxSize = 20f;
        var boxX = x + 200;
        var boxY = y - 2;

        var checkboxRect = new Rectangle((int)boxX, (int)boxY, (int)boxSize, (int)boxSize);
        var isHovered = checkboxRect.Contains(mouse.Position);

        // Draw the checkbox background
        var checkboxColor = isHovered ? new Color(80, 80, 90) : new Color(60, 60, 70);
        spriteBatch.Draw(_px, checkboxRect, checkboxColor);

        // Draw border
        DrawRectBorder(spriteBatch, checkboxRect, isHovered ? Color.Yellow : Color.Gray, 2);

        // Draw the checkmark if enabled
        if (isChecked)
        {
            var checkSize = (int)(boxSize * 0.6f);
            var checkX = (int)(boxX + (boxSize - checkSize) / 2);
            var checkY = (int)(boxY + (boxSize - checkSize) / 2);
            spriteBatch.Draw(_px, new Rectangle(checkX, checkY, checkSize, checkSize), Color.LimeGreen);
        }

        return checkboxRect;
    }

    private void DrawRectBorder(SpriteBatch spriteBatch, Rectangle rect, Color color, int thickness)
    {
        if (_px is null)
            return;

        // Top
        spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        // Bottom
        spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        // Left
        spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        // Right
        spriteBatch.Draw(_px, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }
}
