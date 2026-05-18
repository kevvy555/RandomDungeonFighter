# Animation System Data Flow Diagram

```mermaid
flowchart TD
    subgraph Animation System
        AR[AnimationResolver]
        AL[AnimationLayer]
        AC[AnimationClip]
        AT[AnimationTrack]
        AE[AnimationEvent]
        AP[AnimationPose]
    end

    GameLogic -- "Update/Request Pose" --> AR
    AR -- "Tick/Update" --> AL
    AL -- "SamplePose()" --> AC
    AC -- "SamplePose(time)" --> AT
    AT -- "Evaluate(time)" --> AP
    AC -- "GetEventsInRange" --> AE
    AL -- "GetTriggeredEvents" --> AE
    AR -- "ResolveFinalPose()" --> AP
    AP -- "Final Pose" --> GameLogic
```
