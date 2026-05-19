# Multiplayer and Networking System Runtime Orchestration - Class Relationships

```mermaid
classDiagram
    class MultiplayerManager {
      +StartDiscovery()
      +StartHosting(config,hostName,...)
      +JoinGameAsync(game,playerName)
      +StartGame(config)
      +UpdateLocalPlayer(position)
      +LeaveGame()
      +LobbyUpdated event
      +GameStarted event
    }
    class DiscoveredGame
    class PlayerInfo
    class PlayerState {
      +ToSpatialCoordinate()
    }
    class SessionConfig
    class MultiplayerMessageTypes
    class JoinRequest
    class JoinAccepted
    class LobbyUpdate
    class StartGameMessage

    MultiplayerManager --> DiscoveredGame : maintains lobby cache
    MultiplayerManager --> PlayerInfo : tracks connected players
    MultiplayerManager --> PlayerState : syncs runtime positions
    MultiplayerManager --> SessionConfig : start payload
    MultiplayerManager --> MultiplayerMessageTypes : envelope typing
    MultiplayerManager --> JoinRequest : processes
    MultiplayerManager --> JoinAccepted : emits/consumes
    MultiplayerManager --> LobbyUpdate : emits/consumes
    MultiplayerManager --> StartGameMessage : emits/consumes
``