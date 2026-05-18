# Persistence System Class Relationships

```mermaid
classDiagram
    class SaveGameSerializer {
        +static ToDocument(GameSession)
        +static FromDocument(SaveGameDocument)
    }
    class GameSession
    class SaveGameDocument
    class DesktopStorageClient {
        -string _appDataPath
        -SemaphoreSlim _characterGate
        -SemaphoreSlim _itemGate
        -SemaphoreSlim _settingsGate
        +SaveCharactersAsync()
        +LoadCharactersAsync()
        +SaveItemsAsync()
        +LoadItemsAsync()
        +SaveSettingsAsync()
        +LoadSettingsAsync()
    }
    class IUnitOfWork {
        +SaveChangesAsync()
    }
    class UnitOfWork {
        +SaveChangesAsync()
    }
    class IRepository {
        +GetByIdAsync()
        +ListAsync()
        +AddAsync()
        +Update()
        +Remove()
    }
    class Repository {
        +abstract GetByIdAsync()
        +abstract ListAsync()
        +abstract AddAsync()
        +abstract Update()
        +abstract Remove()
    }
    class ICharactersRepository {
        +LoadAsync()
        +SaveAsync()
    }
    class JsonFileCharactersRepository {
        -SemaphoreSlim _gate
        -string _filePath
        +LoadAsync()
        +SaveAsync()
    }
    class IGameSettingsRepository {
        +LoadAsync()
        +SaveAsync()
    }
    class LocalGameSettingsStore {
        -DesktopStorageClient _storage
        +GetAsync()
        +SaveAsync()
    }
    class ICharacterStore {
        +GetAsync()
        +SaveAsync()
    }
    class LocalCharacterStore {
        -DesktopStorageClient _storage
        +GetAsync()
        +SaveAsync()
    }
    class CharactersDocument {
        +List~Character~ Characters
    }
    class Character {
        +Guid Id
        +string Name
    }
    class GameSettings {
        +int DungeonTileSize
        +bool DungeonFullscreen
        +double PlayerSpeedPerSecond
    }

    SaveGameSerializer --> GameSession
    SaveGameSerializer --> SaveGameDocument
    SaveGameSerializer --> DesktopStorageClient
    DesktopStorageClient --> LocalCharacterStore
    DesktopStorageClient --> LocalGameSettingsStore
    LocalCharacterStore --> ICharacterStore
    LocalGameSettingsStore --> IGameSettingsRepository
    IUnitOfWork <|.. UnitOfWork
    IRepository <|.. Repository
    ICharactersRepository <|.. JsonFileCharactersRepository
    JsonFileCharactersRepository --> CharactersDocument
    CharactersDocument --> Character
    LocalGameSettingsStore --> GameSettings
```
