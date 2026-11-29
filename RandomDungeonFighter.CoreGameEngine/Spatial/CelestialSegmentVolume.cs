using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Lazy three-dimensional view of a celestial segment. The analytic sphere defines
/// unmodified rock; the existing body state owns every excavation and annotation.
/// No dense volume or duplicate edit store is created.
/// </summary>
public sealed class CelestialSegmentVolume : ISegmentVolume
{
    private readonly SphereRegionShape _sphere;
    private readonly CelestialBodyState _body;

    public SegmentAddress Address { get; }
    public int Size { get; }

    public CelestialSegmentVolume(SegmentAddress address, int size,
        SphereRegionShape sphere, CelestialBodyState body)
    {
        if (address == SegmentAddress.Invalid)
            throw new ArgumentException("Invalid segment.", nameof(address));
        if (size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size));
        Address = address;
        Size = size;
        _sphere = sphere ?? throw new ArgumentNullException(nameof(sphere));
        _body = body ?? throw new ArgumentNullException(nameof(body));
    }

    public SegmentTileKind GetKind(int x, int y, int z)
    {
        if (!_sphere.ContainsVoxel(Address, Size, x, y, z))
            return SegmentTileKind.Space;
        var absolute = GetAbsolute(x, y, z);
        return _body.IsDug(absolute.X, absolute.Y, absolute.Z)
            ? SegmentTileKind.Open : SegmentTileKind.Rock;
    }

    public VoxelTileType GetTileType(int x, int y, int z)
    {
        var kind = GetKind(x, y, z);
        if (kind == SegmentTileKind.Space)
            return VoxelTileType.OutsideSphere;
        if (kind == SegmentTileKind.Rock)
            return VoxelTileType.Rock;

        var (ax, ay, az) = GetAbsolute(x, y, z);
        if (_body.IsStairs(ax, ay, az)) return VoxelTileType.Stairs;
        if (_body.IsShaft(ax, ay, az)) return VoxelTileType.Shaft;
        if (_body.IsDoor(ax, ay, az)) return VoxelTileType.Door;
        if (_body.IsJunction(ax, ay, az))
            return _body.GetJunctionSubtype(ax, ay, az) switch
            {
                0 => VoxelTileType.JunctionCross,
                1 => VoxelTileType.JunctionT,
                2 => VoxelTileType.JunctionRight,
                3 => VoxelTileType.JunctionLeft,
                4 or 8 => VoxelTileType.JunctionStairs,
                5 => VoxelTileType.JunctionDeadEnd,
                6 => VoxelTileType.JunctionEntrance,
                7 => VoxelTileType.JunctionRoomStairs,
                _ => VoxelTileType.Corridor
            };
        if (_body.IsCorridor(ax, ay, az)) return VoxelTileType.Corridor;
        if (_body.IsRoom(ax, ay, az)) return VoxelTileType.Room;
        return VoxelTileType.Floor;
    }

    public DefinitionId? GetSolidMaterial(int x, int y, int z)
    {
        if (GetKind(x, y, z) != SegmentTileKind.Rock)
            return null;
        var (ax, ay, az) = GetAbsolute(x, y, z);
        if (_body.HasMaterialId(ax, ay, az))
            return _body.GetMaterialId(ax, ay, az);
        return _body.MaterialProfile is { } profile
            ? MaterialResolver.Resolve(profile, _sphere, Size, ax, ay, az)
            : null;
    }

    public (long X, long Y, long Z) GetAbsolute(int x, int y, int z)
    {
        if ((uint)x >= (uint)Size || (uint)y >= (uint)Size || (uint)z >= (uint)Size)
            throw new ArgumentOutOfRangeException(nameof(x), "Voxel must be inside the segment.");
        // The existing body-state keys are absolute long tile coordinates.
        // Use wide intermediate arithmetic before checking the supported range.
        return (checked((long)((Int128)Address.SegX * Size + x)),
            checked((long)((Int128)Address.SegY * Size + y)),
            checked((long)((Int128)Address.SegZ * Size + z)));
    }
}
