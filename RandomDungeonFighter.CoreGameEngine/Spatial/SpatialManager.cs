namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Central orchestrator for the spatial engine (v4 req 6.4, 6.6, 7, 8, 9, 15, 17).
/// Owns the sparse segment dictionary, the region tree, content-provider registry,
/// and manages all segment lifecycle transitions and boundary-crossing detection.
/// </summary>
public sealed class SpatialManager
{
    private readonly Dictionary<SegmentAddress, Segment> _segments = [];
    private readonly Dictionary<RegionType, ISegmentContentProvider> _providers = [];
    private readonly List<Region> _rootRegions = [];
    private readonly int _masterSeed;

    /// <summary>Configurable upper bound on generated segments kept in memory (v4 req 6.6).</summary>
    public int MaxGeneratedSegments { get; set; } = 256;

    /// <summary>Tile grid size per segment, used to compute region tile masks.</summary>
    public int SegmentSizeTiles { get; set; } = 128;

    /// <summary>The master seed for this spatial manager (read-only, for serialization).</summary>
    public int MasterSeed => _masterSeed;

    /// <summary>Event hub for spatial state changes.</summary>
    public SpatialEvents Events { get; } = new();

    public SpatialManager(int masterSeed)
    {
        _masterSeed = masterSeed;
    }

    // -----------------------------------------------------------------------
    //  Region management
    // -----------------------------------------------------------------------

    /// <summary>
    /// Adds a top-level region (e.g. Galaxy). Child regions are attached via the
    /// <see cref="Region"/> constructor's parent parameter.
    /// </summary>
    public void AddRootRegion(Region region)
    {
        ArgumentNullException.ThrowIfNull(region);
        if (region.Parent is not null)
            throw new ArgumentException("Only parentless regions may be added as root regions.", nameof(region));
        _rootRegions.Add(region);
    }

    /// <summary>All top-level regions.</summary>
    public IReadOnlyList<Region> RootRegions => _rootRegions;

    /// <summary>
    /// Collects every region in the tree whose shape is a <see cref="SphereRegionShape"/>.
    /// Useful for finding all celestial bodies regardless of the player's current segment.
    /// </summary>
    public IReadOnlyList<(Region Region, SphereRegionShape Sphere)> FindAllSphereRegions()
    {
        var results = new List<(Region, SphereRegionShape)>();
        CollectSphereRegionsRecursive(_rootRegions, results);
        return results;
    }

    private static void CollectSphereRegionsRecursive(
        IReadOnlyList<Region> regions,
        List<(Region, SphereRegionShape)> results)
    {
        foreach (var region in regions)
        {
            if (region.Shape is SphereRegionShape sphere)
                results.Add((region, sphere));
            if (region.Children.Count > 0)
                CollectSphereRegionsRecursive(region.Children, results);
        }
    }

    /// <summary>
    /// Resolves the region stack for a segment address, ordered most-specific (innermost)
    /// to least-specific (outermost) (v4 req 4.3, 7.5, 9.4).
    /// </summary>
    public IReadOnlyList<Region> ResolveRegions(SegmentAddress address)
    {
        var stack = new List<Region>();
        ResolveRegionsRecursive(address, _rootRegions, stack);
        stack.Reverse(); // innermost first
        return stack;
    }

    private static void ResolveRegionsRecursive(
        SegmentAddress address,
        IReadOnlyList<Region> regions,
        List<Region> stack)
    {
        foreach (var region in regions)
        {
            if (!region.Contains(address))
                continue;

            stack.Add(region);
            if (region.Children.Count > 0)
                ResolveRegionsRecursive(address, region.Children, stack);
            return; // segments belong to at most one sibling region at each depth
        }
    }

    // -----------------------------------------------------------------------
    //  Content provider registry
    // -----------------------------------------------------------------------

    /// <summary>
    /// Registers a content provider for a given region type (v4 req 6.5).
    /// </summary>
    public void RegisterContentProvider(RegionType regionType, ISegmentContentProvider provider)
    {
        ArgumentNullException.ThrowIfNull(regionType);
        ArgumentNullException.ThrowIfNull(provider);
        _providers[regionType] = provider;
    }

    // -----------------------------------------------------------------------
    //  Segment access
    // -----------------------------------------------------------------------

