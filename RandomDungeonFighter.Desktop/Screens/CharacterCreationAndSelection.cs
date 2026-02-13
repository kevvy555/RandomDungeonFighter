using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.UI;
using System;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class CharacterCreationAndSelection : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action _onBack;
    private readonly ControlDrawer _controlDrawer = new();
    
    private Texture2D? _backgroundTexture;
    private MouseState _prevMouse;
    private Rectangle _backButtonRect;

    public CharacterCreationAndSelection(SpriteFont? font, Action onBack)
    {
        _font = font;
        _onBack = onBack;
    }

    public void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();

        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_backButtonRect.Contains(mouse.Position))
                _onBack();
        }

        var keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
            _onBack();

        _prevMouse = mouse;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        EnsureBackground();

        var viewport = spriteBatch.GraphicsDevice.Viewport;

        spriteBatch.Begin();

        if (_backgroundTexture is not null)
        {
            spriteBatch.Draw(_backgroundTexture, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.White);
        }

        // Draw title
        _controlDrawer.DrawTitle(spriteBatch, _font, "Character Creation and Selection", new Vector2(20, 20));

        // Draw back button (left side, bottom)
        var backText = "Back";
        var backSize = _font.MeasureString(backText);
        var padding = 12;
        var backButtonWidth = backSize.X + padding * 2;
        var backButtonHeight = backSize.Y + padding * 2;
        var backButtonX = 20;
        var backButtonY = viewport.Height - (int)backButtonHeight - 30;

        _backButtonRect = new Rectangle((int)backButtonX, (int)backButtonY, (int)backButtonWidth, (int)backButtonHeight);
        var mouse = Mouse.GetState();
        _controlDrawer.DrawButton(spriteBatch, _font, _backButtonRect, backText, mouse);

        spriteBatch.End();
    }

    private void EnsureBackground()
    {
        if (_backgroundTexture is not null)
            return;

        _backgroundTexture = ContentCache.TryGet<Texture2D>("images/MenuBackgrounds/CharacterCreation");
    }
}
