# Multiplayer and Networking System Runtime Orchestration - Sequence Diagram

```mermaid
sequenceDiagram
    participant Host as MultiplayerManager(host)
    participant Client as MultiplayerManager(client)

    Host->>Client: UDP discovery broadcast
    Client->>Host: JoinRequest (TCP)
    Host-->>Client: JoinAccepted
    Host-->>Client: LobbyUpdate
    Host-->>Client: StartGame(SessionConfig)
    loop runtime sync
      Client->>Host: PlayerState
      Host-->>Client: PlayerState for other players
    end
    Client->>Host: Leave
``