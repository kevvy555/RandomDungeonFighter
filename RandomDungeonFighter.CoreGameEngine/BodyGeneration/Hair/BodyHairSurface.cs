using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

/// <summary>Stable combined reference topology for one global follicle budget.
/// The original independent body meshes and their native bindings are untouched.</summary>
public sealed class BodyHairSurface
{
    private readonly record struct SectionRange(int Id,string Name,int StartTriangle,int EndTriangle,int VertexCount);
    private readonly SectionRange[] _ranges;
    private readonly HairFollicles _sampler;
    private readonly IndexedBodySkeleton _skeleton;
    private readonly bool _spider;
    public MorphMesh Reference {get;}

    public BodyHairSurface(UpperBodyGeometry reference):this(reference.Skeleton.Indexed,
        reference.Sections.Select(IndexedBodySection.FromHumanoid).ToArray(),false){}

    public BodyHairSurface(ArachnidGeometry reference):this(reference.Geometry.Skeleton,reference.Geometry.Sections,true){}

    public BodyHairSurface(CreatureGeometry reference,bool spider):this(reference.Skeleton,reference.Sections,spider){}

    private BodyHairSurface(IndexedBodySkeleton skeleton,IReadOnlyList<IndexedBodySection> sections,bool spider)
    {
        _skeleton=skeleton;_spider=spider;
        var vertices=new List<Vector3>();var indices=new List<int>();var ranges=new List<SectionRange>();
        foreach(var section in sections)
        {
            var start=indices.Count/3;var offset=vertices.Count;
            vertices.AddRange(section.Mesh.Vertices);
            indices.AddRange(section.Mesh.Indices.Select(i=>i+offset));
            ranges.Add(new(section.Index,section.Name,start,indices.Count/3,section.Mesh.Vertices.Count));
        }
        _ranges=ranges.ToArray();Reference=new MorphMesh(vertices,indices);
        _sampler=new HairFollicles(Reference);
    }

    public BodyHairRegion Region(int triangle,Vector3 point)
    {
        var range=_ranges.First(r=>triangle>=r.StartTriangle&&triangle<r.EndTriangle);
        if(_spider)return SpiderRegion(range.Name);
        if(range.Name=="Head")return BodyHairRegion.HumanoidHead;
        if(range.Name.StartsWith("Tail_",StringComparison.Ordinal))return BodyHairRegion.HumanoidTail;
        var section=(BodySectionId)range.Id;
        return section switch
        {
            BodySectionId.Neck=>BodyHairRegion.Neck,
            BodySectionId.Torso=>TorsoRegion(point),
            BodySectionId.LeftUpperArm=>ArmRegion(point,true),
            BodySectionId.RightUpperArm=>ArmRegion(point,false),
            BodySectionId.LeftForearm=>BodyHairRegion.LeftForearm,
            BodySectionId.RightForearm=>BodyHairRegion.RightForearm,
            BodySectionId.LeftHand=>BodyHairRegion.LeftHand,
            BodySectionId.RightHand=>BodyHairRegion.RightHand,
            BodySectionId.Pelvis=>point.Z<0?(point.X>=0?BodyHairRegion.LeftButtock:BodyHairRegion.RightButtock):
                (point.X>=0?BodyHairRegion.LeftHip:BodyHairRegion.RightHip),
            BodySectionId.LeftThigh or BodySectionId.LeftShin or BodySectionId.LeftFoot=>LegRegion(section,point,true),
            BodySectionId.RightThigh or BodySectionId.RightShin or BodySectionId.RightFoot=>LegRegion(section,point,false),
            _=>throw new ArgumentOutOfRangeException(nameof(triangle))
        };
    }

    private static BodyHairRegion SpiderRegion(string name)
    {
        if(name=="Carapace")return BodyHairRegion.SpiderCarapace;
        if(name=="Abdomen")return BodyHairRegion.SpiderAbdomen;
        if(name=="Pedicel")return BodyHairRegion.SpiderPedicel;
        foreach(var side in new[]{"Left","Right"})
        {
            var prefix=side+"Leg";
            if(!name.StartsWith(prefix,StringComparison.Ordinal))continue;
            var number=name[prefix.Length]-'1';
            return (BodyHairRegion)((int)BodyHairRegion.SpiderLeftLeg1+number*2+(side=="Right"?1:0));
        }
        return BodyHairRegion.SpiderFace;
    }

