using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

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

        var textSize = font.MeasureString(text);
        var barPos = new Vector2(position.X + textSize.X + 16, position.Y + 6);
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

    public int GetSliderValue(SpriteFont? font, MouseState mouse, string label, int currentValue, int min, int max, Vector2 position, int draggedSliderIndex, int selectedIndex)
    {
        if (draggedSliderIndex != selectedIndex)
            return currentValue;

        var text = $"> {label}: {currentValue}";
        var textSize = font?.MeasureString(text) ?? Vector2.Zero;
        var barPos = new Vector2(position.X + textSize.X + 16, position.Y + 6);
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

    public List<Rectangle> DrawListBox(SpriteBatch spriteBatch, SpriteFont? font, List<string> items, int selectedIndex, Vector2 position, int itemHeight = 24)
    {
        var itemRects = new List<Rectangle>();
        
        if (font is null || items.Count == 0)
            return itemRects;

        var currentY = position.Y;

        for (var i = 0; i < items.Count; i++)
        {
            var itemText = $"> {items[i]}";
            var textSize = font.MeasureString(itemText);
            var itemRect = new Rectangle((int)position.X - 5, (int)currentY, (int)textSize.X + 10, itemHeight);
            itemRects.Add(itemRect);

            // Highlight selected item
            var color = i == selectedIndex ? Color.Yellow : Color.White;
            spriteBatch.DrawString(font, itemText, new Vector2(position.X, currentY), color);

            currentY += itemHeight;
        }

        return itemRects;
    }

    public Rectangle DrawTextEdit(SpriteBatch spriteBatch, SpriteFont? font, TextEdit textEdit, Vector2 position, int width, int height, MouseState mouse)
    {
        if (font is null)
            return Rectangle.Empty;

        EnsurePixel(spriteBatch.GraphicsDevice);

        var rect = new Rectangle((int)position.X, (int)position.Y, width, height);
        var isHovered = rect.Contains(mouse.Position);
        var isFocused = textEdit.IsFocused;

        // Draw background
        if (_px is not null)
        {
            var bgColor = isFocused ? new Color(60, 60, 80) : new Color(40, 40, 60);
            spriteBatch.Draw(_px, rect, bgColor);

            // Draw border
            var borderColor = isFocused ? Color.Yellow : (isHovered ? Color.Gray : new Color(30, 30, 40));
            var borderThickness = isFocused ? 2 : 1;

            // Top
            spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Y, rect.Width, borderThickness), borderColor);
            // Bottom
            spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Bottom - borderThickness, rect.Width, borderThickness), borderColor);
            // Left
            spriteBatch.Draw(_px, new Rectangle(rect.X, rect.Y, borderThickness, rect.Height), borderColor);
            // Right
            spriteBatch.Draw(_px, new Rectangle(rect.Right - borderThickness, rect.Y, borderThickness, rect.Height), borderColor);
        }

        // Draw text
        var textPos = position + new Vector2(8, (height - font.LineSpacing) * 0.5f);
        spriteBatch.DrawString(font, textEdit.Text, textPos, Color.White);

        // Draw cursor if focused and visible
        if (textEdit.IsCursorVisible)
        {
            var cursorText = textEdit.Text.Substring(0, textEdit.CursorPosition);
            var cursorOffset = font.MeasureString(cursorText).X;
            var cursorX = textPos.X + cursorOffset;
            var cursorY = textPos.Y;
            var cursorHeight = font.LineSpacing;

            if (_px is not null)
                spriteBatch.Draw(_px, new Rectangle((int)cursorX, (int)cursorY, 2, (int)cursorHeight), Color.Yellow);
        }

        return rect;
    }

    public Rectangle DrawDropDown(SpriteBatch spriteBatch, SpriteFont? font, DropDown dropDown, Vector2 position, int width, int itemHeight = 24, MouseState? mouse = null)
    {
        if (font is null)
            return Rectangle.Empty;

        EnsurePixel(spriteBatch.GraphicsDevice);

        mouse ??= Mouse.GetState();
        var mouseState = mouse.Value;
        var buttonRect = new Rectangle((int)position.X, (int)position.Y, width, itemHeight);
        var isHovered = buttonRect.Contains(mouseState.Position);

        // Draw main button (collapsed view)
        if (_px is not null)
        {
            var bgColor = isHovered ? new Color(60, 60, 80) : new Color(40, 40, 60);
            spriteBatch.Draw(_px, buttonRect, bgColor);

            // Draw border
            var borderColor = isHovered ? Color.Yellow : Color.Gray;
            spriteBatch.Draw(_px, new Rectangle(buttonRect.X, buttonRect.Y, buttonRect.Width, 2), borderColor);
            spriteBatch.Draw(_px, new Rectangle(buttonRect.X, buttonRect.Bottom - 2, buttonRect.Width, 2), borderColor);
            spriteBatch.Draw(_px, new Rectangle(buttonRect.X, buttonRect.Y, 2, buttonRect.Height), borderColor);
            spriteBatch.Draw(_px, new Rectangle(buttonRect.Right - 2, buttonRect.Y, 2, buttonRect.Height), borderColor);

            // Draw dropdown arrow
            var arrowX = buttonRect.Right - itemHeight + 4;
            var arrowY = buttonRect.Y + 8;
            var arrowSize = itemHeight - 16;
            
            // Draw down arrow if collapsed, up arrow if expanded
            if (dropDown.IsExpanded)
            {
                // Up arrow: draw triangle pointing up
                spriteBatch.Draw(_px, new Rectangle((int)arrowX + arrowSize / 2 - 1, (int)arrowY, 2, arrowSize), Color.White);
                spriteBatch.Draw(_px, new Rectangle((int)arrowX, (int)arrowY + arrowSize - 2, arrowSize + 2, 2), Color.White);
            }
            else
            {
                // Down arrow
                spriteBatch.Draw(_px, new Rectangle((int)arrowX + arrowSize / 2 - 1, (int)arrowY, 2, arrowSize), Color.White);
                spriteBatch.Draw(_px, new Rectangle((int)arrowX, (int)arrowY, arrowSize + 2, 2), Color.White);
            }
        }

        // Draw selected item text
        var selectedText = dropDown.SelectedItem;
        spriteBatch.DrawString(font, selectedText, position + new Vector2(8, (itemHeight - font.LineSpacing) * 0.5f), Color.White);

        // Draw expanded list
        dropDown.ItemRects.Clear();

        if (dropDown.IsExpanded && dropDown.Items.Count > 0)
        {
            var listStartY = position.Y + itemHeight + 2;
            
            for (var i = 0; i < dropDown.Items.Count; i++)
            {
                var itemRect = new Rectangle((int)position.X, (int)(listStartY + (i * itemHeight)), width, itemHeight);
                dropDown.ItemRects.Add(itemRect);

                // Draw item background
                var isSelected = i == dropDown.SelectedIndex;
                var isItemHovered = itemRect.Contains(mouseState.Position);
                
                if (_px is not null)
                {
                    var itemBgColor = isSelected ? Color.Yellow : (isItemHovered ? new Color(80, 80, 100) : new Color(50, 50, 70));
                    spriteBatch.Draw(_px, itemRect, itemBgColor);

                    // Draw border
                    spriteBatch.Draw(_px, new Rectangle(itemRect.X, itemRect.Y, itemRect.Width, 1), new Color(60, 60, 80));
                }

                // Draw item text
                var textColor = isSelected ? Color.Black : Color.White;
                spriteBatch.DrawString(font, dropDown.Items[i], 
                    new Vector2(itemRect.X + 8, itemRect.Y + (itemHeight - font.LineSpacing) * 0.5f), textColor);
            }
        }

        return buttonRect;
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

    public void HandleTextInput(TextEdit textEdit, Keys key, KeyboardState currentKeyboard)
    {
        if (!textEdit.IsFocused)
            return;

        // Handle special keys
        if (key == Keys.Back)
            textEdit.Backspace();
        else if (key == Keys.Delete)
            textEdit.Delete();
        else if (key == Keys.Left)
            textEdit.MoveCursorLeft();
        else if (key == Keys.Right)
            textEdit.MoveCursorRight();
        else if (key == Keys.Home)
            textEdit.MoveCursorHome();
        else if (key == Keys.End)
            textEdit.MoveCursorEnd();
        // Handle printable characters
        else if (IsPrintableKey(key))
        {
            var character = KeyToCharacter(key, currentKeyboard.IsKeyDown(Keys.LeftShift) || currentKeyboard.IsKeyDown(Keys.RightShift));
            if (character != '\0')
                textEdit.InsertCharacter(character);
        }
    }

    private bool IsPrintableKey(Keys key)
    {
        return (key >= Keys.A && key <= Keys.Z) ||
               (key >= Keys.D0 && key <= Keys.D9) ||
               (key >= Keys.NumPad0 && key <= Keys.NumPad9) ||
               key == Keys.Space ||
               key == Keys.OemMinus ||
               key == Keys.OemPlus ||
               key == Keys.OemPeriod ||
               key == Keys.OemComma ||
               key == Keys.OemQuestion ||
               key == Keys.OemSemicolon ||
               key == Keys.OemQuotes ||
               key == Keys.OemOpenBrackets ||
               key == Keys.OemCloseBrackets;
    }

    private char KeyToCharacter(Keys key, bool isShift)
    {
        // Letters
        if (key >= Keys.A && key <= Keys.Z)
            return isShift ? (char)key : char.ToLower((char)key);

        // Number row
        if (key >= Keys.D0 && key <= Keys.D9)
        {
            if (isShift)
            {
                return key switch
                {
                    Keys.D1 => '!',
                    Keys.D2 => '@',
                    Keys.D3 => '#',
                    Keys.D4 => '$',
                    Keys.D5 => '%',
                    Keys.D6 => '^',
                    Keys.D7 => '&',
                    Keys.D8 => '*',
                    Keys.D9 => '(',
                    Keys.D0 => ')',
                    _ => '\0'
                };
            }
            else
                return (char)('0' + (key - Keys.D0));
        }

        // Numpad
        if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
            return (char)('0' + (key - Keys.NumPad0));

        // Special characters
        return key switch
        {
            Keys.Space => ' ',
            Keys.OemMinus => isShift ? '_' : '-',
            Keys.OemPlus => isShift ? '+' : '=',
            Keys.OemPeriod => isShift ? '>' : '.',
            Keys.OemComma => isShift ? '<' : ',',
            Keys.OemQuestion => isShift ? '?' : '/',
            Keys.OemSemicolon => isShift ? ':' : ';',
            Keys.OemQuotes => isShift ? '"' : '\'',
            Keys.OemOpenBrackets => isShift ? '{' : '[',
            Keys.OemCloseBrackets => isShift ? '}' : ']',
            _ => '\0'
        };
    }

    private void EnsurePixel(GraphicsDevice device)
    {
        if (_px is not null)
            return;

        _px = new Texture2D(device, 1, 1);
        _px.SetData([Color.White]);
    }
}
