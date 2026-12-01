using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Optional rigid visual/contact geometry of a single detached object.
/// Scalar fields deliberately round-trip with the existing JSON serializer.
/// Component identities are descriptive; they never create inventory objects.</summary>
public sealed record DetachedPartShape(Guid ComponentId,BodyPartType Type,string MaterialId,
    float X,float Y,float Z,float Width,float Height,float Depth,float Qx,float Qy,float Qz,float Qw)
{
    public Vector3 Center()=>new(X,Y,Z);
    public Vector3 Size()=>new(Width,Height,Depth);
    public Quaternion Rotation()=>Quaternion.Normalize(new(Qx,Qy,Qz,Qw));
    public Matrix4x4 Transform()=>Matrix4x4.CreateScale(Size())*
        Matrix4x4.CreateFromQuaternion(Rotation())*Matrix4x4.CreateTranslation(Center());

    public bool IsValid()=>ComponentId!=Guid.Empty&&Enum.IsDefined(Type)&&!string.IsNullOrWhiteSpace(MaterialId)&&
        float.IsFinite(Center().LengthSquared())&&Center().LengthSquared()<=10000&&
        float.IsFinite(Size().LengthSquared())&&Width>0&&Height>0&&Depth>0&&
        Width<=100&&Height<=100&&Depth<=100&&
        float.IsFinite(Qx*Qx+Qy*Qy+Qz*Qz+Qw*Qw)&&
        Math.Abs(Qx*Qx+Qy*Qy+Qz*Qz+Qw*Qw-1)<.001f;
}

public sealed record DetachedAnatomyShape(Guid RootId,float TilesPerMetre,IReadOnlyList<DetachedPartShape> Parts)
{
    public bool IsValid()=>RootId!=Guid.Empty&&float.IsFinite(TilesPerMetre)&&TilesPerMetre>0&&TilesPerMetre<=100&&
        Parts is {Count:>0 and <=512}&&Parts.All(p=>p is not null&&p.IsValid())&&
        Parts.Select(p=>p.ComponentId).Distinct().Count()==Parts.Count&&Parts.Any(p=>p.ComponentId==RootId);

    public void Validate()
    {
        if(!IsValid())throw new InvalidDataException("Invalid detached anatomical geometry.");
    }

    /// <summary>Use the severed root's mesh centre and axes as the anchor.
    /// Already severed descendant branches are not recreated in the new object.</summary>
    public static DetachedAnatomyShape? Capture(CreatureEntity creature,BodyPartComponent root,PhysicalRigSnapshot? beforeCut=null)
    {
        var snapshot=beforeCut??PhysicalRigSnapshot.Create(creature,CreatureRigLayout.Build(creature.BodyParts),null,null);
        var joint=snapshot.Joints.SingleOrDefault(j=>j.Layout.Part.ComponentId==root.ComponentId);
        if(joint is null||!Matrix4x4.Decompose(joint.MeshTransform,out _,out var orientation,out var center))return null;
        var rootFrame=Matrix4x4.CreateFromQuaternion(orientation)*Matrix4x4.CreateTranslation(center);
        if(!Matrix4x4.Invert(rootFrame,out var inverse))return null;
        var included=new HashSet<EntityId>();
        var shapes=new List<DetachedPartShape>();
        foreach(var part in snapshot.Joints)
        {
            var bp=part.Layout.Part;
            if(bp.ComponentId!=root.ComponentId&&
                (bp.IsSevered||part.Layout.ParentId is not { } parent||!included.Contains(parent)))continue;
            if(!Matrix4x4.Decompose(part.MeshTransform*inverse,out var size,out var rotation,out var offset))
                return null;
            rotation=Quaternion.Normalize(rotation);
            shapes.Add(new(bp.ComponentId.Value,bp.PartType,bp.MaterialId.Value,offset.X,offset.Y,offset.Z,
                size.X,size.Y,size.Z,rotation.X,rotation.Y,rotation.Z,rotation.W));
            included.Add(bp.ComponentId);
        }
        var result=new DetachedAnatomyShape(root.ComponentId.Value,snapshot.Scale,shapes.AsReadOnly());
        return result.IsValid()?result:null;
    }

    public static Matrix4x4 GroundRotation()=>Matrix4x4.CreateRotationX(MathF.PI/2);

    /// <summary>Symmetric conservative box about the existing object anchor,
    /// in canonical world tile axes. Used for explicit redrop clearance.</summary>
    public Vector3 GroundExtent()
    {
        var half=Vector3.Zero;
        foreach(var part in Parts)
        {
            var matrix=part.Transform()*GroundRotation();
            for(var x=-1;x<=1;x+=2)
            for(var y=-1;y<=1;y+=2)
            for(var z=-1;z<=1;z+=2)
            {
                var p=Vector3.Transform(new Vector3(x,y,z)*.5f,matrix)*TilesPerMetre;
                half=Vector3.Max(half,Vector3.Abs(new Vector3(p.X,-p.Z,p.Y)));
            }
        }
        return half*2;
    }

    /// <summary>Canonical world ray converted to the same lying primitive
    /// transforms consumed by the renderer; no phantom child inventory.</summary>
    public float? FirstContact(Vector3 relative,Vector3 direction,float reach)
    {
        var origin=new Vector3(relative.X,relative.Z,-relative.Y)/TilesPerMetre;
        var ray=new Vector3(direction.X,direction.Z,-direction.Y)/TilesPerMetre;
        float? nearest=null;
        foreach(var part in Parts)
        {
            if(!Matrix4x4.Invert(part.Transform()*GroundRotation(),out var inverse))continue;
            var d=AnatomicalPartShape.IntersectUnit(part.Type,Vector3.Transform(origin,inverse),
                Vector3.TransformNormal(ray,inverse));
            if(d is { } t&&t<=reach&&(nearest is null||t<nearest))nearest=t;
        }
        return nearest;
    }
}
