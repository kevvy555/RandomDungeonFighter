using global::Godot;

namespace MineIT.Godot.GraphicsEngine.Rendering.Terrain;

/// <summary>Engine-thread upload. Preserve every shader-consumed float channel without byte or half-float quantization.</summary>
public static class TerrainMeshUpload
{
    public sealed record Channels(Vector3[] Positions, Vector3[] Normals, Vector2[] Uv,
        Vector2[] Uv2, float[][] Custom, int[] Indices);

    public static Channels Pack(SurfaceChunkMeshFactory.TerrainGeometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        var vertices = geometry.Vertices;
        var custom = Enumerable.Range(0, 4).Select(_ => new float[vertices.Length * 4]).ToArray();
        for (var i = 0; i < vertices.Length; i++)
        {
            var v = vertices[i];
            Write(custom[0], i, v.BiomeBarrenRockForest, v.BiomeWetlandDesert);
            Write(custom[1], i, v.BiomeIceFieldCryogenic, v.BiomeVolcanicLava);
            Write(custom[2], i, v.BiomeAshToxic, v.BiomeSnowTundra);
            Write(custom[3], i, v.BiomeGrasslandRockyOutcrop, v.MaskBeach);
        }
        return new Channels(vertices.Select(v => v.Position).ToArray(),
            vertices.Select(v => v.Normal).ToArray(), vertices.Select(v => v.TextureCoordinate).ToArray(),
            vertices.Select(v => v.MaskSlopeSnow).ToArray(), custom, geometry.Indices);
    }

    private static void Write(float[] target, int index, Vector2 first, Vector2 second)
    {
        var offset = index * 4;
        target[offset] = first.X;
        target[offset + 1] = first.Y;
        target[offset + 2] = second.X;
        target[offset + 3] = second.Y;
    }

    public static ArrayMesh Upload(SurfaceChunkMeshFactory.TerrainGeometry geometry)
    {
        var channels = Pack(geometry);
        var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = channels.Positions;
        arrays[(int)Mesh.ArrayType.Normal] = channels.Normals;
        arrays[(int)Mesh.ArrayType.TexUV] = channels.Uv;
        arrays[(int)Mesh.ArrayType.TexUV2] = channels.Uv2;
        arrays[(int)Mesh.ArrayType.Index] = channels.Indices;

        // Godot's custom array format uses 3 bits per channel, starting at bit 13.
        // RGBAFloat is format 7; custom arrays for float formats are PackedFloat32Array.
        ulong flags = 0;
        for (var i = 0; i < 4; i++)
        {
            arrays[(int)Mesh.ArrayType.Custom0 + i] = channels.Custom[i];
            flags |= (ulong)Mesh.ArrayCustomFormat.RgbaFloat << (13 + i * 3);
        }
        var mesh = new ArrayMesh();
        if (channels.Indices.Length > 0)
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: (Mesh.ArrayFormat)flags);
        return mesh;
    }
}
