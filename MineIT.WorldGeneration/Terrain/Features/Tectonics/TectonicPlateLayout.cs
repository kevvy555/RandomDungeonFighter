using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Seeds;

namespace MineIT.WorldGeneration.Terrain.Features.Tectonics;

public sealed class TectonicPlateLayout
{
    public static TectonicPlateLayout Empty { get; } = new([], [], [], [], 0d, 0d);

    public TectonicPlateLayout(
        IReadOnlyList<TectonicPlateCell> plates,
        IReadOnlyList<TectonicPlateBoundarySegment> boundaries,
        IReadOnlyList<TectonicHotspotCell> hotspots,
        IReadOnlyList<TectonicPlateBoundaryArc> boundaryArcs,
        double mountainStrengthNorm,
        double crustComplexityNorm)
    {
        Plates = plates;
        Boundaries = boundaries;
        Hotspots = hotspots;
        BoundaryArcs = boundaryArcs;
        MountainStrengthNorm = mountainStrengthNorm;
        CrustComplexityNorm = crustComplexityNorm;
    }

    public IReadOnlyList<TectonicPlateCell> Plates { get; }

    public IReadOnlyList<TectonicPlateBoundarySegment> Boundaries { get; }

    public IReadOnlyList<TectonicHotspotCell> Hotspots { get; }

    public IReadOnlyList<TectonicPlateBoundaryArc> BoundaryArcs { get; }

    public double MountainStrengthNorm { get; }

    public double CrustComplexityNorm { get; }

    public int PlateCount => Plates.Count;

    public int ResolvePlateId(Vector3D unitDirection)
    {
        if (Plates.Count == 0)
            return 0;

        var normalized = unitDirection.Normalize();
        var nearestPlateId = Plates[0].PlateId;
        var bestDistance = double.MaxValue;
        foreach (var plate in Plates)
        {
            var distance = WeightedAngularDistance(normalized, plate.CenterDirection, plate.AreaWeight);
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            nearestPlateId = plate.PlateId;
        }

        return nearestPlateId;
    }

    public TectonicBoundarySample SampleBoundary(Vector3D unitDirection, double planetRadiusMeters)
    {
        if (Plates.Count < 2)
            return new TectonicBoundarySample(0d, false, false, double.MaxValue);

        var normalized = unitDirection.Normalize();
        var (nearestPlate, secondPlate, midpointDistance) = FindNearestPlatePair(normalized);
        var segment = FindBoundarySegment(nearestPlate.PlateId, secondPlate.PlateId);
        var boundaryStress = segment?.BoundaryStress
            ?? Math.Clamp((1d - (midpointDistance / 0.35d)) * MountainStrengthNorm, 0d, 1d);
        var kinematics = segment?.Kinematics ?? PlateBoundaryKinematics.Transform;

        return new TectonicBoundarySample(
            boundaryStress,
            kinematics == PlateBoundaryKinematics.Convergent,
            kinematics == PlateBoundaryKinematics.Divergent,
            midpointDistance * planetRadiusMeters);
    }

    public TectonicPlateBoundarySegment? GetNearestBoundaryContext(Vector3D unitDirection)
    {
        if (Boundaries.Count == 0)
            return null;

        var normalized = unitDirection.Normalize();
        return Boundaries
            .OrderBy(segment => 1d - Math.Abs(Vector3D.Dot(normalized, segment.MidpointDirection)))
            .FirstOrDefault();
    }

    private (TectonicPlateCell Nearest, TectonicPlateCell Second, double MidpointDistance) FindNearestPlatePair(Vector3D direction)
    {
        var ranked = Plates
            .Select(plate => (plate, Distance: WeightedAngularDistance(direction, plate.CenterDirection, plate.AreaWeight)))
            .OrderBy(entry => entry.Distance)
            .Take(2)
            .ToArray();

        var nearestAngular = 1d - Vector3D.Dot(direction, ranked[0].plate.CenterDirection);
        var secondAngular = 1d - Vector3D.Dot(direction, ranked[1].plate.CenterDirection);
        var midpointDistance = Math.Abs(nearestAngular - secondAngular);
        return (ranked[0].plate, ranked[1].plate, midpointDistance);
    }

