using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Engine-independent rest geometry for the primitive visual rig, in metres.
/// Coordinates use X right, Y up, Z forward; parent-relative pivots preserve attachment.</summary>
public sealed record RigPart(BodyPartComponent Part, EntityId? ParentId, Vector3 Pivot,
    Vector3 MeshCenter, Vector3 Size, int PoseIndex)
{
    public BodyPartAttachment? StableAttachment { get; init; }
}

public sealed class CreatureRigLayout
{
    public IReadOnlyList<RigPart> Parts { get; }
    public Vector3 BoundsCenter { get; }
    public float LargestExtent { get; }
    public Vector3 BoundsSize { get; }

    private CreatureRigLayout(List<RigPart> parts)
    {
        Parts = parts;
        var centers = new Dictionary<EntityId, Vector3>();
        var minimum = new Vector3(float.PositiveInfinity);
        var maximum = new Vector3(float.NegativeInfinity);
        foreach (var p in parts)
        {
            var pivot = p.Pivot + (p.ParentId is { } id ? centers[id] : Vector3.Zero);
            centers.Add(p.Part.ComponentId, pivot);
            var center = pivot + p.MeshCenter;
            minimum = Vector3.Min(minimum, center - p.Size / 2);
            maximum = Vector3.Max(maximum, center + p.Size / 2);
        }
        if (parts.Count == 0) return;
        BoundsCenter = (minimum + maximum) / 2;
        BoundsSize = maximum - minimum;
        LargestExtent = Math.Max(BoundsSize.X, Math.Max(BoundsSize.Y, BoundsSize.Z));
    }

    public static CreatureRigLayout Build(IReadOnlyList<BodyPartComponent> anatomy)
    {
        ArgumentNullException.ThrowIfNull(anatomy);
        var external = anatomy.Where(p => !p.IsOrgan).ToArray();
        var groups = external.GroupBy(p => p.PartType).ToDictionary(g => g.Key, g => g.ToArray());
        var result = new List<RigPart>(external.Length);
        // Process parents before descendants, including absent and severed parent records.
        foreach (var type in groups.Keys.OrderBy(Depth))
        {
            var group = groups[type];
            var hasUniqueSides = group.All(p => p.HasKnownSideIndex && p.SideIndex >= 0 && p.SideIndex < Math.Max(64, group.Length)) &&
                group.Select(p => p.SideIndex).Distinct().Count() == group.Length;
            var parents = group.Select((part, index) => ResolveParent(part, index, group.Length, external, result)).ToArray();
            for (var index = 0; index < group.Length; index++)
            {
                var part = group[index];
                var parent = parents[index];
                var size = new Vector3(Dimension(part.Width), Dimension(part.Height), Dimension(part.Depth));
                var siblings = Enumerable.Range(0, group.Length).Where(i => ReferenceEquals(parents[i], parent)).ToArray();
                var siblingIndex = Array.IndexOf(siblings, index);
                var localIndex = hasUniqueSides ? part.SideIndex : siblingIndex;
                var slotCount = hasUniqueSides ? Math.Max(group.Length, group.Max(p => p.SideIndex) + 1) : siblings.Length;
                var stable = part.Attachment ?? new BodyPartAttachment(parent?.Part.ComponentId.Value,
                    hasUniqueSides ? part.SideIndex : index,localIndex,slotCount,siblingIndex,siblings.Length);
                if(!stable.IsValid)throw new InvalidDataException("Invalid external anatomical attachment.");
                var pivot = parent is null ? new Vector3(stable.PoseIndex * size.X, 0, 0)
                    : Attachment(part.PartType, stable.LateralIndex, stable.LateralCount, parent, size,
                        stable.SiblingIndex, stable.SiblingCount);
                var mesh = MeshOffset(type, size);
                result.Add(new RigPart(part, parent?.Part.ComponentId, pivot, mesh, size, stable.PoseIndex)
                    {StableAttachment=stable});
            }
        }
        return new CreatureRigLayout(result);
    }

    /// <summary>Resolve detached branches from current anatomy, even when a pose
    /// was sampled before a severance. Descendants do not acquire separate wounds.</summary>
    public HashSet<EntityId> GetDetachedPartIds()
    {
        var detached = new HashSet<EntityId>();
        foreach (var part in Parts)
            if (part.Part.IsSevered || part.Part.Attachment?.ParentId is not null&&part.ParentId is null ||
                part.ParentId is { } parent && detached.Contains(parent))
                detached.Add(part.Part.ComponentId);
        return detached;
    }

    private static int Depth(BodyPartType type)
    {
        var depth = 0;
        while (AnatomicalHierarchy.GetParentType(type) is { } parent)
        {
            depth++;
            type = parent;
        }
        return depth;
    }

