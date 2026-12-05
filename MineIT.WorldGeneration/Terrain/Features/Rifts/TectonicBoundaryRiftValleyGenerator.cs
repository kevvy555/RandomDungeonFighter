using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Seeds;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Tectonics;

namespace MineIT.WorldGeneration.Terrain.Features.Rifts;

internal static class TectonicBoundaryRiftValleyGenerator
{
    public static IReadOnlyList<RiftValleyFeature> Build(PlanetDefinition planet)
    {
        var layout = planet.TectonicLayout;
        if (layout.BoundaryArcs.Count == 0)
            return Array.Empty<RiftValleyFeature>();

        var parameters = MountainRangeArchetypeParameters.Get(planet);
        var features = new List<RiftValleyFeature>();

        foreach (var arc in layout.BoundaryArcs)
        {
            switch (arc.Kinematics)
            {
                case PlateBoundaryKinematics.Divergent:
                    foreach (var slot in BoundaryFeaturePlan.BuildDivergent(planet, arc))
                        AddFeature(planet, parameters, arc, slot, RiftValleyKind.DivergentValley, features);
                    break;

                case PlateBoundaryKinematics.Transform:
                    foreach (var slot in BoundaryFeaturePlan.BuildTransform(planet, arc))
                    {
                        if (slot.Kind != BoundaryFeatureSlotKind.Crack)
                            continue;

                        AddFeature(planet, parameters, arc, slot, RiftValleyKind.TransformCrack, features);
                    }

                    break;
            }
        }

        return features;
    }

    private static void AddFeature(
        PlanetDefinition planet,
        ArchetypeMountainParameters parameters,
        TectonicPlateBoundaryArc arc,
        BoundaryFeatureSlot slot,
        RiftValleyKind kind,
        List<RiftValleyFeature> features)
    {
        var spineDirections = TectonicBoundaryArcSampler.SliceArc(
            arc.EdgeDirections,
            slot.CursorMeters,
            slot.LengthMeters,
            planet.RadiusMeters,
            parameters);
        if (spineDirections.Count < 2)
            return;

        features.Add(CreateRiftFeature(planet, arc, slot, spineDirections, kind));
    }

    private static RiftValleyFeature CreateRiftFeature(
        PlanetDefinition planet,
        TectonicPlateBoundaryArc arc,
        BoundaryFeatureSlot slot,
        IReadOnlyList<Vector3D> spineDirections,
        RiftValleyKind kind)
    {
        var anchorDirection = spineDirections[spineDirections.Count / 2].Normalize();
        var seedAddress = CubeSphereProjection.FromUnitSphere(anchorDirection, planet.RadiusMeters);
        var seedLocal = SurfaceFeatureLocalCoordinatesConverter.FromAddress(seedAddress, planet.RadiusMeters);

        return new RiftValleyFeature(
            FeatureId: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"rift-valley-{arc.ArcId}-{slot.CursorMeters:F0}"),
            Face: seedLocal.Face,
            SpineUnitDirections: spineDirections,
            TroughWidthMeters: slot.WidthMeters,
            MaxDepthMeters: slot.VerticalMeters,
            Tier: slot.Tier,
            Kind: kind,
            Seed: SeedDerivation.DeriveSubSeed(planet.Terrain.Seed, $"rift-valley-{arc.ArcId}"));
    }
}
