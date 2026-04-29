using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>Creates a soft-circle alpha texture similar to blood pool blobs.</summary>
public static class ParticleGraphicsTestSoftCircle
{
    public const int DefaultSize = 64;

    public static Texture2D Create(GraphicsDevice device, int size = DefaultSize)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        var center = (size - 1) / 2f;
        var radius = center;
        const float feather = 10f;
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var dx = x - center;
            var dy = y - center;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            var alpha = Math.Clamp((int)((1f - Math.Clamp((dist - radius + feather) / feather, 0f, 1f)) * 255), 0, 255);
            data[y * size + x] = new Color(alpha, alpha, alpha, alpha);
        }

        tex.SetData(data);
        return tex;
    }
}
