using global::Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using MineIT.WorldGeneration.Planet.Archetypes;
using MineIT.WorldGeneration.Planet.Definition;
using MineIT.WorldGeneration.Planet.Profiles;
using MineIT.WorldGeneration.Planet.Types;
using MineIT.WorldGeneration.Terrain.Biomes;
using MineIT.WorldGeneration.Terrain.Chunks;
using MineIT.WorldGeneration.Terrain.Debug;
using MineIT.WorldGeneration.Terrain.Decoration.Forest;
using MineIT.WorldGeneration.Terrain.Decoration.Interpolation;
using MineIT.WorldGeneration.Terrain.Features.Basins;
using MineIT.WorldGeneration.Terrain.Features.Mountains;
using MineIT.WorldGeneration.Terrain.Features.Shared;
using MineIT.WorldGeneration.Terrain.Height;
using MineIT.WorldGeneration.Terrain.Hydrology;
using MineIT.WorldGeneration.Terrain.Sampling;

namespace MineIT.Godot.GraphicsEngine.World.Coordinates;

public sealed class SurfaceTangentFrame
{
    private SurfaceTangentFrame(
        CubeSphereSurfaceAddress anchor,
        Vector3D east,
        Vector3D up,
        Vector3D north)
    {
        Anchor = anchor;
        East = east;
        Up = up;
        North = north;
    }

    public CubeSphereSurfaceAddress Anchor { get; }

    public Vector3D East { get; }

    public Vector3D Up { get; }

    public Vector3D North { get; }

    public static SurfaceTangentFrame Create(CubeSphereSurfaceAddress anchor, double planetRadiusMeters)
    {
        var (east, up, north) = SurfaceTangentBasis.Compute(anchor);
        return new SurfaceTangentFrame(anchor, east, up, north);
    }

    public Vector3 ToLocalRenderPosition(Vector3D worldPosition, Vector3D anchorWorldPosition)
    {
        var delta = worldPosition - anchorWorldPosition;
        return new Vector3(
            (float)Vector3D.Dot(delta, East),
            (float)Vector3D.Dot(delta, Up),
            (float)Vector3D.Dot(delta, North));
    }

    public Vector3 ToLocalRenderPosition(CubeSphereSurfaceAddress address, double planetRadiusMeters)
    {
        var anchorWorldPosition = CubeSphereProjection.ToPlanetPosition(Anchor, planetRadiusMeters);
        var worldPosition = CubeSphereProjection.ToPlanetPosition(address, planetRadiusMeters);
        return ToLocalRenderPosition(worldPosition, anchorWorldPosition);
    }

    public Vector3D ToWorldPosition(Vector3 localPosition, double planetRadiusMeters)
    {
        var anchorWorldPosition = CubeSphereProjection.ToPlanetPosition(Anchor, planetRadiusMeters);
        return anchorWorldPosition
            + (East * localPosition.X)
            + (Up * localPosition.Y)
            + (North * localPosition.Z);
    }

    public CubeSphereSurfaceAddress OffsetAddress(
        CubeSphereSurfaceAddress origin,
        double eastMeters,
        double northMeters,
        double planetRadiusMeters)
    {
        return SurfaceAddressMath.OffsetByMeters(origin, eastMeters, northMeters, planetRadiusMeters);
    }

    public CubeSphereSurfaceAddress ToSurfaceAddress(Vector3 localPosition, double planetRadiusMeters)
    {
        var anchorWorldPosition = CubeSphereProjection.ToPlanetPosition(Anchor, planetRadiusMeters);
        var worldPosition = anchorWorldPosition
            + (East * localPosition.X)
            + (Up * localPosition.Y)
            + (North * localPosition.Z);
        var direction = worldPosition.Normalize();
        var elevationMeters = worldPosition.Length() - planetRadiusMeters;
        return CubeSphereProjection.FromUnitSphere(direction, elevationMeters);
    }
}