    /// <summary>
    /// Returns the segment at the given address, creating a <see cref="SegmentState.Stub"/>
    /// if it does not exist yet (v4 req 3.3 — sparse on-demand creation).
    /// </summary>
    public Segment GetOrCreateSegment(SegmentAddress address)
    {
        if (_segments.TryGetValue(address, out var existing))
            return existing;

        var regionStack = ResolveRegions(address);
        var innermostSeed = regionStack.Count > 0 ? regionStack[0].DerivedSeed : _masterSeed;
        var segmentSeed = SeedDeriver.DeriveSegmentSeed(innermostSeed, address);

        var segment = new Segment(address, segmentSeed);
        _segments[address] = segment;
        return segment;
    }

    /// <summary>
    /// Returns the segment if it already exists, otherwise null.
    /// </summary>
    public Segment? TryGetSegment(SegmentAddress address)
        => _segments.TryGetValue(address, out var seg) ? seg : null;

    /// <summary>Total segments currently tracked (all states).</summary>
    public int TrackedSegmentCount => _segments.Count;

    /// <summary>
    /// Derives a physical segment from the existing region hierarchy and provider registry.
    /// Does not generate a legacy map or allocate a dense 3D buffer.
    /// </summary>
    public ISegmentVolume CreateVolume(SegmentAddress address, Func<Guid, CelestialBodyState?> getBodyState)
    {
        ArgumentNullException.ThrowIfNull(getBodyState);
        if (address == SegmentAddress.Invalid)
            throw new ArgumentException("Invalid segment.", nameof(address));
        if (SegmentSizeTiles <= 0)
            throw new InvalidOperationException("Invalid segment size.");
        var layers = new List<(Region, ISegmentVolume)>();
        CollectVolumeLayers(_rootRegions, address, getBodyState, layers);
        return new ComposedSegmentVolume(address, SegmentSizeTiles, layers);
    }

    internal ISegmentVolume AcquireVolume(SegmentAddress address, Func<Guid, CelestialBodyState?> getBodyState)
    {
        var existing = TryGetSegment(address);
        if (existing?.PhysicalVolume is { } resident)
            return resident;

        // Construct first so a failed provider cannot leave an orphaned stub.
        var volume = CreateVolume(address, getBodyState);
        var segment = GetOrCreateSegment(address);
        segment.PhysicalVolume = volume;
        Events.RaiseVolumeResidencyChanged(address, true);
        return volume;
    }

    internal void ReleaseVolume(SegmentAddress address)
    {
        if (TryGetSegment(address) is not { PhysicalVolume: not null } segment)
            return;
        segment.PhysicalVolume = null;
        // Do not remove legacy content or modified segment state during migration.
        if (segment.State == SegmentState.Stub && segment.Content is null && !segment.IsModified)
            _segments.Remove(address);
        Events.RaiseVolumeResidencyChanged(address, false);
    }

    private void CollectVolumeLayers(IReadOnlyList<Region> regions, SegmentAddress address,
        Func<Guid, CelestialBodyState?> getBodyState, List<(Region, ISegmentVolume)> layers)
    {
        foreach (var region in regions)
        {
            if (!region.Contains(address))
                continue;
            CollectVolumeLayers(region.Children, address, getBodyState, layers);
            if (_providers.TryGetValue(region.Type, out var provider))
                layers.Add((region, provider.CreateVolume(address, SegmentSizeTiles, region, getBodyState(region.Id))));
        }
    }

    // -----------------------------------------------------------------------
    //  Segment lifecycle (v4 req 17.1)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Generates content for a Stub segment, transitioning it to <see cref="SegmentState.Generated"/>.
    /// Runs the outermost-to-innermost painter's algorithm to build a composite
    /// <see cref="SegmentTileBuffer"/>, then delegates to the innermost provider
    /// for full content generation.
    /// </summary>
    public void GenerateSegment(SegmentAddress address, BorderConstraints? borders = null)
    {
        var segment = GetOrCreateSegment(address);
        if (segment.State is not SegmentState.Stub)
            return;

        var regionStack = ResolveRegions(address); // innermost first
        var resolved = ResolveProviderWithRegion(regionStack);
        if (resolved is null)
            return;

        var (provider, region) = resolved.Value;

        // Build outermost-first region list for the context and painter's algorithm
        var outermostFirst = new List<Region>(regionStack);
        outermostFirst.Reverse();

        // --- Painter's algorithm: outermost regions paint first, inner overwrite ---
        var buffer = new SegmentTileBuffer(SegmentSizeTiles);

        foreach (var paintRegion in outermostFirst)
        {
            if (!_providers.TryGetValue(paintRegion.Type, out var paintProvider))
                continue;

            var mask = paintRegion.Shape.ComputeTileMask(address, SegmentSizeTiles);
            buffer.Paint(paintProvider.BaseTileKind, mask);
        }

        var context = new SegmentGenerationContext
        {
            Segment = segment,
            Borders = borders,
            Region = region,
            RegionStack = outermostFirst,
            TileMask = region.Shape.ComputeTileMask(address, SegmentSizeTiles),
            Buffer = buffer
        };

        segment.Content = provider.Generate(context);
        TransitionState(segment, SegmentState.Generated);
    }

