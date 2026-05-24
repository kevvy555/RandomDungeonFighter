# Animation System Sequence Diagram

```mermaid
sequenceDiagram
    participant GameLogic
    participant AnimationResolver
    participant AnimationLayer
    participant AnimationClip
    participant AnimationTrack
    participant AnimationPose

    GameLogic->>AnimationResolver: UpdateLayers(deltaTime)
    loop For each AnimationLayer
        AnimationResolver->>AnimationLayer: Tick(deltaTime)
        AnimationLayer->>AnimationClip: SamplePose(CurrentTime)
        AnimationClip->>AnimationTrack: Evaluate(sampleTime)
        AnimationTrack-->>AnimationClip: Keyframe(s)
        AnimationClip-->>AnimationLayer: AnimationPose
    end
    AnimationResolver->>AnimationResolver: ResolveFinalPose()
    AnimationResolver->>AnimationLayer: SamplePose()
    AnimationLayer->>AnimationClip: SamplePose(CurrentTime)
    AnimationClip->>AnimationTrack: Evaluate(sampleTime)
    AnimationTrack-->>AnimationClip: Keyframe(s)
    AnimationClip-->>AnimationLayer: AnimationPose
    AnimationResolver-->>GameLogic: Final AnimationPose
```
