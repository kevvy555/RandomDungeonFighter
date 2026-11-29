using Godot;

namespace RandomDungeonFighter.POC.Godot;

// Deliberately static visual discovery: no dependency on the simulation.
public partial class BodyDamage : Control
{
    private static readonly Color Bg = new("#141719");
    private static readonly Color Panel = new("#202529");
    private static readonly Color Line = new("#41484b");
    private static readonly Color Ink = new("#e9e3d5");
    private static readonly Color Muted = new("#aab2b0");
    private static readonly Color Gold = new("#d9ba7e");
    private static readonly Color Green = new("#8ab59a");
    private static readonly Color Amber = new("#e5ac68");
    private static readonly Color Red = new("#e1817c");

    public override void _Ready()
    {
        var background = new ColorRect { Color = Bg, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin = new MarginContainer();
        AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 24);
        var root = Stack(14);
        margin.AddChild(root);
        BuildHeader(root);
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 14);
        root.AddChild(columns);
        BuildParts(Card(columns, 325));
        BuildAnatomy(Card(columns, 460, true));
        BuildDetails(Card(columns, 350));
        root.AddChild(Text("UI DISCOVERY  /  STATIC EXAMPLE DATA  /  GODOT .NET", 13, Muted));
    }

    private static void BuildHeader(VBoxContainer root)
    {
        var header = new HBoxContainer();
        root.AddChild(header);
        var identity = Stack(4);
        identity.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(identity);
        identity.AddChild(Text("RANDOM DUNGEON FIGHTER  /  CHARACTER", 14, Gold));
        identity.AddChild(Text("Body & injuries", 34, Ink));
        identity.AddChild(Text("Human warrior   •   Level 8   •   Anatomy overview", 17, Muted));
        var status = Stack(6);
        status.CustomMinimumSize = new Vector2(300, 0);
        header.AddChild(status);
        status.AddChild(Text("BLOOD VOLUME    4.2 / 5.6 L", 16, Ink));
        status.AddChild(Bar(75, Red));
        status.AddChild(Text("Active bleeding  •  0.018 L/s", 15, Amber));
    }

    private static void BuildParts(VBoxContainer parent)
    {
        parent.AddChild(Text("Body parts", 24, Ink));
        parent.AddChild(Text("External anatomy  /  condition", 14, Muted));
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        parent.AddChild(scroll);
        var list = Stack(6);
        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(list);
        foreach (var part in new (string Name, string State, Color Tone, bool Selected)[] {
            ("Head", "Scratch ×1", Amber, false),
            ("Torso", "Deep wound ×1", Red, false),
            ("Right shoulder", "Healthy", Green, false),
            ("Right upper arm", "Healthy", Green, false),
            ("Right forearm", "Healthy", Green, false),
            ("Right hand", "Healthy", Green, false),
            ("Left shoulder", "Healthy", Green, false),
            ("Left upper arm", "Cut ×1", Amber, false),
            ("Left forearm", "Deep wound ×1", Red, true),
            ("Left hand", "Healthy", Green, false),
            ("Right thigh", "Healthy", Green, false),
            ("Right lower leg", "Bruise ×1", Amber, false),
            ("Right foot", "Healthy", Green, false),
            ("Left thigh", "Healthy", Green, false),
            ("Left lower leg", "Healthy", Green, false),
            ("Left foot", "Healthy", Green, false)
        })
        {
            var row = new PanelContainer();
            row.AddThemeStyleboxOverride("panel", Surface(part.Selected ? new Color("#34302a") : new Color("#262c30"), part.Selected ? Gold : Line, 8));
            list.AddChild(row);
            var content = new HBoxContainer();
            row.AddChild(content);
            var name = Text(part.Name, 15, Ink);
            name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            content.AddChild(name);
            content.AddChild(Text(part.State, 13, part.Tone));
        }
    }

    private static void BuildAnatomy(VBoxContainer parent)
    {
        parent.AddChild(Text("Anatomy", 24, Ink));
        parent.AddChild(Text("Front view  •  character left is on your right", 14, Muted));
        var tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        tabs.AddThemeStyleboxOverride("panel", Surface(new Color("#181d20"), Line, 12));
        tabs.AddThemeStyleboxOverride("tab_selected", Surface(Panel, Gold, 10));
        tabs.AddThemeStyleboxOverride("tab_unselected", Surface(Bg, Line, 10));
        parent.AddChild(tabs);
        AddDiagram(tabs, "External", "res://art/body.svg");
        AddDiagram(tabs, "Organs", "res://art/organs.svg");
        var legend = new HBoxContainer();
        legend.AddThemeConstantOverride("separation", 18);
        parent.AddChild(legend);
        legend.AddChild(Text("● Healthy", 14, Green));
        legend.AddChild(Text("● Minor wound", 14, Amber));
        legend.AddChild(Text("● Deep wound", 14, Red));
        legend.AddChild(Text("◇ Selected", 14, Gold));
    }

    private static void AddDiagram(TabContainer tabs, string title, string path)
    {
        var page = new VBoxContainer { Name = title };
        tabs.AddChild(page);
        var diagram = new TextureRect {
            Texture = GD.Load<Texture2D>(path),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore
        };
        page.AddChild(diagram);
    }

    private static void BuildDetails(VBoxContainer parent)
    {
        parent.AddChild(Text("Selected body part", 24, Ink));
        parent.AddChild(Text("LEFT FOREARM", 15, Gold));
        parent.AddChild(Text("Deep wound", 28, Red));
        parent.AddChild(Text("Active bleeding • 1 wound", 15, Amber));
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        parent.AddChild(scroll);
        var details = Stack(9);
        details.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(details);
        Rule(details);
        details.AddChild(Text("Wound breakdown", 18, Ink));
        Detail(details, "Scratches", "0");
        Detail(details, "Cuts", "0");
        Detail(details, "Deep wounds", "1", Red);
        Detail(details, "Bruises", "0");
        Detail(details, "Severed", "No");
        Rule(details);
        details.AddChild(Text("Tissue layers", 18, Ink));
        Detail(details, "Skin", "Damaged", Red);
        Detail(details, "Flesh", "Damaged", Red);
        Detail(details, "Bone", "Intact", Green);
        Rule(details);
        details.AddChild(Text("Internal organs", 18, Ink));
        Organ(details, "Brain", 100);
        Organ(details, "Heart", 100);
        Organ(details, "Left lung", 72);
        Organ(details, "Right lung", 100);
        Organ(details, "Liver", 100);
        details.AddChild(Text("Illustrative injuries, not live simulation.", 13, Muted));
    }

    private static void Organ(VBoxContainer parent, string name, int percent)
    {
        Detail(parent, name, $"{percent}%", percent < 100 ? Amber : Green);
        parent.AddChild(Bar(percent, percent < 100 ? Amber : Green));
    }

    private static void Detail(VBoxContainer parent, string name, string value, Color? tone = null)
    {
        var row = new HBoxContainer();
        parent.AddChild(row);
        var label = Text(name, 15, Muted);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        row.AddChild(Text(value, 15, tone ?? Ink));
    }

    private static void Rule(VBoxContainer parent) => parent.AddChild(new HSeparator());

    private static VBoxContainer Stack(int separation)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", separation);
        return box;
    }

    private static VBoxContainer Card(HBoxContainer parent, int width, bool expand = false)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        if (expand) panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        panel.AddThemeStyleboxOverride("panel", Surface(Panel, Line, 16));
        parent.AddChild(panel);
        var content = Stack(9);
        panel.AddChild(content);
        return content;
    }

    private static Label Text(string value, int size, Color color)
    {
        var label = new Label { Text = value };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static ProgressBar Bar(int value, Color color)
    {
        var bar = new ProgressBar { MaxValue = 100, Value = value, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 9) };
        bar.AddThemeStyleboxOverride("background", Surface(Bg, Bg, 0));
        bar.AddThemeStyleboxOverride("fill", Surface(color, color, 0));
        return bar;
    }

    private static StyleBoxFlat Surface(Color color, Color border, int padding)
    {
        var style = new StyleBoxFlat { BgColor = color, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(6);
        style.ContentMarginLeft = padding;
        style.ContentMarginRight = padding;
        style.ContentMarginTop = padding;
        style.ContentMarginBottom = padding;
        return style;
    }
}
