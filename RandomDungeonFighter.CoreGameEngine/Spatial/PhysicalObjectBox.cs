using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Shared primitive bounds for portable floor objects. Dimensions
/// use the existing local tile-scale display convention; physical mass and
/// stored dimensions are never changed by the projection.</summary>
public readonly record struct PhysicalObjectBox(SpatialCoordinate Center,Vector3 Size)
{
    public static PhysicalObjectBox FromDimensions(SpatialCoordinate center,double width,double height,double depth)
        =>new(center,new Vector3(Dimension(width),Dimension(depth),Dimension(height)));

    public static PhysicalObjectBox FromPlaced(PlacedObject placed)
        =>FromDimensions(placed.PhysicalPosition??SpatialCoordinate.None,
            placed.PhysicalWidth,placed.PhysicalHeight,placed.PhysicalDepth);

    private static float Dimension(double value)
        =>double.IsFinite(value)?(float)Math.Clamp(value,.04,.8):.04f;

    public bool TryHit(SpatialCoordinate origin,Vector3 direction,float reach,int size,out float distance)
    {
        distance=0;
        if(!Center.IsValid||!origin.IsValid||!float.IsFinite(reach)||reach<=0||
            !float.IsFinite(direction.LengthSquared())||direction.LengthSquared()<.00001f)return false;
        var relative=PhysicalSight.Difference(origin,Center,size);
        var delta=Vector3.Normalize(direction)*reach;
        if(!PhysicalSight.IntersectsBox(relative,delta,-Size/2,Size/2,out var fraction))return false;
        distance=fraction*reach;
        return true;
    }
}
