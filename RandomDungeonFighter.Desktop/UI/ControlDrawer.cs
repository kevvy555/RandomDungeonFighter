using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;

namespace RandomDungeonFighter.Desktop.UI;

public class ControlDrawer
{
    private Texture2D? _px;

    public void DrawButton(SpriteBatch spriteBatch, SpriteFont? font, Rectangle rect, string text, MouseState mouse)
    {
        if (font is null)
            return;

        EnsurePixel(spriteBatch.GraphicsDevice);

        var hovered = rect.Contains(mouse.Position);
        var bgColor = hovered ? new Color(60, 60, 80) : new Color(40, 40, 60);
        var borderColor = hovered ? Color.Yellow : Color.Gray;
        var textColor = hovered ? Color.Yellow : Color.White;

        if (_px is not null)
        {
            spriteBatch.Draw(_px, rect, bgColor);
            spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Y, rect.Width, 2), borderColor);
            spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), borderColor);
            spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Y, 2, rect.Height), borderColor);
            spriteBatch.Draw(_px, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), borderColor);
        }

        var textSize = font.MeasureString(text);
        var textPos = new Vector2(
            rect.X + (rect.Width - textSize.X) * 0.5f,
            rect.Y + (rect.Height - textSize.Y) * 0.5f);
        spriteBatch.DrawString(font, text, textPos, textColor);
    }

    public void DrawSlider(SpriteBatch spriteBatch, SpriteFont? font, MouseState mouse, string label, int currentValue, int min, int max, Vector2 position, int selectedIndex, int settingIndex, ref int draggedSliderIndex)
    {
        if (font is null)
            return;

        EnsurePixel(spriteBatch.GraphicsDevice);

        var text = $"> {label}: {currentValue}";
        var color = selectedIndex == settingIndex ? Color.Yellow : Color.LightGray;
        spriteBatch.DrawString(font, text, position, color);

        var barPos = position + new Vector2(0, 22);
        var barRect = new Rectangle((int)barPos.X, (int)barPos.Y, 240, 8);
        
        if (_px is not null)
        {
            spriteBatch.Draw(_px, barRect, new Color(50, 50, 60));

            var t = max == min ? 0f : (currentValue - min) / (float)(max - min);
            var handleX = barRect.X + (int)(t * barRect.Width) - 4;
            var handleRect = new Rectangle(handleX, barRect.Y - 4, 8, barRect.Height + 8);
            spriteBatch.Draw(_px, handleRect, new Color(180, 180, 200));
        }

        if (mouse.LeftButton == ButtonState.Pressed)
        {
            if (barRect.Contains(mouse.Position) || draggedSliderIndex == selectedIndex)
            {
                draggedSliderIndex = selectedIndex;
            }
        }
        else if (draggedSliderIndex == selectedIndex)
        {
            draggedSliderIndex = -1;
        }
    }

    public int GetSliderValue(MouseState mouse, int currentValue, int min, int max, Vector2 position, int draggedSliderIndex, int selectedIndex)
    {
        if (draggedSliderIndex != selectedIndex)
            return currentValue;

        var barPos = position + new Vector2(0, 22);
        var barRect = new Rectangle((int)barPos.X, (int)barPos.Y, 240, 8);

        if (mouse.LeftButton == ButtonState.Pressed)
        {
            var clampedX = Math.Clamp(mouse.X, barRect.X, barRect.Right);
            var newT = (clampedX - barRect.X) / (float)barRect.Width;
            return min + (int)MathF.Round(newT * (max - min));
        }

        return currentValue;
    }

    public Rectangle DrawCheckbox(SpriteBatch spriteBatch, SpriteFont? font, Vector2 position, string label, bool isChecked)
    {
        if (font is null)
            return Rectangle.Empty;

        EnsurePixel(spriteBatch.GraphicsDevice);

        var box = new Rectangle((int)position.X, (int)position.Y, 16, 16);
        if (_px is not null)
        {
            spriteBatch.Draw(_px, box, isChecked ? Color.LightGreen : new Color(50, 50, 60));
        }
        spriteBatch.DrawString(font, label, position + new Vector2(24, -2), Color.LightGray);
        return new Rectangle(box.X, box.Y, box.Width + 120, box.Height + 4);
    }

    public void DrawText(SpriteBatch spriteBatch, SpriteFont? font, string text, Vector2 position, Color color)
    {
        if (font is null)
            return;

        spriteBatch.DrawString(font, text, position, color);
    }

    public void DrawCenteredText(SpriteBatch spriteBatch, SpriteFont? font, string text, float centerX, float y, Color color)
    {
        if (font is null)
            return;

        var textSize = font.MeasureString(text);
        var x = centerX - (textSize.X * 0.5f);
        spriteBatch.DrawString(font, text, new Vector2(x, y), color);
    }

    public void DrawTitle(SpriteBatch spriteBatch, SpriteFont? font, string text, Vector2 position)
    {
        DrawText(spriteBatch, font, text, position, Color.Yellow);
    }

    public void DrawSubtitle(SpriteBatch spriteBatch, SpriteFont? font, string text, Vector2 position)
    {
        DrawText(spriteBatch, font, text, position, Color.LightGray);
    }

    public void DrawLabel(SpriteBatch spriteBatch, SpriteFont? font, string text, Vector2 position)
    {
        DrawText(spriteBatch, font, text, position, Color.White);
    }

    public void DrawSecondaryText(SpriteBatch spriteBatch, SpriteFont? font, string text, Vector2 position)
    {
        DrawText(spriteBatch, font, text, position, Color.Gray);
    }

    private void EnsurePixel(GraphicsDevice device)
    {
        if (_px is not null)
            return;

        _px = new Texture2D(device, 1, 1);
        _px.SetData([Color.White]);
    }
}