    private BodyHairRegion LegRegion(BodySectionId section,Vector3 p,bool left)
    {
        var hip=_skeleton.Bones[(int)(left?BodyBoneId.LeftFemur:BodyBoneId.RightFemur)].Pivot;
        var knee=_skeleton.Bones[(int)(left?BodyBoneId.LeftTibia:BodyBoneId.RightTibia)].Pivot;
        var ankle=_skeleton.Bones[(int)(left?BodyBoneId.LeftFoot:BodyBoneId.RightFoot)].Pivot;
        if(section is BodySectionId.LeftFoot or BodySectionId.RightFoot)
            return p.Z>ankle.Z+.175f?(left?BodyHairRegion.LeftToes:BodyHairRegion.RightToes):
                (left?BodyHairRegion.LeftFoot:BodyHairRegion.RightFoot);
        if(MathF.Abs(p.Y-knee.Y)<.055f)return left?BodyHairRegion.LeftKnee:BodyHairRegion.RightKnee;
        if(section is BodySectionId.LeftThigh or BodySectionId.RightThigh)
            return p.Y>(hip.Y+knee.Y)*.5f?(left?BodyHairRegion.LeftUpperThigh:BodyHairRegion.RightUpperThigh):
                (left?BodyHairRegion.LeftLowerThigh:BodyHairRegion.RightLowerThigh);
        if(p.Y<ankle.Y+.06f)return left?BodyHairRegion.LeftAnkle:BodyHairRegion.RightAnkle;
        var t=Math.Clamp((p.Y-knee.Y)/(ankle.Y-knee.Y),0,1);
        return p.Z<Vector3.Lerp(knee,ankle,t).Z?(left?BodyHairRegion.LeftCalf:BodyHairRegion.RightCalf):
            (left?BodyHairRegion.LeftShin:BodyHairRegion.RightShin);
    }

    private static BodyHairRegion TorsoRegion(Vector3 p)
    {
        if(MathF.Abs(p.X)>.155f&&p.Y>.40f)
            return p.X>0?BodyHairRegion.LeftShoulder:BodyHairRegion.RightShoulder;
        if(MathF.Abs(p.X)>.15f&&p.Y>.32f&&p.Y<.40f)
            return p.X>0?BodyHairRegion.LeftArmpit:BodyHairRegion.RightArmpit;
        return p.Z>=0?(p.Y>.30f?BodyHairRegion.Chest:BodyHairRegion.Abdomen):
            (p.Y>.30f?BodyHairRegion.UpperBack:BodyHairRegion.LowerBack);
    }

    private static BodyHairRegion ArmRegion(Vector3 p,bool left)
        =>p.Y>.40f?(left?BodyHairRegion.LeftShoulder:BodyHairRegion.RightShoulder):
            p.Y>.34f&&MathF.Abs(p.X)<.23f?(left?BodyHairRegion.LeftArmpit:BodyHairRegion.RightArmpit):
            left?BodyHairRegion.LeftUpperArm:BodyHairRegion.RightUpperArm;

    public HairRoot[] Roots(BodyHairSettings settings,HairDetail detail)
    {
        if(settings.Hairless)return [];
        return _sampler.GenerateSurface(settings.Seed,detail,(triangle,p)=>
        {
            var range=_ranges.First(r=>triangle>=r.StartTriangle&&triangle<r.EndTriangle);
            if(range.Name.StartsWith("Eye_",StringComparison.Ordinal)||range.Name is "Horns" or "Claws" or "Fangs" or "Tusks" or "Spikes" or "Plates")return (0f,0f,HairRegion.FullHead);
            var growth=settings[Region(triangle,p)].Growth;
            return (growth.Density,growth.Length,HairRegion.FullHead);
        },.085f);
    }

    public (Vector3[] Positions,Vector3[] Normals) Pose(UpperBodyGeometry geometry,UpperBodyPose pose)
    {
        return PoseSections(geometry.Sections.Select(IndexedBodySection.FromHumanoid).ToArray(),
            geometry.Skeleton.SkinMatrices(pose.Rotations(geometry.Skeleton)));
    }

