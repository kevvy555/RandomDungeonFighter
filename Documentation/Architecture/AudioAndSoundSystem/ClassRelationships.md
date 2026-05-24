# Audio and Sound System - Class Relationships

```mermaid
classDiagram
    class ISoundService {
      <<interface>>
      +Play(id)
      +PlayAt(id,x,y)
      +SetListenerPosition(x,y)
      +SetMasterVolume(volume)
      +SetEffectsVolume(volume)
      +SetMuted(muted)
      +MasterVolume
      +EffectsVolume
      +IsMuted
    }
    class SoundService {
      +LoadContent()
      +Play(id)
      +PlayAt(id,x,y)
      +Update(deltaTime)
    }
    class GameSoundId

    ISoundService <|.. SoundService
    SoundService --> GameSoundId : plays enum groups
``