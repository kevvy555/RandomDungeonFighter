using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Read-only mesh picking shares Core's unit shape contact geometry.
/// The inverse-transformed direction is not renormalized.</summary>
public static class AnatomyInspectionRay
{
    private static N Convert(Vector3 v)=>new(v.X,v.Y,v.Z);
    public static float? IntersectUnit(Vector3 origin,Vector3 direction,bool rounded)
        =>AnatomicalPartShape.IntersectUnit(Convert(origin),Convert(direction),rounded);
    public static float? IntersectUnit(Vector3 origin,Vector3 direction,BodyPartType type)
        =>AnatomicalPartShape.IntersectUnit(type,Convert(origin),Convert(direction));
}
