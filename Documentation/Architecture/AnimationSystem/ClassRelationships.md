# Animation System Class Relationships

```mermaid
classDiagram
    class AnimationResolver {
        +List~AnimationLayer~ _layers
        +List~AnimationEvent~ _triggeredEvents
        +AddLayer(layer)
        +RemoveLayer(layerId)
        +UpdateLayers(deltaTime)
        +ResolveFinalPose()
    }
    class AnimationLayer {
        +string LayerId
        +int Priority
        +AnimationClip Clip
        +float Weight
        +float CurrentTime
        +float PlaybackSpeed
        +AnimationBlendMode BlendMode
        +BodyPartMask? AffectedParts
        +bool IsFinished
        +Tick(deltaTime)
        +SamplePose()
    }
    class AnimationClip {
        +string ClipId
        +float DurationSeconds
        +bool IsLooping
        +IReadOnlyCollection~AnimationTrack~ Tracks
        +IReadOnlyList~AnimationEvent~ Events
        +AddTrack(track)
        +AddEvent(evt)
        +SamplePose(timeSeconds)
        +GetEventsInRange(start, end)
    }
    class AnimationTrack {
        +BodyPartType PartType
        +int SideIndex
        +IReadOnlyList~AnimationKeyframe~ Keyframes
        +AddKeyframe(keyframe)
        +Evaluate(timeSeconds)
    }
    class AnimationPose {
        +SetPartPose(...)
        +TryGetPartPose(...)
        +Blend(other, weight)
        +AllPoses
    }
    class AnimationEvent
    class AnimationKeyframe
    class BodyPartMask
    class AnimationBlendMode

    AnimationResolver "1" o-- "*" AnimationLayer
    AnimationLayer "1" o-- "1" AnimationClip
    AnimationClip "1" o-- "*" AnimationTrack
    AnimationClip "1" o-- "*" AnimationEvent
    AnimationTrack "1" o-- "*" AnimationKeyframe
    AnimationLayer "1" o-- "0..1" BodyPartMask
    AnimationLayer "1" o-- "1" AnimationBlendMode
    AnimationLayer "1" o-- "1" AnimationPose : SamplePose()
    AnimationResolver "1" o-- "1" AnimationPose : ResolveFinalPose()
```
