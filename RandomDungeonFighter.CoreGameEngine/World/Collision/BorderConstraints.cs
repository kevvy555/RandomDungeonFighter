using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Collision;

/// <summary>
/// Carries edge data from neighbouring segments so that a content provider
/// can generate compatible border geometry (v4 req 18.1–18.3).
/// </summary>
public sealed class BorderConstraints
{
    /// <summary>Edge data keyed by direction (e.g. +X, -X, +Y, -Y, +Z, -Z).</summary>
    public Dictionary<BorderDirection, BorderEdge> Edges { get; } = [];
}

/// <summary>
/// Identifies which face of the segment the border is on.
/// </summary>
public enum BorderDirection
{
    PositiveX,
    NegativeX,
    PositiveY,
    NegativeY,
    PositiveZ,
    NegativeZ
}

/// <summary>
/// Holds the edge data from a single neighbouring segment face.
/// Content providers interpret this based on their terrain model.
/// </summary>
public sealed class BorderEdge
{
    /// <summary>
    /// Raw edge values — meaning is defined by the content provider.
    /// For a dungeon provider this might be a row of density values along the shared border.
    /// </summary>
    public float[] Values { get; }

    public BorderEdge(float[] values)
    {
        Values = values ?? throw new ArgumentNullException(nameof(values));
    }
}