    private static double WeightedAngularDistance(Vector3D direction, Vector3D center, double areaWeight) =>
        (1d - Vector3D.Dot(direction, center)) / Math.Max(areaWeight, 0.1d);

    private TectonicPlateBoundarySegment? FindBoundarySegment(int plateAId, int plateBId) =>
        Boundaries.FirstOrDefault(segment =>
            (segment.PlateAId == plateAId && segment.PlateBId == plateBId)
            || (segment.PlateAId == plateBId && segment.PlateBId == plateAId));

    internal static bool IsOnSubductingSide(
        Vector3D unitDirection,
        TectonicPlateBoundarySegment segment,
        IReadOnlyList<TectonicPlateCell> plates)
    {
        if (segment.SubductingPlateId < 0 || segment.SubductingPlateId >= plates.Count)
            return false;

        var subducting = plates[segment.SubductingPlateId];
        var otherPlateId = segment.PlateAId == segment.SubductingPlateId ? segment.PlateBId : segment.PlateAId;
        if (otherPlateId < 0 || otherPlateId >= plates.Count)
            return true;

        var other = plates[otherPlateId];
        return Vector3D.Dot(unitDirection, subducting.CenterDirection)
            >= Vector3D.Dot(unitDirection, other.CenterDirection);
    }

    internal static double AngularDistanceToBoundary(Vector3D unitDirection, Vector3D boundaryMidpoint) =>
        1d - Math.Abs(Vector3D.Dot(unitDirection.Normalize(), boundaryMidpoint));
}

public static class TectonicPlateLayoutBuilder
{
    private const double StagnantLidTectonicThreshold = 15d;
    private const int LloydRelaxationPasses = 1;
    private const int VoronoiSampleCount = TectonicVoronoiBoundarySampling.VoronoiSampleCount;
    private const int MaxPoissonPlacementAttempts = 768;
    private const double MinPlateAreaWeight = 0.45d;
    private const double MaxPlateAreaWeight = 2.0d;

    public static TectonicPlateLayout Build(PlanetDefinition planet)
    {
        ArgumentNullException.ThrowIfNull(planet);

        var attrs = planet.ArchetypeAttributes;
        var tectonicActivity = attrs.Atmosphere.TectonicActivity * 100f;
        var mountainStrength = attrs.Elevation.MountainStrength * 100f;
        var crustComplexity = attrs.Geology.CrustComplexity * 100f;
        var continentalVariation = attrs.Elevation.ContinentalHeightVariation * 100f;
        var radiusKm = planet.RadiusMeters / 1000d;
        var crustThickness = ResolveCrustThicknessForPlates(attrs, radiusKm);
        var planetSize = Math.Clamp(((radiusKm - 500d) / (12000d - 500d)) * 100d, 0d, 100d);

        var plateCount = ComputePlateCount(tectonicActivity, planetSize);
        var areaWeights = GeneratePlateAreaWeights(plateCount, planet.Terrain.Seed);
        var centers = GenerateRelaxedPlateCenters(plateCount, areaWeights, planet.Terrain.Seed);
        var motionDirections = GenerateMotionDirections(plateCount, tectonicActivity, planet.Terrain.Seed);
        var plates = BuildPlateCells(centers, areaWeights, motionDirections, continentalVariation, crustThickness, tectonicActivity, planet.Terrain.Seed);
        EnsureContinentalOceanicMix(plates, tectonicActivity);
        var boundaries = BuildVoronoiBoundarySegments(
            plates,
            mountainStrength,
            crustComplexity,
            attrs.Geology.Volcanism,
            planet.Terrain.Seed);
        var hotspots = BuildHotspotCells(plates, boundaries, attrs.Geology.Volcanism, attrs.Geology.CrustComplexity, planet.Terrain.Seed);
        var boundaryArcs = TectonicPlateBoundaryArcBuilder.Build(
            new TectonicPlateLayout(plates, boundaries, hotspots, [], mountainStrength / 100d, crustComplexity / 100d),
            planet.Terrain.Seed,
            planet.RadiusMeters);

        return new TectonicPlateLayout(
            plates,
            boundaries,
            hotspots,
            boundaryArcs,
            mountainStrength / 100d,
            crustComplexity / 100d);
    }

