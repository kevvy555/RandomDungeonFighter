namespace RandomDungeonFighter.CoreGameEngine.Animation;

using RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// Manages multiple animation layers and produces a final blended pose.
/// Handles layer priority, masking, and blending to create complex animation states.
/// </summary>
public sealed class AnimationResolver
{
    private readonly List<AnimationLayer> _layers = new();
    private readonly List<AnimationEvent> _triggeredEvents = new();

    /// <summary>
    /// Read-only access to all active layers.
    /// </summary>
    public IReadOnlyList<AnimationLayer> Layers => _layers;

    /// <summary>
    /// Read-only access to events triggered in the last update.
    /// </summary>
    public IReadOnlyList<AnimationEvent> TriggeredEvents => _triggeredEvents;

    /// <summary>
    /// Adds a new animation layer to the resolver.
    /// </summary>
    /// <param name="layer">The layer to add.</param>
    public void AddLayer(AnimationLayer layer)
    {
        _layers.Add(layer);
        SortLayersByPriority();
    }

    /// <summary>
    /// Removes an animation layer by its ID.
    /// </summary>
    /// <param name="layerId">The ID of the layer to remove.</param>
    /// <returns>True if the layer was found and removed, false otherwise.</returns>
    public bool RemoveLayer(string layerId)
    {
        int removed = _layers.RemoveAll(l => l.LayerId == layerId);
        return removed > 0;
    }

    /// <summary>
    /// Tries to get a layer by its ID.
    /// </summary>
    /// <param name="layerId">The ID of the layer to find.</param>
    /// <param name="layer">The found layer, if any.</param>
    /// <returns>True if the layer was found, false otherwise.</returns>
    public bool TryGetLayer(string layerId, out AnimationLayer? layer)
    {
        layer = _layers.FirstOrDefault(l => l.LayerId == layerId);
        return layer != null;
    }

    /// <summary>
    /// Updates all active layers by the given time delta.
    /// Collects triggered events from all layers.
    /// </summary>
    /// <param name="deltaTime">Time elapsed since the last update, in seconds.</param>
    public void UpdateLayers(float deltaTime)
    {
        _triggeredEvents.Clear();

        foreach (var layer in _layers)
        {
            float previousTime = layer.CurrentTime;
            layer.Tick(deltaTime);
            float newTime = layer.CurrentTime;

            // Collect triggered events
            var events = layer.GetTriggeredEvents(previousTime, newTime);
            _triggeredEvents.AddRange(events);
        }

        // Remove finished non-looping layers (optional behavior)
        // Uncomment if you want finished layers to auto-remove:
        // _layers.RemoveAll(l => l.IsFinished);
    }

    /// <summary>
    /// Resolves all active layers into a single final pose.
    /// Applies layer priorities, masks, and blending modes.
    /// </summary>
    /// <returns>The final blended pose combining all active layers.</returns>
    public AnimationPose ResolveFinalPose()
    {
        if (_layers.Count == 0)
            return new AnimationPose(); // Empty pose

        // Sort layers by priority (highest first)
        // Already sorted by AddLayer, but re-sort in case priorities changed
        SortLayersByPriority();

        // Start with the lowest-priority layer's pose as the base
        var finalPose = new AnimationPose();

        foreach (var layer in _layers.OrderBy(l => l.Priority)) // Process lowest priority first
        {
            if (layer.Weight <= 0f)
                continue; // Skip inactive layers

            var layerPose = layer.SamplePose();

            // Apply mask filtering
            if (layer.AffectedParts != null)
            {
                layerPose = FilterPoseByMask(layerPose, layer.AffectedParts);
            }

            // Blend based on mode
            if (layer.BlendMode == AnimationBlendMode.Replace)
            {
                // Replace mode: blend the layer pose with the final pose
                finalPose = finalPose.Blend(layerPose, layer.Weight);
            }
            else if (layer.BlendMode == AnimationBlendMode.Additive)
            {
                // Additive mode: add the layer pose to the final pose
                finalPose = AddPoses(finalPose, layerPose, layer.Weight);
            }
        }

        return finalPose;
    }

    /// <summary>
    /// Filters a pose to include only parts in the given mask.
    /// </summary>
    private AnimationPose FilterPoseByMask(AnimationPose pose, BodyPartMask mask)
    {
        var filtered = new AnimationPose();

        foreach (var kvp in pose.AllPoses)
        {
            var key = kvp.Key;
            var partPose = kvp.Value;

            if (mask.Contains(key.PartType, key.SideIndex))
            {
                filtered.SetPartPose(
                    key.PartType,
                    key.SideIndex,
                    partPose.RotationRadians,
                    partPose.OffsetX,
                    partPose.OffsetY,
                    partPose.PitchRadians,
                    partPose.YawRadians,
                    partPose.RollRadians);
            }
        }

        return filtered;
    }

    /// <summary>
    /// Additively combines two poses (adds rotations and offsets).
    /// </summary>
    private AnimationPose AddPoses(AnimationPose basePose, AnimationPose additivePose, float weight)
    {
        var result = new AnimationPose();

        // Start with base pose
        foreach (var kvp in basePose.AllPoses)
        {
            var key = kvp.Key;
            var basePart = kvp.Value;

            if (additivePose.TryGetPartPose(key.PartType, key.SideIndex, out var additivePart))
            {
                // Add the weighted additive pose
                result.SetPartPose(
                    key.PartType,
                    key.SideIndex,
                    basePart.RotationRadians + (additivePart.RotationRadians * weight),
                    basePart.OffsetX + (additivePart.OffsetX * weight),
                    basePart.OffsetY + (additivePart.OffsetY * weight),
                    basePart.PitchRadians + (additivePart.PitchRadians * weight),
                    basePart.YawRadians + (additivePart.YawRadians * weight),
                    basePart.RollRadians + (additivePart.RollRadians * weight)
                );
            }
            else
            {
                // No additive component, keep base
                result.SetPartPose(
                    key.PartType,
                    key.SideIndex,
                    basePart.RotationRadians,
                    basePart.OffsetX,
                    basePart.OffsetY,
                    basePart.PitchRadians,
                    basePart.YawRadians,
                    basePart.RollRadians);
            }
        }

        // Add parts that only exist in the additive pose
        foreach (var kvp in additivePose.AllPoses)
        {
            var key = kvp.Key;
            if (!basePose.TryGetPartPose(key.PartType, key.SideIndex, out _))
            {
                var additivePart = kvp.Value;
                result.SetPartPose(
                    key.PartType,
                    key.SideIndex,
                    additivePart.RotationRadians * weight,
                    additivePart.OffsetX * weight,
                    additivePart.OffsetY * weight,
                    additivePart.PitchRadians * weight,
                    additivePart.YawRadians * weight,
                    additivePart.RollRadians * weight
                );
            }
        }

        return result;
    }

    private void SortLayersByPriority()
    {
        _layers.Sort((a, b) => b.Priority.CompareTo(a.Priority)); // Descending order
    }
}
