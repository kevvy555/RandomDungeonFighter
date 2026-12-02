using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

/// <summary>Stable combined reference topology for one global follicle budget.
/// The original independent body meshes and their native bindings are untouched.</summary>
public sealed class BodyHairSurface
{
    private readonly record struct SectionRange(BodySectionId Id,int StartTriangle,int EndTriangle,int VertexCount);
    private readonly SectionRange[] _ranges;
    private readonly HairFollicles _sampler;
    public MorphMesh Reference {get;}

    public BodyHairSurface(UpperBodyGeometry reference)
    {
        var vertices=new List<Vector3>();var indices=new List<int>();var ranges=new List<SectionRange>();
        foreach(var section in reference.Sections)
        {
            var start=indices.Count/3;var offset=vertices.Count;
            vertices.AddRange(section.Mesh.Vertices);
            indices.AddRange(section.Mesh.Indices.Select(i=>i+offset));
            ranges.Add(new(section.Id,start,indices.Count/3,section.Mesh.Vertices.Count));
        }
        _ranges=ranges.ToArray();Reference=new MorphMesh(vertices,indices);
        _sampler=new HairFollicles(Reference);
    }

    public BodyHairRegion Region(int triangle,Vector3 point)
    {
        var section=_ranges.First(r=>triangle>=r.StartTriangle&&triangle<r.EndTriangle).Id;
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
            _=>throw new ArgumentOutOfRangeException(nameof(triangle))
        };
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
            var growth=settings[Region(triangle,p)].Growth;
            return (growth.Density,growth.Length,HairRegion.FullHead);
        },.085f);
    }

    public (Vector3[] Positions,Vector3[] Normals) Pose(UpperBodyGeometry geometry,UpperBodyPose pose)
    {
        var matrices=geometry.Skeleton.SkinMatrices(pose.Rotations(geometry.Skeleton));
        var positions=new List<Vector3>();var normals=new List<Vector3>();
        if(geometry.Sections.Count!=_ranges.Length)throw new ArgumentException("Body topology differs.");
        var offset=0;
        for(var s=0;s<_ranges.Length;s++)
        {
            var range=_ranges[s];var section=geometry.Sections[s];
            if(section.Id!=range.Id||section.Mesh.Vertices.Count!=range.VertexCount||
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
        var (positions,normals)=Pose(geometry,pose);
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