    /// <summary>
    /// Marks the segment as the active (rendered/simulated) segment.
    /// If it is still a Stub, generates it first.
    /// </summary>
    public void ActivateSegment(SegmentAddress address, BorderConstraints? borders = null)
    {
        var segment = GetOrCreateSegment(address);

        if (segment.State is SegmentState.Stub)
            GenerateSegment(address, borders);

        if (segment.State is SegmentState.Generated or SegmentState.Suspended)
            TransitionState(segment, SegmentState.Active);
    }

    /// <summary>
    /// Suspends an active segment (player left but it stays in memory).
    /// </summary>
    public void SuspendSegment(SegmentAddress address)
    {
        if (!_segments.TryGetValue(address, out var segment))
            return;

        if (segment.State is SegmentState.Active)
            TransitionState(segment, SegmentState.Suspended);
    }

    /// <summary>
    /// Evicts a suspended segment back to Stub, clearing its content.
    /// Modified segments should be serialised before calling this.
    /// </summary>
    public void EvictSegment(SegmentAddress address)
    {
        if (!_segments.TryGetValue(address, out var segment))
            return;

        if (segment.State is not SegmentState.Suspended)
            return;

        segment.Content = null;
        TransitionState(segment, SegmentState.Stub);
    }

    /// <summary>
    /// Pre-generates the six direct neighbours of a segment (v4 req 17.2).
    /// </summary>
    public void PreloadNeighbours(SegmentAddress center)
    {
        // Generate the full 5×5 XY ring (radius 2) plus Z neighbours.
        // The renderer shows up to 2 segments in every direction, and
        // ApplyZSlice re-slices all of them — they must exist first.
        for (var dx = -2L; dx <= 2L; dx++)
        for (var dy = -2L; dy <= 2L; dy++)
        {
            if (dx == 0 && dy == 0) continue;
            var neighbour = center.Offset(dx, dy, 0);
            var seg = GetOrCreateSegment(neighbour);
            if (seg.State is SegmentState.Stub)
                GenerateSegment(neighbour);
        }

        // Also keep Z neighbours for level-transition logic
        foreach (var dz in (ReadOnlySpan<long>)[1L, -1L])
        {
            var neighbour = center.Offset(0, 0, dz);
            var seg = GetOrCreateSegment(neighbour);
            if (seg.State is SegmentState.Stub)
                GenerateSegment(neighbour);
        }
    }

    // -----------------------------------------------------------------------
    //  Entity segment-change detection (v4 req 8, 9)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Notifies the manager that an entity has moved from one segment to another.
    /// Emits <see cref="SpatialEvents.EntitySegmentChanged"/> and, if region membership
    /// changed, <see cref="SpatialEvents.RegionBoundaryCrossed"/> (v4 req 9.1–9.5).
    /// </summary>
    public void NotifyEntitySegmentChanged(SegmentAddress from, SegmentAddress to)
    {
        if (from == to)
            return;

        Events.RaiseEntitySegmentChanged(from, to);

        var oldRegions = ResolveRegions(from);
        var newRegions = ResolveRegions(to);

        var exited = new List<Region>();
        var entered = new List<Region>();

        foreach (var r in oldRegions)
        {
            if (!newRegions.Contains(r))
                exited.Add(r);
        }

        foreach (var r in newRegions)
        {
            if (!oldRegions.Contains(r))
                entered.Add(r);
        }

        if (exited.Count > 0 || entered.Count > 0)
        {
            // Outermost first for event consumers (v4 req 9.5)
            exited.Reverse();
            entered.Reverse();
            Events.RaiseBoundaryCrossed(exited, entered);
        }
    }

    // -----------------------------------------------------------------------
    //  Internal helpers
    // -----------------------------------------------------------------------

    private (ISegmentContentProvider provider, Region region)? ResolveProviderWithRegion(
        IReadOnlyList<Region> regionStack)
    {
        // Walk innermost to outermost and return the first matching provider (v4 req 9.4).
        foreach (var region in regionStack)
        {
            if (_providers.TryGetValue(region.Type, out var provider))
                return (provider, region);
        }
        return null;
    }

    private void TransitionState(Segment segment, SegmentState newState)
    {
        var old = segment.State;
        segment.State = newState;
        Events.RaiseSegmentStateChanged(segment, old, newState);
    }
}
