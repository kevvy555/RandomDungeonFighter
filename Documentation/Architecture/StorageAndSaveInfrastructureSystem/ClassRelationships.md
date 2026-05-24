# Storage and Save Infrastructure System - Class Relationships

```mermaid
classDiagram
    class GameSaveService {
      +SaveAllAsync(session)
      +RestoreGameTime(document)
    }
    class SaveGameSerializer {
      +ToDocument(session)
      +ToSessionDocument(session)
      +ToWorldDocument(session)
      +FromDocument(doc)
      +FromDocuments(sessionDoc,worldDoc)
    }
    class DesktopStorageClient {
      +LoadCharactersAsync()
      +SaveCharactersAsync(doc)
      +LoadItemsAsync()
      +SaveItemsAsync(doc)
      +LoadSaveGameAsync()
      +SaveSaveGameAsync(doc)
      +LoadSessionSaveAsync()
      +SaveSessionSaveAsync(doc)
      +LoadWorldSaveAsync()
      +SaveWorldSaveAsync(doc)
    }
    class CharacterService
    class ItemStorageService
    class SaveGameDocument
    class SessionSaveDocument
    class WorldSaveDocument

    GameSaveService --> CharacterService : saves character
    GameSaveService --> ItemStorageService : flushes items
    GameSaveService --> SaveGameSerializer : converts runtime state
    DesktopStorageClient --> SaveGameDocument : IO
    DesktopStorageClient --> SessionSaveDocument : split IO
    DesktopStorageClient --> WorldSaveDocument : split IO
``