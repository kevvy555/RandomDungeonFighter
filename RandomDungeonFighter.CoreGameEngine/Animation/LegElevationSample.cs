namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// A lightweight sample of a single leg's elevation angle, used by
/// <see cref="IGroundContactProvider"/> to determine plant state without
/// taking a dependency on rendering types.
/// </summary>
/// <param name="SideIndex">
/// The side index of the upper leg (0 = left in the conventional body layout,
/// 1 = right; follows the same even/odd parity used across the animation system).
/// </param>
/// <param name="ElevationRadians">
/// The effective pitch of the upper leg in radians (same convention as
/// <see cref="LegForeshorteningStrategy"/>: 0 = at rest, ±π/2 = horizontal).
/// </param>
public readonly record struct LegElevationSample(int SideIndex, float ElevationRadians);
