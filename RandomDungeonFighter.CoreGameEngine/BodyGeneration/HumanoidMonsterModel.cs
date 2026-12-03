using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public sealed record HumanoidMonsterParameters(UpperBodyParameters Body,HeadParameters Head,
    FantasyHumanoidMorph Shape,HumanoidAnatomy Anatomy,HumanoidAttachments Attachments,
    CreatureVisualSettings Surface,CreatureGenerationIdentity Identity)
{
    public static HumanoidMonsterParameters Human=>new(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral},
        HeadParameters.Neutral,FantasyHumanoidMorph.Neutral,HumanoidAnatomy.Human,HumanoidAttachments.None,
        CreatureVisualSettings.Default,new CreatureGenerationIdentity(42));

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Body);ArgumentNullException.ThrowIfNull(Shape);
        ArgumentNullException.ThrowIfNull(Anatomy);ArgumentNullException.ThrowIfNull(Attachments);
        ArgumentNullException.ThrowIfNull(Surface);ArgumentNullException.ThrowIfNull(Identity);
        Head.Validate();Shape.Validate();Anatomy.Validate();Attachments.Validate();Identity.Validate();
        if(Anatomy.Profile==HumanoidMorphologyProfile.Human&&Shape!=FantasyHumanoidMorph.Neutral)
            throw new ArgumentException("Extended morphology requires the fantasy profile.");
    }
}

public sealed record HumanoidMonsterGeometry(PreparedCreatureSurface Surface,HumanoidAnatomy Anatomy,
    CreatureGenerationIdentity Identity)
{
    public CreatureGeometry Geometry=>Surface.Geometry;

    public IReadOnlyDictionary<int,Quaternion> Rotations(UpperBodyPose pose,float tailSwing=0,float toeFlex=0)
    {
        ArmPoseParameters.Limit(tailSwing,-45,45);ArmPoseParameters.Limit(toeFlex,-35,35);
        var rotations=pose.IndexedRotations(Geometry.Skeleton).ToDictionary(p=>p.Key,p=>p.Value);
        foreach(var bone in Geometry.Skeleton.Bones)
        {
            if(bone.Name.StartsWith("Tail_",StringComparison.Ordinal))
                rotations[bone.Index]=Quaternion.CreateFromAxisAngle(Vector3.UnitY,tailSwing*MathF.PI/180*.28f);
            else if(bone.Name.EndsWith("ToeSupport",StringComparison.Ordinal))
                rotations[bone.Index]=Quaternion.CreateFromAxisAngle(Vector3.UnitX,toeFlex*MathF.PI/180);
        }
        return rotations;
    }
}

/// <summary>One opt-in extended humanoid path over the existing body/head
/// generators. Bakes the skin first, then resolves attached anatomy against
/// that final geometry. Default legacy preview remains available unchanged.</summary>
public sealed class HumanoidMonsterModel
{
    private readonly UpperBodyModel _body=new();
    private readonly HeadMorphModel _head=new(OvalHeadGenerator.Create(),HeadLandmarks.Default);

    private readonly CreatureGenerationCache<HumanoidMonsterGeometry> _cache=new(
        g=>g.Geometry.Sections.Sum(s=>(long)s.Mesh.Vertices.Count));
    public CreatureCacheMetrics CacheMetrics=>_cache.Metrics;

    public HumanoidMonsterGeometry Generate(HumanoidMonsterParameters parameters)
        =>Generate(parameters,_head,true);

    public HumanoidMonsterGeometry Generate(HumanoidMonsterParameters p,HeadMorphModel head,bool eyes)
    {
        ArgumentNullException.ThrowIfNull(p);ArgumentNullException.ThrowIfNull(head);p.Validate();
        // Noncanonical imported topology is handled by the unchanged legacy
        // preview; only canonical oval sources share this cache.
        if(head.Imported)throw new ArgumentException("Extended geometry requires the procedural head.");
        if(!ReferenceEquals(head.Source,_head.Source)&&
            (!head.Source.Vertices.SequenceEqual(_head.Source.Vertices)||!head.Source.Indices.SequenceEqual(_head.Source.Indices)||
             !head.Source.Uvs.SequenceEqual(_head.Source.Uvs)))
            return Build(p,head,eyes);
        return _cache.GetOrCreate(CreatureGenerationKey.Humanoid(p,head.Landmarks,eyes),()=>Build(p,head,eyes));
    }

    private HumanoidMonsterGeometry Build(HumanoidMonsterParameters p,HeadMorphModel head,bool eyes)
    {
        var body=_body.Generate(p.Body with {Lower=p.Body.Lower??LowerBodyParameters.Neutral,Anatomy=p.Anatomy});
        var geometry=HumanoidCreatureGeometry.Create(body,head,p.Head,eyes);
        geometry=FantasyHumanoidShape.Apply(geometry,p.Shape);
        geometry=HumanoidCreatureGeometry.AddDigitigradeJoints(geometry,p.Anatomy);
        var baked=CreatureSurfaceBaker.Bake(geometry,p.Surface.Noise);
        var decorated=HumanoidAttachmentGenerator.Append(baked.Geometry,p.Attachments,
            p.Identity.Seed(CreatureSeedStream.Attachments),p.Anatomy);
        if(!ReferenceEquals(decorated,baked.Geometry))
        {
            // Do not re-displace the skin when preparing attached anatomy.
            var fields=baked.Fields.ToDictionary(entry=>entry.Key,entry=>entry.Value);
            var names=decorated.Sections.Where(s=>!fields.ContainsKey(s.Index)).Select(s=>s.Name).ToHashSet(StringComparer.Ordinal);
            var layers=p.Surface.Noise.Layers.Where(l=>l.Region!="*"&&names.Any(l.Matches)).ToArray();
            if(p.Surface.Noise.Enabled&&layers.Length>0)
            {
                var attachmentBake=CreatureSurfaceBaker.Bake(decorated,new SurfaceNoiseSettings(true,layers,p.Surface.Noise.ProtectJoints));
                decorated=attachmentBake.Geometry;
                foreach(var s in decorated.Sections.Where(s=>names.Contains(s.Name)))fields[s.Index]=attachmentBake.Fields[s.Index];
            }
            baked=baked with {Geometry=decorated,Fields=new System.Collections.ObjectModel.ReadOnlyDictionary<int,BakedSurfaceSection>(fields)};
        }
        return new(CreatureSurfaceMaterials.Prepare(baked,p.Surface),p.Anatomy,p.Identity);
    }
}
