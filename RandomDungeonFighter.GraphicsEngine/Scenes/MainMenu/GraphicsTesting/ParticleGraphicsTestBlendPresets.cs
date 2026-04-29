using Microsoft.Xna.Framework.Graphics;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>Named blend modes for <see cref="Nez.Particles.ParticleEmitterConfig"/>.</summary>
public static class ParticleGraphicsTestBlendPresets
{
    public const int Count = 4;

    public static readonly string[] Names =
    {
        "Alpha",
        "Additive",
        "Multiply",
        "Opaque"
    };

    public static void Apply(int index, out Blend src, out Blend dst)
    {
        switch (index)
        {
            case 1:
                src = Blend.SourceAlpha;
                dst = Blend.One;
                break;
            case 2:
                src = Blend.DestinationColor;
                dst = Blend.Zero;
                break;
            case 3:
                src = Blend.One;
                dst = Blend.Zero;
                break;
            default:
                src = Blend.SourceAlpha;
                dst = Blend.InverseSourceAlpha;
                break;
        }
    }

    public static int FindIndex(Blend src, Blend dst)
    {
        for (var i = 0; i < Count; i++)
        {
            Apply(i, out var s, out var d);
            if (s == src && d == dst) return i;
        }

        return 0;
    }
}
