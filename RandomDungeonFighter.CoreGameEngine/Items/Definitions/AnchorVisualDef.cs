namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Pure UI metadata for anchor visualization & snapping.
    /// Gameplay must not depend on these values.
    /// </summary>
    public sealed record AnchorVisualDef(
        // Parent anchor position in the parent's local space
        double LocalX,
        double LocalY,

        // Suggested child rotation when snapped (relative to parent)
        double SnapRotationDeg = 0.0,

        // Snap radius in local units
        double SnapRadiusLocal = 0.25,

        // UI label
        string? Label = null,

        // Optional: a snap point on the CHILD (child local space) that should align to this anchor.
        // If null, the child's origin (0,0) is used.
        double? ChildLocalSnapX = null,
        double? ChildLocalSnapY = null,
        double LocalZ = 0.0,
        double? ChildLocalSnapZ = null
    );
}