    internal static int ComputePlateCount(float tectonicActivity, double planetSize)
    {
        if (tectonicActivity < StagnantLidTectonicThreshold)
            return 2;

        var baseCount = Lerp(3d, 12d, tectonicActivity / 100d);
        var sizeAdjust = Lerp(1.25, 0.75, planetSize / 100d);
        return Math.Clamp((int)Math.Round(baseCount * sizeAdjust), 3, 16);
    }

    private static List<Vector3D> GenerateRelaxedPlateCenters(int plateCount, IReadOnlyList<double> areaWeights, int seed)
    {
        var centers = GeneratePoissonDiskCenters(plateCount, seed);
        var sampleDirections = GenerateUniformSphereSampleDirections(VoronoiSampleCount, seed);

        for (var pass = 0; pass < LloydRelaxationPasses; pass++)
        {
            var accumulators = new Vector3D[plateCount];
            var counts = new int[plateCount];

            foreach (var direction in sampleDirections)
            {
                var nearest = FindNearestCenterIndex(direction, centers, areaWeights);

                accumulators[nearest] += direction;
                counts[nearest]++;
            }

            for (var i = 0; i < plateCount; i++)
            {
                if (counts[i] == 0)
                    continue;

                centers[i] = accumulators[i].Normalize();
            }
        }

        return centers;
    }

