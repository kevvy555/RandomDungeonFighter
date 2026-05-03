using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Spatial event wiring (v4 req 15.2)
    // -----------------------------------------------------------------------

    private void SubscribeSpatialEvents()
    {
        var spatial = _sessionController.Spatial;
        if (spatial is null)
            return;

        spatial.Events.SegmentStateChanged += OnSegmentStateChanged;
        spatial.Events.EntitySegmentChanged += OnEntitySegmentChanged;
        spatial.Events.RegionBoundaryCrossed += OnRegionBoundaryCrossed;
    }

    private void UnsubscribeSpatialEvents()
    {
        var spatial = _sessionController.Spatial;
        if (spatial is null)
            return;

        spatial.Events.SegmentStateChanged -= OnSegmentStateChanged;
        spatial.Events.EntitySegmentChanged -= OnEntitySegmentChanged;
        spatial.Events.RegionBoundaryCrossed -= OnRegionBoundaryCrossed;
    }

    private void OnSegmentStateChanged(Segment segment, SegmentState oldState, SegmentState newState)
    {
        DebugLog.Log($"[SPATIAL] Segment {segment.Address} changed: {oldState} -> {newState}");
    }

    private void OnEntitySegmentChanged(SegmentAddress from, SegmentAddress to)
    {
        DebugLog.Log($"[SPATIAL] Player moved from segment {from} to {to}");
    }

    private void OnRegionBoundaryCrossed(IReadOnlyList<Region> exited, IReadOnlyList<Region> entered)
    {
        foreach (var r in exited)
            DebugLog.Log($"[SPATIAL] Exited region: {r}");
        foreach (var r in entered)
            DebugLog.Log($"[SPATIAL] Entered region: {r}");
    }
}
