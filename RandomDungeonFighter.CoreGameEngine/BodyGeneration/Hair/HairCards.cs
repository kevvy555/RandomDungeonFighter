using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

public sealed record HairCardMesh(Vector3[] Vertices,Vector2[] Uvs,Vector3[] Colours,int[] Indices)
{
    public int TriangleCount=>Indices.Length/3;
}

/// <summary>One continuous tapered ribbon per guide. No native nodes or per-hair materials.</summary>
public sealed class HairCards
{
    public IReadOnlyList<HairGuide> Guides {get;}
    public HairSettings Settings {get;}
    private readonly int _segments;
    private readonly float _widthScale;
    private readonly bool _headCollision;
    public HairCards(MorphMesh mesh,IReadOnlyList<Vector3> vertices,IEnumerable<HairRoot> roots,HairSettings settings,HairDetail detail,
        float widthScale=1,IReadOnlyList<Vector3>? surfaceNormals=null,bool headCollision=true)
    {
        if(!float.IsFinite(widthScale)||widthScale<=0)throw new ArgumentOutOfRangeException(nameof(widthScale));
        _widthScale=widthScale;_headCollision=headCollision;
        Settings=settings;
        var budget=HairSettings.Budget(detail);
        _segments=budget.Segments;
        var normals=surfaceNormals??mesh.Normals(vertices);
        if(normals.Count!=vertices.Count)throw new ArgumentException("Hair surface normals differ.");
        Guides=Array.AsReadOnly(roots.Take(budget.Cards).Select(root=>new HairGuide(root,root.Position(mesh,vertices),
            root.Normal(mesh,normals),settings,_segments)).ToArray());
    }

    public void Step(float dt,Vector3 acceleration,int limit=20)
    {
        if(limit<0)throw new ArgumentOutOfRangeException(nameof(limit));
        foreach(var guide in Guides.Take(limit))guide.Step(dt,Settings.Stiffness,acceleration,_headCollision?new Vector3(.69f,.96f,.65f):null);
    }

    public HairCardMesh Build()
    {
        var vertices=new Vector3[Guides.Count*(_segments+1)*2];
        var uv=new Vector2[vertices.Length];var colours=new Vector3[vertices.Length];
        var indices=new int[Guides.Count*_segments*6];
        var vi=0;var ii=0;
        foreach(var guide in Guides)
        {
            var start=vi;
            var width=(.025f+.075f*Settings.Thickness)*(.7f+guide.Root.Width*.6f)*_widthScale;
            if(guide.Root.Region==HairRegion.Brows)width*=.55f;
            var shade=1+(guide.Root.Shade-.5f)*Settings.Variation*.9f;
            var colour=Vector3.Clamp(Settings.Colour*shade,Vector3.Zero,Vector3.One);
            var rootNormal=HairGuide.Unit(guide.Rest[1]-guide.Rest[0],Vector3.UnitY);
            for(var i=0;i<=_segments;i++)
            {
                var t=i/(float)_segments;
                var tangent=guide.Points[Math.Min(i+1,_segments)]-guide.Points[Math.Max(i-1,0)];
                var across=HairGuide.Unit(Vector3.Cross(tangent,rootNormal),HairGuide.Unit(Vector3.Cross(tangent,Vector3.UnitZ),Vector3.UnitX));
                // Stable orientation at the root, tapered to a nondegenerate tip.
                var w=width*(1-.87f*t)*.5f;
                vertices[vi]=guide.Points[i]-across*w;vertices[vi+1]=guide.Points[i]+across*w;
                uv[vi]=new(0,t);uv[vi+1]=new(1,t);
                colours[vi]=colours[vi+1]=colour;vi+=2;
                if(i==_segments)continue;
                var a=start+i*2;
                indices[ii++]=a;indices[ii++]=a+2;indices[ii++]=a+1;
                indices[ii++]=a+1;indices[ii++]=a+2;indices[ii++]=a+3;
            }
        }
        return new(vertices,uv,colours,indices);
    }
}
