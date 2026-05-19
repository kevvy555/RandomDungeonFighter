# Multiplayer and Networking System Runtime Orchestration - Data Flow Diagram

```mermaid
flowchart TD
    Host[Host MultiplayerManager] -->|UDP announce| Discovery[LAN Discovery]
    Discovery --> Client[Client MultiplayerManager]
    Client -->|JoinRequest TCP| Host
    Host -->|JoinAccepted| Client
    Host -->|LobbyUpdate| Clients[All Clients]
    Host -->|StartGame(SessionConfig)| Clients
    Client -->|PlayerState| Host
    Host -->|Broadcast PlayerState| Clients
    PlayerState --> Spatial[SpatialCoordinate reconstruction]
``