using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Session-scoped damage accumulator for physical mining; canonical body geometry owns broken voxels.</summary>
public sealed class PhysicalExcavation(WorldVolumeQueries world)
{
    private readonly Dictionary<(Guid,VoxelAddress),(double Current,double Maximum)> _damage=new();

    public MineVoxelResult Hit(Guid bodyId,CelestialBodyState body,SphereRegionShape sphere,
        VoxelAddress target,double damage,double resistance)
    {
        if(!double.IsFinite(damage)||damage<=0||!double.IsFinite(resistance)||resistance<=0)
            throw new ArgumentOutOfRangeException(nameof(damage));
        var size=world.SegmentSize;
        if(!sphere.ContainsVoxel(target.Segment,size,target.X,target.Y,target.Z)||!world.IsSolid(target))
            return default;
        var (x,y,z)=target.ToAbsolute(size);
        if(body.IsDug(x,y,z))return default;
        var material=body.HasMaterialId(x,y,z)?body.GetMaterialId(x,y,z):
            body.MaterialProfile is { } profile?MaterialResolver.Resolve(profile,sphere,size,x,y,z):default;
        var key=(bodyId,target);
        var hp=_damage.TryGetValue(key,out var previous)?previous:(Current:resistance,Maximum:resistance);
        var dealt=Math.Min(damage,hp.Current);
        var remaining=hp.Current-dealt;
        // Preserve the existing mining volume convention, including partial yields per hit.
        var removed=dealt/hp.Maximum*Math.Pow(1d/size,3);
        if(remaining>0)
            _damage[key]=(remaining,hp.Maximum);
        else
        {
            _damage.Remove(key);
            body.SetDug(x,y,z);
            body.RemoveMaterialId(x,y,z);
        }
        return new(true,material,x,y,z,remaining<=0,remaining,removed);
    }

    public double RemainingFraction(Guid bodyId,VoxelAddress target)
        =>_damage.TryGetValue((bodyId,target),out var hp)?hp.Current/hp.Maximum:1;
}