    private static RigPart? ResolveParent(BodyPartComponent part, int index, int count,
        BodyPartComponent[] source, List<RigPart> built)
    {
        if (AnatomicalHierarchy.GetParentType(part.PartType) is not { } type) return null;
        var parents = built.Where(p => p.Part.PartType == type).ToArray();
        if(part.Attachment is { } explicitAttachment)
            return parents.FirstOrDefault(p=>p.Part.ComponentId.Value==explicitAttachment.ParentId);
        if (parents.Length == 0) return null;
        // A known missing counterpart must not attach to the opposite limb.
        if (part.PartType is BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.LowerLeg or BodyPartType.Foot &&
            part.HasKnownSideIndex && parents.All(p => p.Part.HasKnownSideIndex))
        {
            var exact = parents.Where(p => p.Part.SideIndex == part.SideIndex).Take(2).ToArray();
            return exact.Length == 1 ? exact[0] : null;
        }
        if (type == BodyPartType.Head && parents.Length == 1) return parents[0];
        if (type == BodyPartType.Head)
        {
            // SpeciesBodyGenerator emits each head immediately followed by its sub-parts.
            var sourceIndex = Array.IndexOf(source, part);
            for (var i = sourceIndex - 1; i >= 0; i--)
                if (source[i].PartType == type)
                    return parents.First(p => p.Part.ComponentId == source[i].ComponentId);
        }
        if (part.PartType is BodyPartType.Finger or BodyPartType.Toe)
        {
            // Existing flat definitions group digits by side parity. Distribute
            // each side across the matching hands/feet without sharing an ID.
            var side = part.HasKnownSideIndex ? part.SideIndex % 2 : index % 2;
            var sameSide = parents.Where(p => p.PoseIndex % 2 == side).OrderBy(p => p.PoseIndex).ToArray();
            if (sameSide.Length > 0)
                return sameSide[Math.Min(sameSide.Length - 1, (index / 2) * sameSide.Length / Math.Max(1, (count + 1) / 2))];
            if (part.HasKnownSideIndex && parents.All(p => p.Part.HasKnownSideIndex))
                return null;
        }
        if (parents.Length == 1) return parents[0];
        var matches = parents.Where(p => part.HasKnownSideIndex && p.Part.HasKnownSideIndex &&
            p.Part.SideIndex == part.SideIndex).ToArray();
        return matches.Length == 1 ? matches[0] : parents[Math.Min(parents.Length - 1, index * parents.Length / count)];
    }

    private static Vector3 MeshOffset(BodyPartType type, Vector3 size) => type switch
    {
        BodyPartType.UpperArm or BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.Finger or
        BodyPartType.UpperLeg or BodyPartType.LowerLeg => new Vector3(0, -size.Y / 2, 0),
        BodyPartType.Head => new Vector3(0, size.Y / 2, 0),
        BodyPartType.Foot => new Vector3(0, -size.Y / 2, size.Z / 4),
        BodyPartType.Tail => new Vector3(0, 0, -size.Z / 2),
        _ => Vector3.Zero
    };

    private static Vector3 Attachment(BodyPartType type, int index, int count, RigPart parent, Vector3 size,
        int siblingIndex, int siblingCount)
    {
        var p = parent.Size;
        var sign = index % 2 == 0 ? 1f : -1f; // anatomical left viewed from behind
        var spread = (index / 2 - (Math.Max(1, (count + 1) / 2) - 1) / 2f);
        var lateral = count == 1 ? 0 : (index - (count - 1) / 2f);
        return type switch
        {
            BodyPartType.Head => new Vector3(lateral * size.X * 1.1f, p.Y * .44f, 0),
            BodyPartType.Shoulder or BodyPartType.UpperArm => new Vector3(sign * (p.X * .38f + size.X * .1f),
                p.Y * .35f, spread * Math.Max(p.Z, size.Z)),
            BodyPartType.UpperLeg => new Vector3(sign * p.X * .23f, -p.Y * .46f, spread * Math.Max(p.Z, size.Z)),
            BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.LowerLeg or BodyPartType.Foot =>
                parent.MeshCenter + new Vector3(0, -p.Y / 2 + JointOverlap(p.Y,size.Y), 0),
            BodyPartType.Finger => parent.MeshCenter + new Vector3(DigitOffset(siblingIndex, siblingCount, p.X), -p.Y / 2 + JointOverlap(p.Y,size.Y), 0),
            BodyPartType.Toe => parent.MeshCenter + new Vector3(DigitOffset(siblingIndex, siblingCount, p.X), -p.Y*.12f, p.Z*.38f),
            BodyPartType.Eye => parent.MeshCenter + new Vector3(sign * p.X * .23f, p.Y * .1f, p.Z * .43f),
            BodyPartType.Ear => parent.MeshCenter + new Vector3(sign * (p.X*.45f+size.X*.1f), 0, 0),
            BodyPartType.Nose or BodyPartType.Mandible => parent.MeshCenter + new Vector3(0, -p.Y * .15f, p.Z*.46f+size.Z*.15f),
            BodyPartType.Antenna => parent.MeshCenter + new Vector3(sign * p.X * .3f, p.Y / 2, 0),
            BodyPartType.Wing => new Vector3(sign * (p.X + size.X) / 2, p.Y * .25f, -p.Z / 2),
            BodyPartType.Tail => new Vector3(lateral * size.X, -p.Y * .3f, -p.Z / 2),
            _ => parent.MeshCenter
        };
    }

    // Small fixed overlap at the joint, not animated scaling or translation.
    private static float JointOverlap(float parentLength,float childLength)
        =>Math.Min(parentLength,childLength)*.08f;

    private static float DigitOffset(int index, int count, float parentWidth)
        => (index - (count - 1) / 2f) * parentWidth / Math.Max(1, count);

    private static float Dimension(double value) => double.IsFinite(value) && value > 0
        ? (float)Math.Clamp(value, .001, 100) : .001f;
}
