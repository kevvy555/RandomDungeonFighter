using Godot;
using MineIT.Godot.GraphicsEngine.Rendering.Terrain;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public sealed record BodySurfaceClip(SurfaceChunkMeshFactory.TerrainGeometry Outside,
    IReadOnlyList<BodyVolumeChunk> Owners,
    IReadOnlyDictionary<(BodyVolumeChunk Key,BodyChunkFace Face),List<BoundaryEdge>> Contours,
    TerrainSurfaceVertex[] OriginalBody);

public sealed record BodySurfaceJoin(IReadOnlyList<SurfaceChunkMeshFactory.TerrainGeometry> Outside,
    IReadOnlyDictionary<BodyVolumeChunk,IReadOnlyList<DensityMesh>> Seams,
    IReadOnlyList<BodySurfaceClip> Clips,DensityMesh Original,
    IReadOnlyDictionary<BodyVolumeChunk,DensityMesh> Volumes);

/// <summary>CPU-only clipping of original height triangles against the union of resident
/// body-fixed volume cubes. Exterior face transitions fill only the difference between
/// the original solid and sampled volume solid; internal faces share the halo lattice.
/// Unsupported/degenerate contour arrangements fail rather than publishing holes.</summary>
public static class NativeBodyVolumeSurface
{
    private sealed record Box(BodyVolumeChunk Key,Vector3 Min,BodyChunkFace[] Exterior);
    private readonly record struct Plane(int Axis,float Value,float Sign)
    {
        public float Distance(Vector3 p)=>(Axis==0?p.X-Value:Axis==1?p.Y-Value:p.Z-Value)*Sign;
        public Vector3 Snap(Vector3 p)=>Axis switch{0=>new(Value,p.Y,p.Z),1=>new(p.X,Value,p.Z),_=>new(p.X,p.Y,Value)};
    }

    public static BodySurfaceJoin Build(LabSurfaceBuild surface,LocalPlanetFrame frame,double radius,
        IReadOnlyDictionary<BodyVolumeChunk,DensityMesh> volumes,BodyVolumeEditIndex edits,
        Func<MetricPosition,double> field,CancellationToken token,BodySurfaceJoin? previous=null)
    {
        var bodyOrigin=BodyVolumeChunk.At(frame.Anchor).Origin;
        var boxes=volumes.Keys.Select(key=>new Box(key,WorldLabMesh.Render(key.Origin.RelativeTo(bodyOrigin)),
            BodyChunkFace.All.Where(face=>!volumes.ContainsKey(face.Neighbour(key))).ToArray())).ToArray();
        var contours=boxes.SelectMany(b=>b.Exterior.Select(f=>(b.Key,Face:f))).ToDictionary(x=>x,_=>new List<BoundaryEdge>());
        var clips=new List<BodySurfaceClip>();
        for(int i=0;i<surface.Chunks.Count;i++)
        {
            token.ThrowIfCancellationRequested();
            var chunk=surface.Chunks[i];
            var prior=previous?.Clips[i];
            var source=new LocalPlanetFrame(frame.Anchor.FrameId!,radius,chunk.Centre);
            var body=prior?.OriginalBody??chunk.Mesh.Vertices.Select(v=>ToBody(v,source,bodyOrigin)).ToArray();
            // Conservative per-height-chunk broad phase. A body below the entire
            // height mesh cannot own any of that mesh's triangles.
            var bounds=Bounds.Of(body);
            var nearby=boxes.Where(b=>bounds.Intersects(b.Min)).ToArray();
            var owners=nearby.Select(b=>b.Key).OrderBy(k=>k.X).ThenBy(k=>k.Y).ThenBy(k=>k.Z).ToArray();
            BodySurfaceClip clip;
            if(prior is not null&&prior.Owners.SequenceEqual(owners))clip=prior;
            else
            {
                // Store contours for every face, not just currently exterior
                // faces, so an adjacent cube can retire without re-clipping.
                var local=nearby.SelectMany(b=>BodyChunkFace.All.Select(f=>(b.Key,Face:f)))
                    .ToDictionary(x=>x,_=>new List<BoundaryEdge>());
                var geometry=ClipChunk(body,chunk.Mesh.Indices,nearby,local,frame,bodyOrigin,token);
                clip=new(geometry,owners,local,body);
            }
            clips.Add(clip);
            foreach(var entry in clip.Contours)
                if(contours.TryGetValue(entry.Key,out var edges))edges.AddRange(entry.Value);
        }
        var original=previous?.Original??BuildOriginal(surface,clips,edits.Revision);
        var seams=new Dictionary<BodyVolumeChunk,IReadOnlyList<DensityMesh>>();
        foreach(var box in boxes)
        {
            token.ThrowIfCancellationRequested();
            var volume=volumes[box.Key];
            if(previous is not null&&previous.Volumes.TryGetValue(box.Key,out var oldVolume)&&
                ReferenceEquals(oldVolume.Vertices,volume.Vertices)&&
                BodyChunkFace.All.All(face=>volumes.ContainsKey(face.Neighbour(box.Key))==
                    previous.Volumes.ContainsKey(face.Neighbour(box.Key)))&&
                previous.Seams.TryGetValue(box.Key,out var oldSeams))
            {
                // Original mesh and render frame are unchanged; same cube and
                // neighbour occupancy imply identical original face contours.
                seams.Add(box.Key,oldSeams);continue;
            }
            var list=new List<DensityMesh>();
            foreach(var face in box.Exterior)
            {
                token.ThrowIfCancellationRequested();
                var heightEdges=contours[(box.Key,face)];
                var volumeEdges=VolumeContour(volume,face);
                var a=Reference(face,heightEdges,uv=>OriginalSolid(box.Key,face,uv,bodyOrigin,original,radius));
                var b=Reference(face,volumeEdges,uv=>
                {
                    var p=box.Key.Origin.Translate(face.Point(uv));
                    var d=edits.Apply(p,field(p));return Math.Abs(d)<BodyFaceSeam.Tolerance?null:d<0;
                });
                var seam=BodyFaceSeam.Build(face,a,b,edits.Revision);
                if(seam.Indices.Length>0)list.Add(seam);
            }
            seams.Add(box.Key,list);
        }
        return new(clips.Select(c=>c.Outside).ToArray(),seams,clips,original,volumes);
    }

