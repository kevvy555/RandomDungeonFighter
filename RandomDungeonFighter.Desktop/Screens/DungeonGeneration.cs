using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.Desktop.Input;
using RandomDungeonFighter.Desktop.UI;
using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class DungeonGeneration : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action<DungeonSessionConfig> _onComplete;
    private readonly Action _onCancel;
    private readonly ControlDrawer _controlDrawer = new();
    private readonly MouseManager _mouse = new();
    private readonly DesktopInputActionSource _input = new();
    private readonly DungeonGenerationController _controller = new();
    private EntityId _characterId;

    // UI state
    private Rectangle _startGameButtonRect;
    private Rectangle _backButtonRect;

    // Slider interaction
    private int _draggedSliderIndex = -1;

    // Checkbox bounds for click detection
    private Rectangle _circlesCheckbox;
    private Rectangle _squaresCheckbox;
    private Rectangle _rectanglesCheckbox;
    private Rectangle _polygonsCheckbox;

    public DungeonGeneration(SpriteFont? font, EntityId characterId, Action<DungeonSessionConfig> onComplete, Action onCancel)
    {
        _font = font;
        _characterId = characterId;
        _onComplete = onComplete;
        _onCancel = onCancel;
    }

    public void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();

        _input.Update();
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
                _controller.EnableCircles = !_controller.EnableCircles;
            if (_squaresCheckbox.Contains(mouse.Position))
                _controller.EnableSquares = !_controller.EnableSquares;
            if (_rectanglesCheckbox.Contains(mouse.Position))
                _controller.EnableRectangles = !_controller.EnableRectangles;
            if (_polygonsCheckbox.Contains(mouse.Position))
                _controller.EnablePolygons = !_controller.EnablePolygons;

            if (_startGameButtonRect.Contains(mouse.Position))
            {
                StartGame();
            }

            if (_backButtonRect.Contains(mouse.Position))
            {
                _onCancel();
            }
        }

        if (_input.WasPressed(InputAction.MenuDown))
            _controller.MoveSettingIndex(1);

        if (_input.WasPressed(InputAction.MenuUp))
            _controller.MoveSettingIndex(-1);

        var shift = _input.IsModifierHeld(InputModifier.Shift);
        var increment = shift ? 10 : 1;

        if (_input.WasPressed(InputAction.MenuLeft) || _input.WasPressed(InputAction.MenuRight))
        {
            var delta = _input.WasPressed(InputAction.MenuRight) ? increment : -increment;
            _controller.AdjustSelectedSetting(delta);
        }

        if (_input.WasPressed(InputAction.Cancel))
        {
            _onCancel();
        }
    }

    private void StartGame()
    {
        var config = _controller.StartSession(_characterId, Environment.TickCount);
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

        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Room Count", _controller.RoomCount, _controller.MinRoomCount, _controller.MaxRoomCount, new Vector2(20, y), 0, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetRoomCount(_controlDrawer.GetSliderValue(_font, mouse, "Room Count", _controller.RoomCount, _controller.MinRoomCount, _controller.MaxRoomCount, new Vector2(20, y), _draggedSliderIndex, 0));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min Room Size", _controller.MinRoomSize, _controller.MinRoomSizeMin, _controller.MinRoomSizeMax, new Vector2(20, y), 1, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMinRoomSize(_controlDrawer.GetSliderValue(_font, mouse, "Min Room Size", _controller.MinRoomSize, _controller.MinRoomSizeMin, _controller.MinRoomSizeMax, new Vector2(20, y), _draggedSliderIndex, 1));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max Room Size", _controller.MaxRoomSize, _controller.MaxRoomSizeMin, _controller.MaxRoomSizeMax, new Vector2(20, y), 2, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxRoomSize(_controlDrawer.GetSliderValue(_font, mouse, "Max Room Size", _controller.MaxRoomSize, _controller.MaxRoomSizeMin, _controller.MaxRoomSizeMax, new Vector2(20, y), _draggedSliderIndex, 2));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min Passage", _controller.MinPassageWidth, _controller.MinPassageWidthMin, _controller.MinPassageWidthMax, new Vector2(20, y), 3, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMinPassageWidth(_controlDrawer.GetSliderValue(_font, mouse, "Min Passage", _controller.MinPassageWidth, _controller.MinPassageWidthMin, _controller.MinPassageWidthMax, new Vector2(20, y), _draggedSliderIndex, 3));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max Passage", _controller.MaxPassageWidth, _controller.MaxPassageWidthMin, _controller.MaxPassageWidthMax, new Vector2(20, y), 4, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxPassageWidth(_controlDrawer.GetSliderValue(_font, mouse, "Max Passage", _controller.MaxPassageWidth, _controller.MaxPassageWidthMin, _controller.MaxPassageWidthMax, new Vector2(20, y), _draggedSliderIndex, 4));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min Levels", _controller.MinLevelCount, _controller.MinLevelCountMin, _controller.MinLevelCountMax, new Vector2(20, y), 5, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMinLevelCount(_controlDrawer.GetSliderValue(_font, mouse, "Min Levels", _controller.MinLevelCount, _controller.MinLevelCountMin, _controller.MinLevelCountMax, new Vector2(20, y), _draggedSliderIndex, 5));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max Levels", _controller.MaxLevelCount, _controller.MaxLevelCountMin, _controller.MaxLevelCountMax, new Vector2(20, y), 6, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxLevelCount(_controlDrawer.GetSliderValue(_font, mouse, "Max Levels", _controller.MaxLevelCount, _controller.MaxLevelCountMin, _controller.MaxLevelCountMax, new Vector2(20, y), _draggedSliderIndex, 6));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min D.Width", _controller.MinDungeonWidth, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), 7, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMinDungeonWidth(_controlDrawer.GetSliderValue(_font, mouse, "Min D.Width", _controller.MinDungeonWidth, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), _draggedSliderIndex, 7));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max D.Width", _controller.MaxDungeonWidth, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), 8, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxDungeonWidth(_controlDrawer.GetSliderValue(_font, mouse, "Max D.Width", _controller.MaxDungeonWidth, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), _draggedSliderIndex, 8));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min D.Length", _controller.MinDungeonLength, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), 9, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMinDungeonLength(_controlDrawer.GetSliderValue(_font, mouse, "Min D.Length", _controller.MinDungeonLength, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), _draggedSliderIndex, 9));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max D.Length", _controller.MaxDungeonLength, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), 10, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxDungeonLength(_controlDrawer.GetSliderValue(_font, mouse, "Max D.Length", _controller.MaxDungeonLength, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), _draggedSliderIndex, 10));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Min D.Height", _controller.MinDungeonHeight, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), 11, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMinDungeonHeight(_controlDrawer.GetSliderValue(_font, mouse, "Min D.Height", _controller.MinDungeonHeight, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), _draggedSliderIndex, 11));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max D.Height", _controller.MaxDungeonHeight, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), 12, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxDungeonHeight(_controlDrawer.GetSliderValue(_font, mouse, "Max D.Height", _controller.MaxDungeonHeight, _controller.ExtentMin, _controller.ExtentMax, new Vector2(20, y), _draggedSliderIndex, 12));
        y += 48;
        _controlDrawer.DrawSlider(spriteBatch, _font, mouse, "Max Segments", _controller.MaxDungeonSegments, _controller.MaxSegmentsMin, _controller.TotalPossibleSegments, new Vector2(20, y), 13, _controller.SettingIndex, ref _draggedSliderIndex);
        _controller.SetMaxDungeonSegments(_controlDrawer.GetSliderValue(_font, mouse, "Max Segments", _controller.MaxDungeonSegments, _controller.MaxSegmentsMin, _controller.TotalPossibleSegments, new Vector2(20, y), _draggedSliderIndex, 13));
        y += 60;
        _controlDrawer.DrawLabel(spriteBatch, _font, "Room Types", new Vector2(20, y));
        y += 28;
        _circlesCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Circles", _controller.EnableCircles);
        y += 28;
        _squaresCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Squares", _controller.EnableSquares);
        y += 28;
        _rectanglesCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Rectangles", _controller.EnableRectangles);
        y += 28;
        _polygonsCheckbox = _controlDrawer.DrawCheckbox(spriteBatch, _font, new Vector2(20, y), "Polygons", _controller.EnablePolygons);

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
