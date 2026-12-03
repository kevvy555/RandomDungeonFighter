using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>One shared alpha-scissor strand atlas and material per preview/crowd.
/// No material, texture, or node per follicle.</summary>
public sealed class HairMeshAdapter
{
    public StandardMaterial3D Material {get;}
    public HairMeshAdapter()
    {
        using var image=Image.CreateEmpty(128,128,false,Image.Format.Rgba8);
        for(var y=0;y<128;y++)
        for(var x=0;x<128;x++)
        {
            var u=(x+.5f)/128;var v=y/127f;
            var taper=1-.72f*v;
            var a=0f;var highlight=.7f;
            for(var strand=0;strand<15;strand++)
            {
                var center=.5f+((strand+.5f)/15-.5f)*taper+.015f*MathF.Sin(v*7+strand*2.4f);
                var width=.012f*(1-.45f*v);
                var alpha=Math.Clamp(1-Math.Abs(u-center)/width,0,1);
                if(alpha>a){a=alpha;highlight=.7f+.3f*MathF.Sin(strand*2.3f)*MathF.Sin(strand*2.3f);}
            }
            image.SetPixel(x,y,new Color(highlight,highlight,highlight,a));
        }
        image.GenerateMipmaps();
        Material=new StandardMaterial3D
        {
            AlbedoTexture=ImageTexture.CreateFromImage(image),VertexColorUseAsAlbedo=true,
            Transparency=BaseMaterial3D.TransparencyEnum.AlphaScissor,AlphaScissorThreshold=.28f,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=.65f
        };
    }

    public ArrayMesh? Upload(HairCardMesh data)
    {
        if(data.TriangleCount==0)return null;
        var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
        for(var i=0;i<data.Vertices.Length;i++)
        {
            var p=data.Vertices[i];var uv=data.Uvs[i];var c=data.Colours[i];
            surface.SetUV(new Vector2(uv.X,uv.Y));
            surface.SetColor(new Color(c.X,c.Y,c.Z));
            surface.AddVertex(new Vector3(p.X,p.Y,p.Z));
        }
        foreach(var i in data.Indices)surface.AddIndex(i);
        surface.GenerateNormals();
        return surface.Commit();
    }
}
