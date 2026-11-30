using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Physical mining; canonical body geometry owns both partial damage and excavation.</summary>
public sealed class PhysicalExcavation(WorldVolumeQueries world)
{
    public MineVoxelResult Hit(CelestialBodyState body,SphereRegionShape sphere,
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
        var hp=body.Geometry.PartialDamage.TryGetValue((x,y,z),out var previous)?previous:new VoxelDamageState(resistance,resistance);
        var remaining=Math.Max(0,hp.Remaining-damage);
        var dealt=hp.Remaining-remaining;
        // Below representable HP precision no physical material was removed.
        if(dealt<=0)return default;
        // Preserve the existing mining volume convention, including partial yields per hit.
        var removed=dealt/hp.Maximum*Math.Pow(1d/size,3);
        if(remaining>0)
            body.Geometry.SetPartialDamage(x,y,z,new VoxelDamageState(remaining,hp.Maximum));
        else
        {
            body.SetDug(x,y,z);
            body.RemoveMaterialId(x,y,z);
        }
        return new(true,material,x,y,z,remaining<=0,remaining,removed);
    }

    public double RemainingFraction(CelestialBodyState body,VoxelAddress target)
    {
        var (x,y,z)=target.ToAbsolute(world.SegmentSize);
        if(body.IsDug(x,y,z))return 0;
        return body.Geometry.PartialDamage.TryGetValue((x,y,z),out var hp)?hp.Remaining/hp.Maximum:1;
    }
}
