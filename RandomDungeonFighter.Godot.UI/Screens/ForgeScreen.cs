using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Migrates the actual baseline Forge layout and navigation.
/// The original ForgeScene has no fabrication operation; do not invent one.</summary>
public static class ForgeScreen
{
    public static Control Create(GameFlowController flow)
    {
        var root = new MarginContainer();
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            root.AddThemeConstantOverride("margin_" + side, 24);
        var layout = GameControls.Stack(16);
        root.AddChild(layout);
        layout.AddChild(GameControls.Text("CRAFTING WORKSHOP", 14, GameTheme.Gold));
        layout.AddChild(GameControls.Text("Forge", 32));

        var columns = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        layout.AddChild(columns);
        for (var index = 0; index < 3; index++)
        {
            var panel = new PanelContainer
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsStretchRatio = index == 1 ? 2 : 1
            };
            columns.AddChild(panel);
            if (index != 1) continue;
            var center = new CenterContainer();
            panel.AddChild(center);
            var message = GameControls.Stack();
            center.AddChild(message);
            var heading = GameControls.Text("Forge workshop", 20, GameTheme.Gold);
            heading.HorizontalAlignment = HorizontalAlignment.Center;
            message.AddChild(heading);
            var detail = GameControls.Text("Forging is not implemented in the original game.", 14, GameTheme.Muted);
            detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            detail.CustomMinimumSize = new Vector2(160, 0);
            detail.HorizontalAlignment = HorizontalAlignment.Center;
            message.AddChild(detail);
        }

        var back = GameControls.ActionButton("Back to Workshop", flow.BackFromForge);
        back.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        layout.AddChild(back);
        return root;
    }
}