    private static DensityMesh BuildOriginal(LabSurfaceBuild surface,IReadOnlyList<BodySurfaceClip> clips,long revision)
    {
        var vertices=new List<Vector3D>();var indices=new List<int>();
        for(int i=0;i<clips.Count;i++)
        {
            int offset=vertices.Count;
            vertices.AddRange(clips[i].OriginalBody.Select(v=>Physical(v.Position)));
            indices.AddRange(surface.Chunks[i].Mesh.Indices.Select(n=>n+offset));
        }
        return new(vertices.ToArray(),[],indices.ToArray(),revision);
    }

    private static SurfaceChunkMeshFactory.TerrainGeometry ClipChunk(TerrainSurfaceVertex[] body,int[] indices,Box[] boxes,
        Dictionary<(BodyVolumeChunk Key,BodyChunkFace Face),List<BoundaryEdge>> contours,
        LocalPlanetFrame frame,MetricPosition origin,CancellationToken token)
    {
        if(boxes.Length==0)return new(body.Select(v=>ToLocal(v,frame,origin)).ToArray(),indices);
        var vertices=new List<TerrainSurfaceVertex>();var result=new List<int>();
        for(int i=0;i<indices.Length;i+=3)
        {
            if(i%300==0)token.ThrowIfCancellationRequested();
            List<TerrainSurfaceVertex> triangle=[body[indices[i]],body[indices[i+1]],body[indices[i+2]]];
            var pieces=new List<List<TerrainSurfaceVertex>>{triangle};
            var triangleBounds=Bounds.Of(triangle);
            foreach(var box in boxes)
            {
                if(!triangleBounds.Intersects(box.Min))continue;
                var planes=Planes(box.Min);
                var inner=triangle;
                foreach(var plane in planes){inner=Clip(inner,plane,true);if(inner.Count<3)break;}
                if(inner.Count>=3)
                    foreach(var face in BodyChunkFace.All)
                        for(int k=0;k<inner.Count;k++)
                            Edge(face,Physical(inner[k].Position-box.Min),Physical(inner[(k+1)%inner.Count].Position-box.Min),contours[(box.Key,face)]);
                var remaining=new List<List<TerrainSurfaceVertex>>();
                foreach(var piece in pieces)
                {
                    if(!Bounds.Of(piece).Intersects(box.Min)){remaining.Add(piece);continue;}
                    var cut=piece;
                    foreach(var plane in planes)
                    {
                        var outer=Clip(cut,plane,false);if(outer.Count>=3)remaining.Add(outer);
                        cut=Clip(cut,plane,true);if(cut.Count<3)break;
                    }
                }
                pieces=remaining;
                // Keep collecting original contours even if earlier owners consumed the triangle.
            }
            foreach(var piece in pieces)Triangulate(piece,vertices,result);
        }
        return new(vertices.Select(v=>ToLocal(v,frame,origin)).ToArray(),result.ToArray());
    }

    private readonly record struct Bounds(Vector3 Min,Vector3 Max,bool Valid)
    {
        public static Bounds Of(IEnumerable<TerrainSurfaceVertex> vertices)
        {
            var min=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            bool any=false;
            foreach(var v in vertices)
            {
                var p=v.Position;any=true;
                min=new(Math.Min(min.X,p.X),Math.Min(min.Y,p.Y),Math.Min(min.Z,p.Z));
                max=new(Math.Max(max.X,p.X),Math.Max(max.Y,p.Y),Math.Max(max.Z,p.Z));
            }
            return new(min,max,any);
        }
        public bool Intersects(Vector3 min)
        {
            var max=min+Vector3.One*BodyVolumeChunk.Metres;
            return Valid&&Max.X>=min.X&&Min.X<=max.X&&Max.Y>=min.Y&&Min.Y<=max.Y&&Max.Z>=min.Z&&Min.Z<=max.Z;
        }
    }

