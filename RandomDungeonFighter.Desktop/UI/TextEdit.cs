using Microsoft.Xna.Framework;
using System;

namespace RandomDungeonFighter.Desktop.UI;

public class TextEdit
{
    private string _text = "";
    private int _cursorPosition = 0;
    private bool _isFocused = false;
    private float _cursorBlinkTime = 0f;
    private const float CursorBlinkInterval = 0.5f;
    private Rectangle _bounds = Rectangle.Empty;

    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            _cursorPosition = Math.Clamp(_cursorPosition, 0, _text.Length);
        }
    }

    public bool IsFocused
    {
        get => _isFocused;
        set => _isFocused = value;
    }

    public int CursorPosition
    {
        get => _cursorPosition;
        set => _cursorPosition = Math.Clamp(value, 0, _text.Length);
    }

    public Rectangle Bounds
    {
        get => _bounds;
        set => _bounds = value;
    }

    public void Focus()
    {
        _isFocused = true;
        _cursorBlinkTime = 0f;
    }

    public void Blur()
    {
        _isFocused = false;
    }

    public void InsertCharacter(char c)
    {
        if (!_isFocused)
            return;

        _text = _text.Insert(_cursorPosition, c.ToString());
        _cursorPosition++;
        _cursorBlinkTime = 0f;
    }

    public void Backspace()
    {
        if (!_isFocused || _cursorPosition <= 0)
            return;

        _text = _text.Remove(_cursorPosition - 1, 1);
        _cursorPosition--;
        _cursorBlinkTime = 0f;
    }

    public void Delete()
    {
        if (!_isFocused || _cursorPosition >= _text.Length)
            return;

        _text = _text.Remove(_cursorPosition, 1);
        _cursorBlinkTime = 0f;
    }

    public void MoveCursorLeft()
    {
        if (_isFocused)
            CursorPosition = Math.Max(_cursorPosition - 1, 0);
    }

    public void MoveCursorRight()
    {
        if (_isFocused)
            CursorPosition = Math.Min(_cursorPosition + 1, _text.Length);
    }

    public void MoveCursorHome()
    {
        if (_isFocused)
            _cursorPosition = 0;
    }

    public void MoveCursorEnd()
    {
        if (_isFocused)
            _cursorPosition = _text.Length;
    }

    public void ClearText()
    {
        _text = "";
        _cursorPosition = 0;
        _cursorBlinkTime = 0f;
    }

    public void Update(float deltaTime)
    {
        if (_isFocused)
        {
            _cursorBlinkTime += deltaTime;
            if (_cursorBlinkTime > CursorBlinkInterval * 2)
                _cursorBlinkTime = 0f;
        }
    }

    public bool IsCursorVisible => _isFocused && (_cursorBlinkTime < CursorBlinkInterval);
}
