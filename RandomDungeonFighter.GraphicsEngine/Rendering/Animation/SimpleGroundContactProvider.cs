using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

/// <summary>
/// 2-D dungeon implementation of <see cref="IGroundContactProvider"/>.
///
/// Plant state is determined from two inputs:
///   1. Whether the creature is currently airborne (jump state from game logic).
///   2. Whether each upper leg's elevation exceeds a threshold that indicates
///      the foot has lifted off the ground.
///
/// This is intentionally simple and state-based. A future 3-D implementation
/// can replace this with a raycast-based provider that measures the actual
/// distance between foot world positions and the terrain surface, using the
/// same <see cref="IGroundContactProvider"/> interface.
/// </summary>
public sealed class SimpleGroundContactProvider : IGroundContactProvider
{
    /// <summary>
    /// Elevation (radians) above which a leg is considered lifted.
    /// ~17 degrees — low enough that the walk cycle's ±15° peak stays planted.
    /// </summary>
    private const float LiftedElevationThreshold = 0.30f;

    private readonly Func<bool> _isAirborne;

    /// <param name="isAirborne">
    /// Returns true when the creature is not in contact with the ground
    /// (e.g. <c>GameSessionController.IsJumping</c>).
    /// </param>
    public SimpleGroundContactProvider(Func<bool> isAirborne)
    {
        _isAirborne = isAirborne;
    }

    /// <inheritdoc />
    public GroundContactInfo GetGroundContact(IReadOnlyList<LegElevationSample> legElevations)
    {
        if (_isAirborne())
            return GroundContactInfo.FullyAirborne;

        float leftElevation  = 0f;
        float rightElevation = 0f;

        foreach (var sample in legElevations)
        {
            if (sample.SideIndex % 2 == 0)
                leftElevation = sample.ElevationRadians;
            else
                rightElevation = sample.ElevationRadians;
        }

        var leftState  = MathF.Abs(leftElevation)  > LiftedElevationThreshold
            ? LegPlantState.Lifted : LegPlantState.Planted;
        var rightState = MathF.Abs(rightElevation) > LiftedElevationThreshold
            ? LegPlantState.Lifted : LegPlantState.Planted;

        return new GroundContactInfo(leftState, rightState);
    }
}
