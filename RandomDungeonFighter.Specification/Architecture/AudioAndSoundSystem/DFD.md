# Audio and Sound System - Data Flow Diagram

```mermaid
flowchart TD
    GameplayEvents[Gameplay events] --> ISoundService
    ListenerPos[Player/listener position] --> ISoundService
    ISoundService --> SoundService
    SoundService --> VariantPick[Random sound variant]
    SoundService --> SpatialMix[Distance falloff and stereo pan]
    SpatialMix --> Output[Audio output device]
    Settings[Master/effects/mute settings] --> SoundService
``