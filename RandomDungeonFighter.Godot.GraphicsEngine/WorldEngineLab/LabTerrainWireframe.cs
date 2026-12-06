using Godot;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Explicit triangle-edge display for terrain, including Compatibility renderer.
/// Does not alter collision geometry or the source material.</summary>
public sealed class LabTerrainWireframe
{
    private readonly List<(MeshInstance3D Original,MeshInstance3D Lines,bool WasVisible)> _entries=[];
    public int MeshCount=>_entries.Count;
    public void Apply(Node3D? root,bool enabled)
    {
        Clear();
        if(root is null||!enabled)return;
        foreach(var original in TerrainMeshes(root).ToArray())
        {
            if(original.Mesh is null)continue;
            var faces=original.Mesh.GetFaces();
            if(faces.Length==0)continue;
            var vertices=new Vector3[faces.Length*2];
            for(int i=0;i<faces.Length;i+=3)
            {
                int j=i*2;
                vertices[j]=faces[i];vertices[j+1]=faces[i+1];
                vertices[j+2]=faces[i+1];vertices[j+3]=faces[i+2];
                vertices[j+4]=faces[i+2];vertices[j+5]=faces[i];
            }
            var arrays=new global::Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=vertices;
            var lines=new ArrayMesh();lines.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines,arrays);
            var overlay=new MeshInstance3D {Mesh=lines,Transform=original.Transform,
                MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color("#81dcb3"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded}};
            original.GetParent().AddChild(overlay);
            _entries.Add((original,overlay,original.Visible));original.Visible=false;
        }
    }
    public void Clear()
    {
        foreach(var (original,lines,visible) in _entries)
        {
            if(GodotObject.IsInstanceValid(original))original.Visible=visible;
            if(GodotObject.IsInstanceValid(lines)){lines.GetParent()?.RemoveChild(lines);lines.QueueFree();}
        }
        _entries.Clear();
    }
    private static IEnumerable<MeshInstance3D> TerrainMeshes(Node node)
    {
        if(node is MeshInstance3D mesh&&mesh.IsInGroup("world-lab-terrain"))yield return mesh;
        foreach(var child in node.GetChildren())foreach(var item in TerrainMeshes(child))yield return item;
    }
}
