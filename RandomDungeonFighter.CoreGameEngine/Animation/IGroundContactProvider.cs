using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Determines the current ground-contact state of a creature's legs.
/// </summary>
/// <remarks>
/// Implementations determine plant state from game logic (e.g. jump state,
/// animation cycle) or physics (e.g. raycasts from foot positions to ground).
///
/// The 2-D dungeon implementation (<c>SimpleGroundContactProvider</c>) uses
/// <see cref="LegElevationSample"/> values and the game's jump state.
/// A future 3-D implementation can swap in a raycast-based provider behind
/// the same interface with no changes to the strategy pipeline.
/// </remarks>
public interface IGroundContactProvider
{
    /// <summary>
    /// Returns the current ground-contact state given the current upper-leg elevations.
    /// </summary>
    /// <param name="legElevations">
    /// One sample per upper leg, containing its <see cref="LegElevationSample.SideIndex"/>
    /// and current <see cref="LegElevationSample.ElevationRadians"/>.
    /// Pass an empty list for creatures without legs.
    /// </param>
    GroundContactInfo GetGroundContact(IReadOnlyList<LegElevationSample> legElevations);
}
