using RandomDungeonFighter.CoreGameEngine.Animation;
using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Shared primitive bounds for portable floor objects. Dimensions
/// use the existing local tile-scale display convention; physical mass and
/// stored dimensions are never changed by the projection.</summary>
public readonly record struct PhysicalObjectBox(SpatialCoordinate Center,Vector3 Size)
{
    public DetachedAnatomyShape? DetachedAnatomy {get;init;}

    public static PhysicalObjectBox FromDimensions(SpatialCoordinate center,double width,double height,double depth)
        =>new(center,new Vector3(Dimension(width),Dimension(depth),Dimension(height)));

    public static PhysicalObjectBox FromPlaced(PlacedObject placed)
        =>placed.DetachedAnatomy is { } shape
            ?new PhysicalObjectBox(placed.PhysicalPosition??SpatialCoordinate.None,shape.GroundExtent()){DetachedAnatomy=shape}
            :FromDimensions(placed.PhysicalPosition??SpatialCoordinate.None,
                placed.PhysicalWidth,placed.PhysicalHeight,placed.PhysicalDepth);

    private static float Dimension(double value)
        =>double.IsFinite(value)?(float)Math.Clamp(value,.04,.8):.04f;

    public bool TryHit(SpatialCoordinate origin,Vector3 direction,float reach,int size,out float distance)
    {
        distance=0;
        if(!Center.IsValid||!origin.IsValid||!float.IsFinite(reach)||reach<=0||
            !float.IsFinite(direction.LengthSquared())||direction.LengthSquared()<.00001f)return false;
        var relative=PhysicalSight.Difference(origin,Center,size);
        direction=Vector3.Normalize(direction);
        if(DetachedAnatomy is { } anatomy)
        {
            if(anatomy.FirstContact(relative,direction,reach) is not { } t)return false;
            distance=t;return true;
        }
        var delta=direction*reach;
        if(!PhysicalSight.IntersectsBox(relative,delta,-Size/2,Size/2,out var fraction))return false;
        distance=fraction*reach;
        return true;
    }
}
