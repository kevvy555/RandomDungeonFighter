using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;

namespace RandomDungeonFighter.Godot.UI.World;

/// <summary>Native, non-interactive diagnostic panel; values are read from the canonical player view.</summary>
public sealed class WorldDebugOverlay
{
    public Label Root {get;}=new()
    {
        Name="WorldDiagnostics",MouseFilter=Control.MouseFilterEnum.Ignore,
        HorizontalAlignment=HorizontalAlignment.Left,
        Position=new Vector2(16,16),Visible=false
    };

    public WorldDebugOverlay()
    {
        Root.AddThemeColorOverride("font_color",Colors.White);
        Root.AddThemeColorOverride("font_outline_color",Colors.Black);
        Root.AddThemeConstantOverride("outline_size",5);
    }

    public void Update(PhysicalPlayerView view,int resident,float fov)
    {
        if(!Root.Visible)return;
        var p=view.Position;
        var velocity=view.SpaceVelocityTilesPerSecond;
        Root.Text=FormattableString.Invariant(
            $"{view.Context} | Segment {p.Segment}\nLocal ({p.Local.X:F2}, {p.Local.Y:F2}, {p.Local.Z:F2})\nHeading {view.FacingAngle:F2} | FOV {fov:F0}\nVelocity ({velocity.X:F2}, {velocity.Y:F2}, {velocity.Z:F2})\nResident volumes {resident}\nF12 diagnostics; U/J/N/K look; Y/G zoom; R reset");
    }
}
