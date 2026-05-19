# Storage and Save Infrastructure System - Data Flow Diagram

```mermaid
flowchart TD
    Runtime[GameSession runtime] --> GameSaveService
    GameSaveService --> CharacterService
    GameSaveService --> ItemStorageService
    GameSaveService --> SaveGameSerializer
    SaveGameSerializer --> SessionDoc[SessionSaveDocument]
    SaveGameSerializer --> WorldDoc[WorldSaveDocument]
    SaveGameSerializer --> LegacyDoc[SaveGameDocument]
    SessionDoc --> DesktopStorageClient
    WorldDoc --> DesktopStorageClient
    LegacyDoc --> DesktopStorageClient
    DesktopStorageClient --> Files[(AppData JSON Files)]
``