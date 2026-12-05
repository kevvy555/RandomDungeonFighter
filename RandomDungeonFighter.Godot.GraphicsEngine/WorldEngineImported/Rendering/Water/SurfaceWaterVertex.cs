using System.Runtime.InteropServices;
using global::Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

/// <summary>
/// Water surface vertex: planar UVs in TexCoord0, shore fade in TexCoord1.x.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct SurfaceWaterVertex : IEquatable<SurfaceWaterVertex>
{
    public Vector3 Position;
    public Vector3 Normal;
    public Vector2 TextureCoordinate;
    public Vector2 ShoreFade;

    public SurfaceWaterVertex(Vector3 position, Vector3 normal, Vector2 textureCoordinate, float shoreFade)
    {
        Position = position;
        Normal = normal;
        TextureCoordinate = textureCoordinate;
        ShoreFade = new Vector2(shoreFade, 0f);
    }

    public bool Equals(SurfaceWaterVertex other) =>
        Position == other.Position
        && Normal == other.Normal
        && TextureCoordinate == other.TextureCoordinate
        && ShoreFade == other.ShoreFade;

    public override bool Equals(object? obj) => obj is SurfaceWaterVertex other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Position, Normal, TextureCoordinate, ShoreFade);
}
