using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Spatial;

/// <summary>
/// Defines the allowed uniform segment sizes (cube: width = height = depth in tiles).
/// Every segment in the universe uses the same size within a session (v4 req 3.1).
/// </summary>
public static class SegmentSize
{
    /// <summary>Allowed segment side lengths in tiles.</summary>
    public static readonly int[] AllowedSizes = [8, 16, 32, 64, 128, 256];

    /// <summary>Default segment size (index into <see cref="AllowedSizes"/>).</summary>
    public const int DefaultIndex = 3; // 64

    /// <summary>Default segment side length in tiles.</summary>
    public const int Default = 64;

    /// <summary>
    /// Returns the allowed size at the given index, clamped to valid bounds.
    /// </summary>
    public static int AtIndex(int index)
    {
        var clamped = Math.Clamp(index, 0, AllowedSizes.Length - 1);
        return AllowedSizes[clamped];
    }

    /// <summary>
    /// Returns the index of the given size in <see cref="AllowedSizes"/>, or <see cref="DefaultIndex"/> if not found.
    /// </summary>
    public static int IndexOf(int size)
    {
        var idx = Array.IndexOf(AllowedSizes, size);
        return idx >= 0 ? idx : DefaultIndex;
    }

    /// <summary>
    /// Returns true if the given size is one of the allowed values.
    /// </summary>
    public static bool IsValid(int size) => Array.IndexOf(AllowedSizes, size) >= 0;
}