    private static Plane[] Planes(Vector3 min)
    {
        var max=min+Vector3.One*BodyVolumeChunk.Metres;
        return [new(0,min.X,1),new(0,max.X,-1),new(1,min.Y,1),new(1,max.Y,-1),new(2,min.Z,1),new(2,max.Z,-1)];
    }

    private static List<TerrainSurfaceVertex> Clip(List<TerrainSurfaceVertex> polygon,Plane plane,bool inside)
    {
        var result=new List<TerrainSurfaceVertex>();if(polygon.Count<3)return result;
        bool Keep(float value)=>inside?value>=0:value<0;
        var a=polygon[^1];var da=plane.Distance(a.Position);
        foreach(var b in polygon)
        {
            var db=plane.Distance(b.Position);
            if(Keep(da)!=Keep(db))
            {
                var v=NativeHybridSurface.Lerp(a,b,da/(da-db));v.Position=plane.Snap(v.Position);result.Add(v);
            }
            if(Keep(db))result.Add(b);a=b;da=db;
        }
        return result;
    }

    private static void Triangulate(List<TerrainSurfaceVertex> polygon,List<TerrainSurfaceVertex> vertices,List<int> indices)
    {
        if(polygon.Count<3)return;
        int start=vertices.Count;vertices.AddRange(polygon);
        for(int i=1;i+1<polygon.Count;i++)
        {
            if((polygon[i].Position-polygon[0].Position).Cross(polygon[i+1].Position-polygon[0].Position).LengthSquared()<1e-12f)continue;
            indices.AddRange([start,start+i,start+i+1]);
        }
    }

    private static void Edge(BodyChunkFace face,Vector3D a,Vector3D b,List<BoundaryEdge> result)
    {
        if(Math.Abs(face.Distance(a))>BodyFaceSeam.Tolerance||Math.Abs(face.Distance(b))>BodyFaceSeam.Tolerance||
            (a-b).LengthSquared()<1e-12)return;
        result.Add(new(face.Project(a),face.Project(b)));
    }

    private static List<BoundaryEdge> VolumeContour(DensityMesh mesh,BodyChunkFace face)
    {
        var result=new List<BoundaryEdge>();
        for(int i=0;i<mesh.Indices.Length;i+=3)for(int k=0;k<3;k++)
            Edge(face,mesh.Vertices[mesh.Indices[i+k]],mesh.Vertices[mesh.Indices[i+(k+1)%3]],result);
        return result;
    }

    private static FaceSolidContour Reference(BodyChunkFace face,List<BoundaryEdge> edges,Func<Vector3D,bool?> sample)
    {
        foreach(int y in new[]{0,16,8,4,12})foreach(int x in new[]{0,16,8,4,12})
        {
            var uv=new Vector3D(x,y,0);
            if(edges.Any(e=>Near(e,uv)))continue;
            if(sample(uv) is bool solid)return new(edges,uv,solid);
        }
        throw new InvalidOperationException("Cannot classify transition face without a valid solid reference.");
    }

    private static bool Near(BoundaryEdge e,Vector3D p)
    {
        var d=e.B-e.A;if(d.LengthSquared()<1e-12)return false;
        var t=Math.Clamp(Vector3D.Dot(p-e.A,d)/d.LengthSquared(),0,1);
        return (p-(e.A+d*t)).Length()<BodyFaceSeam.Tolerance*2;
    }

    private static bool? OriginalSolid(BodyVolumeChunk key,BodyChunkFace face,Vector3D uv,MetricPosition origin,DensityMesh original,double radius)
    {
        var world=key.Origin.Translate(face.Point(uv));var point=world.RelativeTo(origin);
        var up=world.ToMetres().Normalize();
        if(up.LengthSquared()<1e-12)return null;
        var hit=DensityMeshRaycast.Cast(original,point,up,radius);
        if(hit is { } above)return above.Distance<BodyFaceSeam.Tolerance?null:true;
        hit=DensityMeshRaycast.Cast(original,point,up*-1,radius);
        if(hit is { } below)return below.Distance<BodyFaceSeam.Tolerance?null:false;
        return null;
    }

    private static Vector3D Physical(Vector3 p)=>new(p.X,p.Y,p.Z);
    private static TerrainSurfaceVertex ToBody(TerrainSurfaceVertex v,LocalPlanetFrame source,MetricPosition origin)
    {
        v.Position=WorldLabMesh.Render(source.ToWorld(Physical(v.Position)).RelativeTo(origin));
        v.Normal=WorldLabMesh.Render(source.East*v.Normal.X+source.Up*v.Normal.Y+source.North*v.Normal.Z).Normalized();
        return v;
    }
    private static TerrainSurfaceVertex ToLocal(TerrainSurfaceVertex v,LocalPlanetFrame target,MetricPosition origin)
    {
        v.Position=WorldLabMesh.Render(target.ToLocal(origin.Translate(Physical(v.Position))));
        var n=Physical(v.Normal);
        v.Normal=WorldLabMesh.Render(new(Vector3D.Dot(n,target.East),Vector3D.Dot(n,target.Up),Vector3D.Dot(n,target.North))).Normalized();
        return v;
    }
}
