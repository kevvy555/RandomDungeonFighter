using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Graphics;
using Stride.Rendering;
using Stride.Rendering.Materials;
using Stride.Rendering.Materials.ComputeColors;

namespace ThirdPersonPlatformer.Rendering;

/// <summary>
/// Builds Stride 3D mesh entities from a <see cref="DensityMap"/>.
/// Walkable tiles produce floor, ceiling, and wall quads grouped by tile type and
/// face direction. Each group gets a flat <see cref="ComputeColor"/> material.
/// </summary>
public static class DungeonMeshBuilder
{
    private const float WallHeight = 3f;

    private enum FaceType { Floor, Ceiling, WallNS, WallEW }

    private readonly record struct MaterialKey(VoxelTileType TileType, FaceType Face);

    private sealed class MeshGroup
    {
        public readonly List<VertexPositionNormalTexture> Vertices = [];
        public readonly List<int> Indices = [];
    }

    public static Entity Build(DensityMap map, GraphicsDevice device, Scene scene)
    {
        var groups = new Dictionary<MaterialKey, MeshGroup>();

        for (var ty = 0; ty < map.Height; ty++)
        for (var tx = 0; tx < map.Width; tx++)
        {
            if (map.Sample(tx, ty) >= 0)
                continue;

            var tileType = map.SampleType(tx, ty);
            if (tileType == VoxelTileType.OutsideSphere)
                continue;

            var cx = (float)tx;
            var cz = (float)ty;

            AddQuad(GetGroup(groups, tileType, FaceType.Floor),
                new Vector3(cx, 0, cz), new Vector3(cx + 1, 0, cz),
                new Vector3(cx + 1, 0, cz + 1), new Vector3(cx, 0, cz + 1),
                Vector3.UnitY);

            AddQuad(GetGroup(groups, tileType, FaceType.Ceiling),
                new Vector3(cx, WallHeight, cz + 1), new Vector3(cx + 1, WallHeight, cz + 1),
                new Vector3(cx + 1, WallHeight, cz), new Vector3(cx, WallHeight, cz),
                -Vector3.UnitY);

            if (map.Sample(tx, ty - 1) >= 0)
                AddQuad(GetGroup(groups, tileType, FaceType.WallNS),
                    new Vector3(cx + 1, 0, cz), new Vector3(cx, 0, cz),
                    new Vector3(cx, WallHeight, cz), new Vector3(cx + 1, WallHeight, cz),
                    -Vector3.UnitZ);

            if (map.Sample(tx, ty + 1) >= 0)
                AddQuad(GetGroup(groups, tileType, FaceType.WallNS),
                    new Vector3(cx, 0, cz + 1), new Vector3(cx + 1, 0, cz + 1),
                    new Vector3(cx + 1, WallHeight, cz + 1), new Vector3(cx, WallHeight, cz + 1),
                    Vector3.UnitZ);

            if (map.Sample(tx - 1, ty) >= 0)
                AddQuad(GetGroup(groups, tileType, FaceType.WallEW),
                    new Vector3(cx, 0, cz), new Vector3(cx, 0, cz + 1),
                    new Vector3(cx, WallHeight, cz + 1), new Vector3(cx, WallHeight, cz),
                    -Vector3.UnitX);

            if (map.Sample(tx + 1, ty) >= 0)
                AddQuad(GetGroup(groups, tileType, FaceType.WallEW),
                    new Vector3(cx + 1, 0, cz + 1), new Vector3(cx + 1, 0, cz),
                    new Vector3(cx + 1, WallHeight, cz), new Vector3(cx + 1, WallHeight, cz + 1),
                    Vector3.UnitX);
        }

        if (groups.Count == 0)
            return new Entity("EmptyDungeon");

        var model = new Model();
        foreach (var (key, group) in groups)
        {
            if (group.Vertices.Count == 0)
                continue;

            var meshDraw = CreateMeshDraw(device, group.Vertices, group.Indices);
            model.Add(new Mesh { Draw = meshDraw, MaterialIndex = model.Materials.Count });

            var color = GetGroupColor(key);
            var material = Material.New(device, new MaterialDescriptor
            {
                Attributes =
                {
                    DiffuseModel = new MaterialDiffuseLambertModelFeature(),
                    Diffuse = new MaterialDiffuseMapFeature(new ComputeColor(color)),
                }
            });
            model.Materials.Add(material);
        }

        var entity = new Entity("DungeonMesh");
        entity.Add(new ModelComponent(model));
        return entity;
    }

    private static MeshGroup GetGroup(Dictionary<MaterialKey, MeshGroup> groups, VoxelTileType tileType, FaceType face)
    {
        var key = new MaterialKey(tileType, face);
        if (!groups.TryGetValue(key, out var group))
            groups[key] = group = new MeshGroup();
        return group;
    }

    private static Color4 GetGroupColor(MaterialKey key)
    {
        var c = TileColorMap.GetColor(key.TileType);
        var m = key.Face switch
        {
            FaceType.Floor => 1.0f,
            FaceType.Ceiling => 0.6f,
            FaceType.WallNS => 0.8f,
            FaceType.WallEW => 0.7f,
            _ => 1.0f,
        };
        return new Color4(c.R * m, c.G * m, c.B * m, c.A);
    }

    private static void AddQuad(MeshGroup group, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, Vector3 normal)
    {
        var baseIdx = group.Vertices.Count;
        group.Vertices.Add(new VertexPositionNormalTexture(v0, normal, Vector2.Zero));
        group.Vertices.Add(new VertexPositionNormalTexture(v1, normal, Vector2.Zero));
        group.Vertices.Add(new VertexPositionNormalTexture(v2, normal, Vector2.Zero));
        group.Vertices.Add(new VertexPositionNormalTexture(v3, normal, Vector2.Zero));
        group.Indices.Add(baseIdx);
        group.Indices.Add(baseIdx + 1);
        group.Indices.Add(baseIdx + 2);
        group.Indices.Add(baseIdx);
        group.Indices.Add(baseIdx + 2);
        group.Indices.Add(baseIdx + 3);
    }

    private static MeshDraw CreateMeshDraw(GraphicsDevice device, List<VertexPositionNormalTexture> vertices, List<int> indices)
    {
        var vertexArray = vertices.ToArray();
        var indexArray = indices.ToArray();

        var vertexBuffer = Stride.Graphics.Buffer.Vertex.New(device, vertexArray, GraphicsResourceUsage.Immutable);
        var indexBuffer = Stride.Graphics.Buffer.Index.New(device, indexArray, GraphicsResourceUsage.Immutable);

        return new MeshDraw
        {
            PrimitiveType = PrimitiveType.TriangleList,
            DrawCount = indexArray.Length,
            VertexBuffers = [new VertexBufferBinding(vertexBuffer, VertexPositionNormalTexture.Layout, vertexArray.Length)],
            IndexBuffer = new IndexBufferBinding(indexBuffer, true, indexArray.Length),
        };
    }
}
