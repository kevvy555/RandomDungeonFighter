using Godot;

namespace RandomDungeonFighter.Godot.UI.Controls;

/// <summary>Small native control factories shared by screens. Values and actions remain owned by callers.</summary>
public static class GameControls
{
    public static Label Text(string value, int size = 16, Color? color = null)
    {
        var label = new Label { Text = value };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? GameTheme.Ink);
        return label;
    }

    public static VBoxContainer Stack(int separation = 10)
    {
        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", separation);
        return stack;
    }

    public static VBoxContainer Card(Container parent)
    {
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        parent.AddChild(panel);
        var content = Stack();
        panel.AddChild(content);
        return content;
    }

    public static Button ActionButton(string text, Action action, string tooltip = "")
    {
        ArgumentNullException.ThrowIfNull(action);
        var button = new Button
        {
            Text = text, TooltipText = tooltip, FocusMode = Control.FocusModeEnum.All,
            CustomMinimumSize = new Vector2(0, 40)
        };
        button.Pressed += () => action();
        return button;
    }

    public static ProgressBar StatusBar(Color tone)
    {
        var bar = new ProgressBar
        {
            MaxValue = 100, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 12),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        bar.AddThemeStyleboxOverride("fill", GameTheme.Surface(tone, tone, 0));
        return bar;
    }

    public static ScrollContainer Scroll(Control content)
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(content);
        return scroll;
    }
}
