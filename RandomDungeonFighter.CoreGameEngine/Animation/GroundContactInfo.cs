namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Describes the ground-contact state of all legs on a creature at a point in time.
/// </summary>
/// <remarks>
/// The record handles the two-leg humanoid case directly via
/// <see cref="LeftLegState"/> / <see cref="RightLegState"/>.
/// Use <see cref="GetLegState"/> for code that must be independent of leg count.
/// Extend this record for multi-limb creatures (quadruped, spider) when required.
/// </remarks>
public sealed class GroundContactInfo
{
    /// <summary>Both legs planted; creature is standing normally.</summary>
    public static GroundContactInfo FullyGrounded { get; } =
        new(LegPlantState.Planted, LegPlantState.Planted);

    /// <summary>All legs airborne; creature is jumping or falling.</summary>
    public static GroundContactInfo FullyAirborne { get; } =
        new(LegPlantState.Airborne, LegPlantState.Airborne);

    /// <summary>Left leg state (sideIndex % 2 == 0).</summary>
    public LegPlantState LeftLegState { get; }

    /// <summary>Right leg state (sideIndex % 2 == 1).</summary>
    public LegPlantState RightLegState { get; }

    public GroundContactInfo(LegPlantState leftLegState, LegPlantState rightLegState)
    {
        LeftLegState = leftLegState;
        RightLegState = rightLegState;
    }

    /// <summary>
    /// True when all legs are <see cref="LegPlantState.Planted"/>.
    /// Used with rendering context to decide leg-contact behaviour; optional whole-body
    /// foot averaging is controlled separately in GraphicsEngine.
    /// </summary>
    public bool IsFullyGrounded =>
        LeftLegState == LegPlantState.Planted && RightLegState == LegPlantState.Planted;

    /// <summary>
    /// True when all legs are <see cref="LegPlantState.Airborne"/>.
    /// No leg pitch drives a body offset when this is true.
    /// </summary>
    public bool IsAirborne =>
        LeftLegState == LegPlantState.Airborne && RightLegState == LegPlantState.Airborne;

    /// <summary>Returns the plant state for a given side index (even = left, odd = right).</summary>
    public LegPlantState GetLegState(int sideIndex) =>
        sideIndex % 2 == 0 ? LeftLegState : RightLegState;
}
