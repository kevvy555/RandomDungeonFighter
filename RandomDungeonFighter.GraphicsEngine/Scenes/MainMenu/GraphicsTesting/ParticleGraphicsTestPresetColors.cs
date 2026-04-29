using Microsoft.Xna.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>Ten ASCII-labelled preset colours for particle start/finish picks.</summary>
public static class ParticleGraphicsTestPresetColors
{
    public const int Count = 10;

    /// <summary>Names match UI buttons (ASCII only).</summary>
    public static readonly string[] Names =
    {
        "Red",
        "Green",
        "Blue",
        "Yellow",
        "Magenta",
        "Cyan",
        "Orange",
        "Purple",
        "Black",
        "Gray"
    };

    /// <summary>RGBA presets aligned with <see cref="Names"/>.</summary>
    public static Color Get(int index)
    {
        if ((uint)index >= Count) return Color.White;
        return Colors[index];
    }

    /// <summary>Exposed for unit tests.</summary>
    internal static readonly Color[] Colors =
    {
        new(220, 30, 30, 255),
        new(40, 180, 60, 255),
        new(50, 90, 220, 255),
        new(230, 220, 50, 255),
        new(200, 60, 200, 255),
        new(50, 200, 210, 255),
        new(230, 130, 40, 255),
        new(140, 70, 200, 255),
        new(20, 20, 20, 255),
        new(160, 160, 170, 255)
    };
}
