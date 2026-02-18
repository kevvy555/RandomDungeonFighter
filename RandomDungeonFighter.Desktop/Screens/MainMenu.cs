using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.UI;
using RandomDungeonFighter.Desktop.Input;
using System;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class MainMenu : IScreen
{
    private readonly SpriteFont? _font;
    private readonly Action _startSinglePlayer;
    private readonly Action _startMultiplayer;
    private readonly Action _createSelectCharacter;
    private readonly Action _openCrafting;
    private readonly Action _quit;
    private readonly ControlDrawer _controlDrawer = new();

    private Texture2D? _backgroundTexture;
    private MouseState _prevMouse;
    private Rectangle _singleButtonRect;
    private Rectangle _multiButtonRect;
    private Rectangle _characterButtonRect;
    private Rectangle _craftingButtonRect;
    private Rectangle _quitButtonRect;

    public MainMenu(SpriteFont? font, Action startSinglePlayer, Action startMultiplayer, Action createSelectCharacter, Action openCrafting, Action quit)
    {
        _font = font;
        _startSinglePlayer = startSinglePlayer;
        _startMultiplayer = startMultiplayer;
        _createSelectCharacter = createSelectCharacter;
        _openCrafting = openCrafting;
        _quit = quit;
    }

    public void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();

        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_singleButtonRect.Contains(mouse.Position))
                _startSinglePlayer();
            else if (_multiButtonRect.Contains(mouse.Position))
                _startMultiplayer();
            else if (_characterButtonRect.Contains(mouse.Position))
                _createSelectCharacter();
            else if (_craftingButtonRect.Contains(mouse.Position))
                _openCrafting();
            else if (_quitButtonRect.Contains(mouse.Position))
                _quit();
        }

        _prevMouse = mouse;
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        EnsureBackground();

        var viewport = spriteBatch.GraphicsDevice.Viewport;
        var centerX = viewport.Width * 0.5f;
        var centerY = viewport.Height * 0.5f;

        var singleText = "Single Player";
        var multiText = "Multiplayer";
        var characterText = "Create/Select Character";
        var craftingText = "Crafting Workshop";
        var quitText = "Quit";

        var singleSize = _font.MeasureString(singleText);
        var multiSize = _font.MeasureString(multiText);
        var characterSize = _font.MeasureString(characterText);
        var craftingSize = _font.MeasureString(craftingText);
        var quitSize = _font.MeasureString(quitText);

        var buttonPadding = new Vector2(20, 12);
        var buttonSpacing = 20f;

        var singleButtonSize = singleSize + (buttonPadding * 2);
        var multiButtonSize = multiSize + (buttonPadding * 2);
        var characterButtonSize = characterSize + (buttonPadding * 2);
        var craftingButtonSize = craftingSize + (buttonPadding * 2);
        var quitButtonSize = quitSize + (buttonPadding * 2);

        var totalHeight = singleButtonSize.Y + buttonSpacing + multiButtonSize.Y + buttonSpacing + 
                         characterButtonSize.Y + buttonSpacing + craftingButtonSize.Y + buttonSpacing + quitButtonSize.Y;
        var topY = centerY - (totalHeight * 0.5f);

        _singleButtonRect = new Rectangle(
            (int)(centerX - (singleButtonSize.X * 0.5f)),
            (int)topY,
            (int)singleButtonSize.X,
            (int)singleButtonSize.Y);

        _multiButtonRect = new Rectangle(
            (int)(centerX - (multiButtonSize.X * 0.5f)),
            (int)(topY + singleButtonSize.Y + buttonSpacing),
            (int)multiButtonSize.X,
            (int)multiButtonSize.Y);

        _characterButtonRect = new Rectangle(
            (int)(centerX - (characterButtonSize.X * 0.5f)),
            (int)(topY + singleButtonSize.Y + buttonSpacing + multiButtonSize.Y + buttonSpacing),
            (int)characterButtonSize.X,
            (int)characterButtonSize.Y);

        _craftingButtonRect = new Rectangle(
            (int)(centerX - (craftingButtonSize.X * 0.5f)),
            (int)(topY + singleButtonSize.Y + buttonSpacing + multiButtonSize.Y + buttonSpacing + characterButtonSize.Y + buttonSpacing),
            (int)craftingButtonSize.X,
            (int)craftingButtonSize.Y);

        _quitButtonRect = new Rectangle(
            (int)(centerX - (quitButtonSize.X * 0.5f)),
            (int)(topY + singleButtonSize.Y + buttonSpacing + multiButtonSize.Y + buttonSpacing + 
                 characterButtonSize.Y + buttonSpacing + craftingButtonSize.Y + buttonSpacing),
            (int)quitButtonSize.X,
            (int)quitButtonSize.Y);

        var mouse = Mouse.GetState();
        spriteBatch.Begin();
        
        if (_backgroundTexture is not null)
        {
            spriteBatch.Draw(_backgroundTexture, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.White);
        }
        
        _controlDrawer.DrawButton(spriteBatch, _font, _singleButtonRect, singleText, mouse);
        _controlDrawer.DrawButton(spriteBatch, _font, _multiButtonRect, multiText, mouse);
        _controlDrawer.DrawButton(spriteBatch, _font, _characterButtonRect, characterText, mouse);
        _controlDrawer.DrawButton(spriteBatch, _font, _craftingButtonRect, craftingText, mouse);
        _controlDrawer.DrawButton(spriteBatch, _font, _quitButtonRect, quitText, mouse);
        spriteBatch.End();
    }

    private void EnsureBackground()
    {
        if (_backgroundTexture is not null)
            return;

        _backgroundTexture = ContentCache.TryGet<Texture2D>("images/main-menu-bg");
    }
}
