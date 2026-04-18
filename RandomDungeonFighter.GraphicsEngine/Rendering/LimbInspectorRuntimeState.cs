using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Shared helpers for the limb inspector (player debug tooling).
/// </summary>
public static class LimbInspectorPartKinds
{
    public static bool IsOrganType(BodyPartType t) =>
        t is >= BodyPartType.Brain and <= BodyPartType.Stomach;
}

/// <summary>
/// Per-instance rotation/pitch offsets applied on top of the resolved animation pose for the player.
/// Keys match <see cref="AnimationPose"/> entries: <c>(BodyPartType, SideIndex)</c>.
/// </summary>
public sealed class LimbInspectorRuntimeState
{
    private readonly Dictionary<(BodyPartType PartType, int SideIndex), (float Rot, float Pitch)> _offsets = new();

    /// <summary>5 degrees per key press, matching the former arm debug step.</summary>
    public const float StepRadians = (float)(5.0 * Math.PI / 180.0);

    public IReadOnlyDictionary<(BodyPartType PartType, int SideIndex), (float Rot, float Pitch)> Offsets => _offsets;

    /// <summary>
    /// Adds a rotation step to every non-organ body part instance matching <paramref name="selected"/>.
    /// </summary>
    public void StepRotation(BodyPartType? selected, IReadOnlyList<BodyPartComponent> parts, int sign)
    {
        if (selected is null || LimbInspectorPartKinds.IsOrganType(selected.Value))
            return;

        foreach (var p in parts)
        {
            if (p.PartType != selected || p.IsOrgan)
                continue;

            var key = (p.PartType, p.SideIndex);
            _offsets.TryGetValue(key, out var d);
            _offsets[key] = (d.Rot + sign * StepRadians, d.Pitch);
        }
    }

    /// <summary>
    /// Adds a pitch step to every non-organ body part instance matching <paramref name="selected"/>.
    /// </summary>
    public void StepPitch(BodyPartType? selected, IReadOnlyList<BodyPartComponent> parts, int sign)
    {
        if (selected is null || LimbInspectorPartKinds.IsOrganType(selected.Value))
            return;

        foreach (var p in parts)
        {
            if (p.PartType != selected || p.IsOrgan)
                continue;

            var key = (p.PartType, p.SideIndex);
            _offsets.TryGetValue(key, out var d);
            _offsets[key] = (d.Rot, d.Pitch + sign * StepRadians);
        }
    }

    /// <summary>Removes offset entries for all keys matching the selected type.</summary>
    public void ResetSelected(BodyPartType? selected)
    {
        if (selected is null)
            return;

        var toRemove = new List<(BodyPartType, int)>();
        foreach (var key in _offsets.Keys)
        {
            if (key.PartType == selected)
                toRemove.Add(key);
        }

        foreach (var key in toRemove)
            _offsets.Remove(key);
    }

    /// <summary>Clears all inspector offsets.</summary>
    public void ResetAll() => _offsets.Clear();

    /// <summary>Merges stored offsets into the pose for this frame.</summary>
    public void ApplyToPose(AnimationPose pose)
    {
        if (_offsets.Count == 0)
            return;

        foreach (var kvp in _offsets)
        {
            var (type, side) = kvp.Key;
            var (dr, dp) = kvp.Value;
            if (dr == 0f && dp == 0f)
                continue;

            if (!pose.TryGetPartPose(type, side, out var pp))
                continue;

            pose.SetPartPose(type, side, pp.RotationRadians + dr, pp.OffsetX, pp.OffsetY, pp.PitchRadians + dp);
        }
    }
}
