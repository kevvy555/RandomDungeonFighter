namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Generates content for a segment. Selected based on the most specific
/// region containing the segment (v4 req 6.5).
/// </summary>
public interface ISegmentContentProvider
{
    /// <summary>
    /// Generates full content for the given segment.
    /// </summary>
    /// <param name="segment">The segment to populate.</param>
    /// <param name="borders">
    /// Optional border constraints from neighbouring segments for edge stitching (v4 req 18.2).
    /// Null when no neighbours have been generated yet.
    /// </param>
    /// <returns>The generated content to assign to the segment.</returns>
    ISegmentContent Generate(Segment segment, BorderConstraints? borders);
}