    private static double[] GeneratePlateAreaWeights(int plateCount, int seed)
    {
        var weights = new double[plateCount];
        for (var i = 0; i < plateCount; i++)
        {
            var roll = DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, $"plate-area-{i}"));
            weights[i] = Lerp(MinPlateAreaWeight, MaxPlateAreaWeight, roll);
        }

        if (plateCount == 2)
        {
            weights[0] = Math.Max(weights[0], 1.35d);
            weights[1] = Math.Min(weights[1], 0.85d);
        }

        return weights;
    }

    private static List<Vector3D> GeneratePoissonDiskCenters(int plateCount, int seed)
    {
        if (plateCount <= 0)
            return [];

        var minSeparation = ComputeMinCenterSeparationRadians(plateCount);
        for (var attempt = 0; attempt < 6; attempt++)
        {
            var centers = TryPlacePoissonDiskCenters(plateCount, seed, minSeparation);
            if (centers.Count == plateCount)
                return centers;

            minSeparation *= 0.82d;
        }

        return GenerateFallbackCenters(plateCount, seed);
    }

    private static List<Vector3D> TryPlacePoissonDiskCenters(int plateCount, int seed, double minSeparationRadians)
    {
        var centers = new List<Vector3D>(plateCount);
        var minDot = Math.Cos(minSeparationRadians);
        for (var attempt = 0; attempt < MaxPoissonPlacementAttempts && centers.Count < plateCount; attempt++)
        {
            var candidate = GenerateUniformSphereDirection(SeedDerivation.DeriveSubSeed(seed, $"poisson-{attempt}"));
            if (centers.Any(center => Vector3D.Dot(center, candidate) > minDot))
                continue;

            centers.Add(candidate);
        }

        return centers;
    }

    private static List<Vector3D> GenerateFallbackCenters(int plateCount, int seed)
    {
        var centers = new List<Vector3D>(plateCount);
        for (var i = 0; i < plateCount; i++)
            centers.Add(GenerateUniformSphereDirection(SeedDerivation.DeriveSubSeed(seed, $"fallback-center-{i}")));

        return centers;
    }

    private static double ComputeMinCenterSeparationRadians(int plateCount) =>
        Math.Clamp(1.1d / Math.Sqrt(Math.Max(plateCount, 1)), 0.18d, 0.85d);

    private static Vector3D GenerateUniformSphereDirection(int seed)
    {
        var azimuth = DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, "azimuth")) * Math.PI * 2d;
        var z = (DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, "z")) * 2d) - 1d;
        var radius = Math.Sqrt(Math.Max(0d, 1d - (z * z)));
        return new Vector3D(Math.Cos(azimuth) * radius, z, Math.Sin(azimuth) * radius).Normalize();
    }

    private static List<Vector3D> GenerateUniformSphereSampleDirections(int sampleCount, int seed)
    {
        var directions = new List<Vector3D>(sampleCount);
        for (var i = 0; i < sampleCount; i++)
            directions.Add(GenerateUniformSphereDirection(SeedDerivation.DeriveSubSeed(seed, $"sample-{i}")));

        return directions;
    }

    private static int FindNearestCenterIndex(
        Vector3D direction,
        IReadOnlyList<Vector3D> centers,
        IReadOnlyList<double> areaWeights)
    {
        var nearest = 0;
        var bestDistance = double.MaxValue;
        for (var i = 0; i < centers.Count; i++)
        {
            var distance = WeightedAngularDistance(direction, centers[i], areaWeights[i]);
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            nearest = i;
        }

        return nearest;
    }

    private static double WeightedAngularDistance(Vector3D direction, Vector3D center, double areaWeight) =>
        (1d - Vector3D.Dot(direction, center)) / Math.Max(areaWeight, 0.1d);

    private static List<Vector3D> GenerateMotionDirections(int plateCount, float tectonicActivity, int seed)
    {
        var directions = new List<Vector3D>(plateCount);
        for (var i = 0; i < plateCount; i++)
        {
            var azimuth = DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(seed, $"motion-{i}")) * Math.PI * 2d;
            var magnitude = Lerp(0.15, 1.0, tectonicActivity / 100d);
            directions.Add(new Vector3D(Math.Cos(azimuth) * magnitude, 0d, Math.Sin(azimuth) * magnitude).Normalize());
        }

        return directions;
    }

    private static List<TectonicPlateCell> BuildPlateCells(
        IReadOnlyList<Vector3D> centers,
        IReadOnlyList<double> areaWeights,
        IReadOnlyList<Vector3D> motionDirections,
        float continentalVariation,
        float crustThickness,
        float tectonicActivity,
        int seed)
    {
        var plates = new List<TectonicPlateCell>(centers.Count);
        var rng = SeedDerivation.DeriveSubSeed(seed, "plate-crust");
        for (var i = 0; i < centers.Count; i++)
        {
            var continentalProbability = Lerp(0.35, 0.75, continentalVariation / 100f)
                * Lerp(0.8, 1.2, crustThickness / 80f);
            if (tectonicActivity < StagnantLidTectonicThreshold && i == 0)
                continentalProbability = 0.95f;

            var isContinental = DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(rng, i.ToString()))
                < continentalProbability;
            var tangentMotion = ProjectMotionOntoTangentPlane(centers[i], motionDirections[i]);
            plates.Add(new TectonicPlateCell(
                i,
                isContinental ? PlateCrustType.Continental : PlateCrustType.Oceanic,
                centers[i],
                tangentMotion,
                areaWeights[i]));
        }

        return plates;
    }

    private static void EnsureContinentalOceanicMix(List<TectonicPlateCell> plates, float tectonicActivity)
    {
        if (plates.Count < 2)
            return;

        if (tectonicActivity < StagnantLidTectonicThreshold)
        {
            for (var i = 1; i < plates.Count; i++)
                plates[i] = plates[i] with { CrustType = PlateCrustType.Oceanic };
            return;
        }

        if (plates.All(p => p.CrustType == PlateCrustType.Continental))
            plates[0] = plates[0] with { CrustType = PlateCrustType.Oceanic };
        if (plates.All(p => p.CrustType == PlateCrustType.Oceanic))
            plates[0] = plates[0] with { CrustType = PlateCrustType.Continental };
    }

    private const double MinBoundarySegmentAngularSeparation = 0.02d;

    private static List<TectonicPlateBoundarySegment> BuildVoronoiBoundarySegments(
        IReadOnlyList<TectonicPlateCell> plates,
        float mountainStrength,
        float crustComplexity,
        float volcanism,
        int seed)
    {
        var segments = new List<TectonicPlateBoundarySegment>();
        var sampleDirections = TectonicVoronoiBoundarySampling.GenerateSampleDirections(
            VoronoiSampleCount,
            SeedDerivation.DeriveSubSeed(seed, "boundary-edges"));
        var lastMidpointByPair = new Dictionary<(int PlateAId, int PlateBId), Vector3D>();
        var segmentId = 0;

        for (var i = 0; i < sampleDirections.Count - 1; i++)
        {
            var plateAId = FindNearestPlate(sampleDirections[i], plates);
            var plateBId = FindNearestPlate(sampleDirections[i + 1], plates);
            if (plateAId == plateBId)
                continue;

            var orderedPair = plateAId < plateBId
                ? (PlateAId: plateAId, PlateBId: plateBId)
                : (PlateAId: plateBId, PlateBId: plateAId);
            var transitionMidpoint = (sampleDirections[i] + sampleDirections[i + 1]).Normalize();

            if (lastMidpointByPair.TryGetValue(orderedPair, out var lastMidpoint))
            {
                var angularSeparation = 1d - Math.Abs(Vector3D.Dot(transitionMidpoint, lastMidpoint));
                if (angularSeparation < MinBoundarySegmentAngularSeparation)
                    continue;
            }

            lastMidpointByPair[orderedPair] = transitionMidpoint;

            var plateA = plates[orderedPair.PlateAId];
            var plateB = plates[orderedPair.PlateBId];
            var tangent = Vector3D.Cross(
                transitionMidpoint,
                plateB.CenterDirection - plateA.CenterDirection).Normalize();
            if (tangent.LengthSquared() < 1e-8)
                tangent = Vector3D.Cross(transitionMidpoint, new Vector3D(0d, 1d, 0d)).Normalize();

            var kinematics = ClassifyKinematics(plateA, plateB, transitionMidpoint);
            var motionStress = Math.Clamp(
                Vector3D.Dot(plateB.MotionDirection - plateA.MotionDirection, transitionMidpoint),
                0d,
                1d);
            var boundaryStress = Math.Max(motionStress, 0.25d)
                * (mountainStrength / 100d)
                * Lerp(0.85, 1.15, crustComplexity / 100d);
            var formation = MapFormationType(kinematics, plateA.CrustType, plateB.CrustType, volcanism);
            var force = MapForceCategory(kinematics, plateA.CrustType, plateB.CrustType, volcanism);
            var suppressLandSpines = kinematics == PlateBoundaryKinematics.Divergent
                && plateA.CrustType == PlateCrustType.Oceanic
                && plateB.CrustType == PlateCrustType.Oceanic;
            var subductingPlateId = ResolveSubductingPlateId(
                kinematics,
                plateA,
                plateB,
                segmentId,
                seed);
            var geology = new GeologyFormationContext(formation, force, OreShapeWeight: 1d);

            segments.Add(new TectonicPlateBoundarySegment(
                segmentId++,
                orderedPair.PlateAId,
                orderedPair.PlateBId,
                kinematics,
                boundaryStress,
                formation,
                force,
                geology,
                transitionMidpoint,
                tangent,
                subductingPlateId,
                suppressLandSpines));
        }

        return segments;
    }

    private static int FindNearestPlate(Vector3D direction, IReadOnlyList<TectonicPlateCell> plates)
    {
        var nearest = 0;
        var bestDistance = double.MaxValue;
        for (var i = 0; i < plates.Count; i++)
        {
            var distance = WeightedAngularDistance(direction, plates[i].CenterDirection, plates[i].AreaWeight);
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            nearest = i;
        }

        return nearest;
    }

    private static PlateBoundaryKinematics ClassifyKinematics(
        TectonicPlateCell plateA,
        TectonicPlateCell plateB,
        Vector3D midpoint)
    {
        var relativeMotion = plateB.MotionDirection - plateA.MotionDirection;
        var convergence = Vector3D.Dot(relativeMotion, midpoint);
        if (convergence > 0.08d)
            return PlateBoundaryKinematics.Convergent;
        if (convergence < -0.08d)
            return PlateBoundaryKinematics.Divergent;

        return PlateBoundaryKinematics.Transform;
    }

    private static MountainFormationType MapFormationType(
        PlateBoundaryKinematics kinematics,
        PlateCrustType crustA,
        PlateCrustType crustB,
        float volcanism)
    {
        if (kinematics == PlateBoundaryKinematics.Divergent)
        {
            if (volcanism >= 0.5f)
                return MountainFormationType.VolcanicArc;

            return MountainFormationType.RiftShoulder;
        }

        if (kinematics == PlateBoundaryKinematics.Transform)
            return MountainFormationType.TransformRidge;

        if (crustA == PlateCrustType.Continental && crustB == PlateCrustType.Continental)
            return MountainFormationType.ContinentalCollision;

        if (crustA == PlateCrustType.Oceanic && crustB == PlateCrustType.Oceanic)
            return MountainFormationType.IslandArc;

        return MountainFormationType.VolcanicArc;
    }

    private static MountainForceCategory MapForceCategory(
        PlateBoundaryKinematics kinematics,
        PlateCrustType crustA,
        PlateCrustType crustB,
        float volcanism)
    {
        if (kinematics == PlateBoundaryKinematics.Convergent)
        {
            var hasOceanic = crustA == PlateCrustType.Oceanic || crustB == PlateCrustType.Oceanic;
            if (hasOceanic && volcanism >= 0.35f)
                return MountainForceCategory.Volcanic;

            return MountainForceCategory.Compression;
        }

        if (kinematics == PlateBoundaryKinematics.Divergent)
        {
            if (volcanism >= 0.5f)
                return MountainForceCategory.Volcanic;

            return MountainForceCategory.Extension;
        }

        return MountainForceCategory.Shear;
    }

    private static int ResolveSubductingPlateId(
        PlateBoundaryKinematics kinematics,
        TectonicPlateCell plateA,
        TectonicPlateCell plateB,
        int segmentId,
        int seed)
    {
        if (kinematics != PlateBoundaryKinematics.Convergent)
            return -1;

        var aOceanic = plateA.CrustType == PlateCrustType.Oceanic;
        var bOceanic = plateB.CrustType == PlateCrustType.Oceanic;
        if (aOceanic && !bOceanic)
            return plateA.PlateId;

        if (bOceanic && !aOceanic)
            return plateB.PlateId;

        if (!aOceanic && !bOceanic)
            return -1;

        var pickA = DeterministicRng.HashToUnitInterval(
            SeedDerivation.DeriveSubSeed(seed, $"subduct-{segmentId}")) < 0.5d;
        return pickA ? plateA.PlateId : plateB.PlateId;
    }

    private static List<TectonicHotspotCell> BuildHotspotCells(
        IReadOnlyList<TectonicPlateCell> plates,
        IReadOnlyList<TectonicPlateBoundarySegment> boundaries,
        float volcanism,
        float crustComplexity,
        int seed)
    {
        var heatProxy = (volcanism * 0.65f) + (crustComplexity * 0.35f);
        var hotspotCount = Math.Clamp(
            (int)Math.Round(Lerp(0d, 4d, volcanism) * Lerp(0.5d, 1.5d, heatProxy)),
            0,
            8);
        if (hotspotCount == 0 || plates.Count == 0)
            return [];

        var hotspots = new List<TectonicHotspotCell>(hotspotCount);
        var rng = SeedDerivation.DeriveSubSeed(seed, "hotspots");
        const double minBoundaryAngularDistance = 0.08d;

        for (var i = 0; i < hotspotCount; i++)
        {
            var hostPlate = plates[
                (int)Math.Floor(DeterministicRng.HashToUnitInterval(SeedDerivation.DeriveSubSeed(rng, $"plate-{i}")) * plates.Count)];
            Vector3D direction = hostPlate.CenterDirection;
            for (var attempt = 0; attempt < 12; attempt++)
            {
                var jitterAzimuth = DeterministicRng.HashToUnitInterval(
                    SeedDerivation.DeriveSubSeed(rng, $"dir-{i}-{attempt}")) * Math.PI * 2d;
                var jitterMagnitude = 0.04d + (DeterministicRng.HashToUnitInterval(
                    SeedDerivation.DeriveSubSeed(rng, $"mag-{i}-{attempt}")) * 0.08d);
                var east = Vector3D.Cross(hostPlate.CenterDirection, new Vector3D(0d, 1d, 0d)).Normalize();
                if (east.LengthSquared() < 1e-8)
                    east = Vector3D.Cross(hostPlate.CenterDirection, new Vector3D(1d, 0d, 0d)).Normalize();
                var north = Vector3D.Cross(east, hostPlate.CenterDirection).Normalize();
                var offset = (east * Math.Cos(jitterAzimuth) + north * Math.Sin(jitterAzimuth)) * jitterMagnitude;
                var candidate = (hostPlate.CenterDirection + offset).Normalize();
                if (boundaries.All(boundary =>
                        TectonicPlateLayout.AngularDistanceToBoundary(candidate, boundary.MidpointDirection)
                        >= minBoundaryAngularDistance))
                {
                    direction = candidate;
                    break;
                }
            }

            var upliftStress = Lerp(0.35d, 0.95d, volcanism) * Lerp(0.75d, 1.25d, heatProxy);
            var geology = new GeologyFormationContext(
                MountainFormationType.HotspotDome,
                MountainForceCategory.Hotspot,
                OreShapeWeight: 1.1d);
            hotspots.Add(new TectonicHotspotCell(i, hostPlate.PlateId, direction, upliftStress, geology));
        }

        return hotspots;
    }

    private static Vector3D ProjectMotionOntoTangentPlane(Vector3D center, Vector3D motion)
    {
        var normal = center.Normalize();
        var projected = motion - (normal * Vector3D.Dot(motion, normal));
        return projected.LengthSquared() < 1e-8
            ? Vector3D.Cross(normal, new Vector3D(0d, 1d, 0d)).Normalize()
            : projected.Normalize();
    }

    private static double Lerp(double min, double max, double t) =>
        min + ((max - min) * Math.Clamp(t, 0d, 1d));

    private static float ResolveCrustThicknessForPlates(PlanetArchetypeAttributes attrs, double radiusKm)
    {
        var tectonicActivity = attrs.Atmosphere.TectonicActivity * 100f;
        var mobility = tectonicActivity / 100f;
        var planetSize = Math.Clamp(((radiusKm - 500d) / (12000d - 500d)) * 100d, 0d, 100d);
        return Math.Clamp(
            55f - (mobility * 35f) + (float)(planetSize * 0.08d),
            15f,
            80f);
    }
}
