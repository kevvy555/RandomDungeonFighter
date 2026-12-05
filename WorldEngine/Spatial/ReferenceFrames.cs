using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Spatial;

public enum ReferenceFrameKind { Universe, Galaxy, StarSystem, CelestialBody, MovingObject }

/// <summary>Right-handed orthonormal rotation from child axes into parent axes.</summary>
public readonly record struct FrameRotation(Vector3D X, Vector3D Y, Vector3D Z)
{
    public static FrameRotation Identity => new(new(1,0,0), new(0,1,0), new(0,0,1));
    public Vector3D Apply(Vector3D value) => X * value.X + Y * value.Y + Z * value.Z;
    public Vector3D Inverse(Vector3D value) => new(Vector3D.Dot(value,X), Vector3D.Dot(value,Y), Vector3D.Dot(value,Z));
    public bool IsOrthonormal =>
        Math.Abs(X.LengthSquared()-1) < 1e-10 && Math.Abs(Y.LengthSquared()-1) < 1e-10 &&
        Math.Abs(Z.LengthSquared()-1) < 1e-10 && (Vector3D.Cross(X,Y)-Z).LengthSquared() < 1e-20;
    public static FrameRotation AroundY(double radians)
    {
        var c = Math.Cos(radians); var s = Math.Sin(radians);
        return new(new(c,0,-s),new(0,1,0),new(s,0,c));
    }
}

public sealed record FramePose(MetricPosition OriginInParent, FrameRotation Rotation,
    Vector3D LinearVelocity, Vector3D AngularVelocity);

public sealed record ReferenceFrame(string Id, ReferenceFrameKind Kind, string? ParentId,
    Func<double, FramePose>? PoseAtEpoch);

public readonly record struct FrameMotion(MetricPosition Position, Vector3D Velocity);

/// <summary>Explicit frame tree; epoch is simulation seconds. Same-frame operations retain segmented precision.</summary>
public sealed class ReferenceFrameRegistry
{
    private readonly Dictionary<string, ReferenceFrame> _frames = new(StringComparer.Ordinal);

    public void Add(ReferenceFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentException.ThrowIfNullOrWhiteSpace(frame.Id);
        if (frame.ParentId is null)
        {
            if (_frames.Count != 0 || frame.PoseAtEpoch is not null)
                throw new ArgumentException("Exactly one root without a parent pose is permitted.");
        }
        else if (!_frames.ContainsKey(frame.ParentId) || frame.PoseAtEpoch is null)
            throw new ArgumentException("Parent frame and pose provider required.");
        _frames.Add(frame.Id, frame);
    }

    public FrameMotion Convert(FrameMotion input, string target, double epochSeconds)
    {
        if (!double.IsFinite(epochSeconds)) throw new ArgumentOutOfRangeException(nameof(epochSeconds));
        var source = Get(input.Position.FrameId);
        var dest = Get(target);
        if (source.Id == dest.Id) return input;
        var ancestors = new HashSet<string>(StringComparer.Ordinal);
        for (var p = source; ; p = Get(p.ParentId))
        {
            ancestors.Add(p.Id);
            if (p.ParentId is null) break;
        }
        var down = new Stack<ReferenceFrame>();
        while (!ancestors.Contains(dest.Id))
        {
            down.Push(dest);
            dest = Get(dest.ParentId);
        }
        while (source.Id != dest.Id)
        {
            var pose = Pose(source, epochSeconds);
            var r = pose.Rotation.Apply(input.Position.ToMetres());
            input = new(pose.OriginInParent.Translate(r),
                pose.LinearVelocity + pose.Rotation.Apply(input.Velocity) + Vector3D.Cross(pose.AngularVelocity,r));
            source = Get(source.ParentId);
        }
        while (down.TryPop(out var child))
        {
            var pose = Pose(child, epochSeconds);
            var r = input.Position.RelativeTo(pose.OriginInParent);
            input = new(MetricPosition.FromMetres(child.Id,pose.Rotation.Inverse(r)),
                pose.Rotation.Inverse(input.Velocity-pose.LinearVelocity-Vector3D.Cross(pose.AngularVelocity,r)));
        }
        return input;
    }

    private ReferenceFrame Get(string? id) => id is not null && _frames.TryGetValue(id,out var frame)
        ? frame : throw new ArgumentException("Unknown reference frame.", nameof(id));

    private static FramePose Pose(ReferenceFrame frame, double time)
    {
        var pose = frame.PoseAtEpoch!(time);
        if (pose.OriginInParent.FrameId != frame.ParentId || !pose.Rotation.IsOrthonormal)
            throw new InvalidOperationException("Invalid parent-relative frame pose.");
        return pose;
    }
}
