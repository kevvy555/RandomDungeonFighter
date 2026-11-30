using Godot;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Seeded visual background. One point mesh, no gameplay positions or per-star nodes.</summary>
public static class StarField
{
    public static Vector3[] Directions(int seed, int count)
    {
        if (count < 0 || count > 100000) throw new ArgumentOutOfRangeException(nameof(count));
        var random = new Random(seed);
        var result = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            var y = (float)(random.NextDouble()*2-1);
            var angle = (float)(random.NextDouble()*Math.Tau);
            var radius = MathF.Sqrt(Math.Max(0,1-y*y));
            result[i] = new Vector3(radius*MathF.Cos(angle),y,radius*MathF.Sin(angle));
        }
        return result;
    }

    public static MeshInstance3D Create(int seed, float radius)
    {
        var vertices = Directions(seed, 2048).Select(d => d*radius).ToArray();
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Points, arrays);
        return new MeshInstance3D
        {
            Name = "Stars", Mesh = mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(.8f,.85f,.95f),
                UsePointSize = true, PointSize = 2
            }
        };
    }
}
