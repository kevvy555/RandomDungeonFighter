using Godot;

namespace RandomDungeonFighter.Godot.UI.Controls;

/// <summary>Native production theme derived from the approved BodyDamage POC.</summary>
public static class GameTheme
{
    public static readonly Color Background = new("#141719");
    public static readonly Color Panel = new("#202529");
    public static readonly Color Line = new("#41484b");
    public static readonly Color Ink = new("#e9e3d5");
    public static readonly Color Muted = new("#aab2b0");
    public static readonly Color Gold = new("#d9ba7e");
    public static readonly Color Green = new("#8ab59a");
    public static readonly Color Amber = new("#e5ac68");
    public static readonly Color Red = new("#e1817c");
    private static readonly Color Raised = new("#262c30");
    private static readonly Color Selected = new("#34302a");

    public static Theme Create()
    {
        var theme = new Theme { DefaultFontSize = 16 };
        theme.SetColor("font_color", "Label", Ink);
        theme.SetColor("default_color", "RichTextLabel", Ink);
        theme.SetStylebox("panel", "PanelContainer", Surface(Panel, Line, 16));
        theme.SetStylebox("panel", "Panel", Surface(Panel, Line, 0));
        theme.SetStylebox("panel", "TooltipPanel", Surface(Panel, Gold, 8));
        theme.SetColor("font_color", "TooltipLabel", Ink);
        theme.SetStylebox("embedded_border", "Window", Surface(Panel, Line, 12));
        theme.SetStylebox("panel", "AcceptDialog", Surface(Panel, Line, 16));

        foreach (var type in new[] { "VBoxContainer", "HBoxContainer", "GridContainer" })
        {
            theme.SetConstant("separation", type, 10);
            if (type == "GridContainer")
            {
                theme.SetConstant("h_separation", type, 10);
                theme.SetConstant("v_separation", type, 8);
            }
        }

        foreach (var type in new[] { "Button", "OptionButton", "CheckButton", "CheckBox" })
        {
            theme.SetColor("font_color", type, Ink);
            theme.SetColor("font_hover_color", type, Ink);
            theme.SetColor("font_pressed_color", type, Gold);
            theme.SetColor("font_focus_color", type, Ink);
            theme.SetColor("font_disabled_color", type, Muted);
            theme.SetStylebox("normal", type, Surface(Raised, Line, 10));
            theme.SetStylebox("hover", type, Surface(Raised, Gold, 10));
            theme.SetStylebox("pressed", type, Surface(Selected, Gold, 10));
            theme.SetStylebox("disabled", type, Surface(Background, Line, 10));
            theme.SetStylebox("focus", type, Focus());
        }

        foreach (var type in new[] { "LineEdit", "TextEdit" })
        {
            theme.SetColor("font_color", type, Ink);
            theme.SetColor("font_placeholder_color", type, Muted);
            theme.SetColor("font_selected_color", type, Ink);
            theme.SetColor("selection_color", type, Selected);
            theme.SetColor("caret_color", type, Gold);
            theme.SetStylebox("normal", type, Surface(Background, Line, 8));
            theme.SetStylebox("read_only", type, Surface(Panel, Line, 8));
            theme.SetStylebox("focus", type, Focus());
        }

        foreach (var type in new[] { "TabContainer", "TabBar" })
        {
            theme.SetStylebox("tab_selected", type, Surface(Panel, Gold, 10));
            theme.SetStylebox("tab_unselected", type, Surface(Background, Line, 10));
            theme.SetStylebox("tab_hovered", type, Surface(Raised, Gold, 10));
            theme.SetStylebox("tab_disabled", type, Surface(Background, Line, 10));
            theme.SetColor("font_selected_color", type, Gold);
            theme.SetColor("font_unselected_color", type, Ink);
            theme.SetColor("font_hovered_color", type, Ink);
            theme.SetColor("font_disabled_color", type, Muted);
        }
        theme.SetStylebox("panel", "TabContainer", Surface(Background, Line, 12));

        foreach (var type in new[] { "Tree", "ItemList" })
        {
            theme.SetColor("font_color", type, Ink);
            theme.SetColor("font_selected_color", type, Ink);
            theme.SetStylebox("panel", type, Surface(Background, Line, 8));
            theme.SetStylebox("selected", type, Surface(Selected, Gold, 4));
            theme.SetStylebox("selected_focus", type, Surface(Selected, Gold, 4));
            theme.SetStylebox("focus", type, Focus());
        }
        theme.SetStylebox("background", "ProgressBar", Surface(Background, Line, 0));
        theme.SetStylebox("fill", "ProgressBar", Surface(Green, Green, 0));
        theme.SetColor("font_color", "ProgressBar", Ink);
        return theme;
    }

    public static StyleBoxFlat Surface(Color color, Color border, int padding)
    {
        var style = new StyleBoxFlat { BgColor = color, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(6);
        foreach (var side in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
            style.SetContentMargin(side, padding);
        return style;
    }

    private static StyleBoxFlat Focus()
    {
        var style = Surface(Background, Gold, 0);
        style.DrawCenter = false;
        style.SetBorderWidthAll(2);
        return style;
    }
}
