using System;
using Microsoft.Xna.Framework;
using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

/// <summary>
/// A slider with optional fine-adjustment step buttons on either side.
/// Clicking the left (-) button decrements the value by 1; clicking the right (+) button increments it by 1.
/// The fine-adjustment buttons can be shown or hidden via <see cref="ShowFineAdjust"/>.
/// </summary>
public sealed class FineSlider : Table
{
    public event Action<float> OnChanged;

    public float Value => _slider.Value;

    private bool _showFineAdjust;

    public bool ShowFineAdjust
    {
        get => _showFineAdjust;
        set
        {
            if (_showFineAdjust == value) return;
            _showFineAdjust = value;
            _minusButton.SetVisible(value);
            _plusButton.SetVisible(value);
            _minusCell.Width(value ? _buttonSize : 0f);
            _plusCell.Width(value ? _buttonSize : 0f);
            InvalidateHierarchy();
        }
    }

    private readonly Slider _slider;
    private readonly TextButton _minusButton;
    private readonly TextButton _plusButton;
    private readonly Cell _minusCell;
    private readonly Cell _plusCell;
    private readonly float _buttonSize;

    public FineSlider(float min, float max, SliderStyle sliderStyle, TextButtonStyle buttonStyle,
        bool showFineAdjust = true, float buttonWidth = 26f, float buttonHeight = 10f)
    {
        _showFineAdjust = showFineAdjust;
        _buttonSize = buttonWidth;

        // Build a compact style with PrimitiveDrawable backgrounds so the button has no
        // minimum height from a 9-slice drawable. Scale the font to fit the small height.
        var compactStyle = new TextButtonStyle
        {
            Font = buttonStyle?.Font,
            FontColor = buttonStyle?.FontColor ?? Color.White,
            FontScaleX = (buttonStyle?.FontScaleX ?? 1f) * 0.45f,
            FontScaleY = (buttonStyle?.FontScaleY ?? 1f) * 0.45f,
            Up = new PrimitiveDrawable(new Color(50, 50, 70)),
            Over = new PrimitiveDrawable(new Color(75, 75, 105)),
            Down = new PrimitiveDrawable(new Color(30, 30, 50)),
        };

        _minusButton = new TextButton("-", compactStyle);
        _minusButton.OnClicked += _ => Step(-1);
        _minusCell = Add(_minusButton).Width(buttonWidth).Height(buttonHeight);

        _slider = new Slider(min, max, 1f, false, sliderStyle);
        _slider.OnChanged += v => OnChanged?.Invoke(v);
        Add(_slider).SetExpandX().Fill().SetPadLeft(4).SetPadRight(4);

        _plusButton = new TextButton("+", compactStyle);
        _plusButton.OnClicked += _ => Step(1);
        _plusCell = Add(_plusButton).Width(buttonWidth).Height(buttonHeight);

        if (!showFineAdjust)
        {
            _minusButton.SetVisible(false);
            _plusButton.SetVisible(false);
            _minusCell.Width(0f);
            _plusCell.Width(0f);
        }
    }

    public FineSlider SetValue(float value)
    {
        _slider.SetValue(value);
        return this;
    }

    public FineSlider SetMinMax(float min, float max)
    {
        _slider.SetMinMax(min, max);
        return this;
    }

    private void Step(int delta)
    {
        var newVal = Math.Clamp(_slider.Value + delta, _slider.Min, _slider.Max);
        _slider.SetValue(newVal);
    }
}
