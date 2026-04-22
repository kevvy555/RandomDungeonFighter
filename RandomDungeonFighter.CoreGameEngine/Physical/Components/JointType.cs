namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Describes how a body part connects to its parent in the skeleton.
/// Stub for future limb detachment and physics simulation.
/// </summary>
public enum JointType
{
    None,
    Fixed,
    Hinge,
    BallSocket
}