    public (Vector3[] Positions,Vector3[] Normals) Pose(ArachnidGeometry geometry,IReadOnlyDictionary<int,Quaternion> rotations)
        =>PoseSections(geometry.Geometry.Sections,geometry.Geometry.Skeleton.SkinMatrices(rotations));

    public (Vector3[] Positions,Vector3[] Normals) Pose(CreatureGeometry geometry,IReadOnlyDictionary<int,Quaternion> rotations)
        =>PoseSections(geometry.Sections,geometry.Skeleton.SkinMatrices(rotations));

    public IReadOnlyList<HairCards> Cards(CreatureGeometry geometry,IReadOnlyDictionary<int,Quaternion> rotations,
        IReadOnlyList<HairRoot> roots,BodyHairSettings settings,HairDetail detail)
        =>roots.Count==0?[]:BuildCards(Pose(geometry,rotations),roots,settings,detail);

    private (Vector3[] Positions,Vector3[] Normals) PoseSections(IReadOnlyList<IndexedBodySection> sections,IReadOnlyList<Matrix4x4> matrices)
    {
        var positions=new List<Vector3>();var normals=new List<Vector3>();
        if(sections.Count!=_ranges.Length)throw new ArgumentException("Body topology differs.");
        var offset=0;
        for(var s=0;s<_ranges.Length;s++)
        {
            var range=_ranges[s];var section=sections[s];
            if(section.Index!=range.Id||section.Name!=range.Name||section.Mesh.Vertices.Count!=range.VertexCount||
                section.Mesh.TriangleCount!=range.EndTriangle-range.StartTriangle)
                throw new ArgumentException("Body topology differs.");
            for(var i=0;i<section.Mesh.Indices.Count;i++)
                if(section.Mesh.Indices[i]+offset!=Reference.Indices[range.StartTriangle*3+i])
                    throw new ArgumentException("Body index topology differs.");
            for(var i=0;i<section.Mesh.Vertices.Count;i++)
            {
                positions.Add(section.Weights[i].Position(section.Mesh.Vertices[i],matrices));
                normals.Add(section.Weights[i].Normal(section.Normals[i],matrices));
            }
            offset+=section.Mesh.Vertices.Count;
        }
        return (positions.ToArray(),normals.ToArray());
    }

    public IReadOnlyList<HairCards> Cards(UpperBodyGeometry geometry,UpperBodyPose pose,
        IReadOnlyList<HairRoot> roots,BodyHairSettings settings,HairDetail detail)
    {
        if(roots.Count==0)return [];
        return BuildCards(Pose(geometry,pose),roots,settings,detail);
    }

    public IReadOnlyList<HairCards> Cards(ArachnidGeometry geometry,IReadOnlyDictionary<int,Quaternion> rotations,
        IReadOnlyList<HairRoot> roots,BodyHairSettings settings,HairDetail detail)
        =>roots.Count==0?[]:BuildCards(Pose(geometry,rotations),roots,settings,detail);

    private IReadOnlyList<HairCards> BuildCards((Vector3[] Positions,Vector3[] Normals) posed,
        IReadOnlyList<HairRoot> roots,BodyHairSettings settings,HairDetail detail)
    {
        var (positions,normals)=posed;
        return roots.GroupBy(r=>Region(r.Triangle,r.Position(Reference,Reference.Vertices)))
            .OrderBy(g=>g.Key).Select(g=>new HairCards(Reference,positions,g,
                settings[g.Key].GuideSettings(settings.Seed),detail,.085f,normals,false)).ToArray();
    }

    public static HairCardMesh Combine(IEnumerable<HairCards> groups)
    {
        var vertices=new List<Vector3>();var uv=new List<Vector2>();
        var colours=new List<Vector3>();var indices=new List<int>();
        foreach(var group in groups)
        {
            var mesh=group.Build();var offset=vertices.Count;
            vertices.AddRange(mesh.Vertices);uv.AddRange(mesh.Uvs);colours.AddRange(mesh.Colours);
            indices.AddRange(mesh.Indices.Select(i=>i+offset));
        }
        return new(vertices.ToArray(),uv.ToArray(),colours.ToArray(),indices.ToArray());
    }
}
