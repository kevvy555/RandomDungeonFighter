# Audio and Sound System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Gameplay
    participant Audio as ISoundService
    participant Impl as SoundService

    Gameplay->>Audio: SetListenerPosition(playerX,playerY)
    Gameplay->>Audio: PlayAt(GameSoundId,sourceX,sourceY)
    Audio->>Impl: Resolve call
    Impl->>Impl: Pick variant and compute volume/pan
    Impl-->>Gameplay: SoundEffect played
    Gameplay->>Audio: Update(deltaTime) for cooldowns
``