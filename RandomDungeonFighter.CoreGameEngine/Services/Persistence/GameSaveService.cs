using System;
using System.Threading;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Time;

namespace RandomDungeonFighter.CoreGameEngine.Services.Persistence;

/// <summary>
/// Coordinates saving all game subsystems to disk in a single "Save Game" operation.
/// </summary>
public sealed class GameSaveService
{
    private readonly CharacterService _characterService;
    private readonly GameDefinitionsStorage? _definitionsStorage;
    private readonly GameDefinitionsDocument? _definitionsDocument;
    private readonly GameTimeService? _gameTimeService;
    private readonly Func<SaveGameDocument, CancellationToken, Task>? _saveSaveGame;
    private readonly Func<SessionSaveDocument, WorldSaveDocument, CancellationToken, Task>? _saveSessionBundle;

    public GameSaveService(
        CharacterService characterService,
        GameDefinitionsStorage? definitionsStorage = null,
        GameDefinitionsDocument? definitionsDocument = null,
        Func<SaveGameDocument, CancellationToken, Task>? saveSaveGame = null,
        GameTimeService? gameTimeService = null,
        Func<SessionSaveDocument, WorldSaveDocument, CancellationToken, Task>? saveSessionBundle = null)
    {
        _characterService = characterService;
        _definitionsStorage = definitionsStorage;
        _definitionsDocument = definitionsDocument;
        _saveSaveGame = saveSaveGame;
        _gameTimeService = gameTimeService;
        _saveSessionBundle = saveSessionBundle;
    }

    public async Task<SaveResult> SaveAllAsync(GameSession? session = null, CancellationToken cancellationToken = default)
    {
        var result = new SaveResult();

        // 1. Flush items first so character references point at persisted instances
        try
        {
            await _characterService.ItemStorage.FlushToDiskAsync(cancellationToken);
            result.ItemsSaved = true;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Items save failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"GameSaveService: Items save failed: {ex.Message}");
        }

        // 2. Save current character progress
        try
        {
            await _characterService.SaveCurrentCharacterAsync(cancellationToken);
            result.CharacterSaved = _characterService.CurrentCharacter != null;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Character save failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"GameSaveService: Character save failed: {ex.Message}");
        }

        // 3. Save definitions (if modified at runtime)
        try
        {
            if (_definitionsStorage != null && _definitionsDocument != null)
            {
                _definitionsStorage.Save(_definitionsDocument);
                result.DefinitionsSaved = true;
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Definitions save failed: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"GameSaveService: Definitions save failed: {ex.Message}");
        }

        result.PartsSaved = true;

        // 4. Save session state (spatial + dig states)
        if (session?.Spatial != null && (_saveSaveGame != null || _saveSessionBundle != null))
        {
            try
            {
                GameSessionStore.PreSaveCapture?.Invoke(session);

                if (_saveSessionBundle != null)
                {
                    var sessionDoc = SaveGameSerializer.ToSessionDocument(session);
                    var worldDoc = SaveGameSerializer.ToWorldDocument(session);

                    if (_gameTimeService != null)
                        sessionDoc.TotalGameSeconds = _gameTimeService.TotalGameSeconds;

                    await _saveSessionBundle(sessionDoc, worldDoc, cancellationToken);
                }
                else
                {
                    var doc = SaveGameSerializer.ToDocument(session);

                    if (_gameTimeService != null)
                        doc.TotalGameSeconds = _gameTimeService.TotalGameSeconds;

                    await _saveSaveGame!(doc, cancellationToken);
                }

                result.SessionSaved = true;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Session save failed: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"GameSaveService: Session save failed: {ex.Message}");
            }
        }

        result.Success = result.Errors.Count == 0;
        System.Diagnostics.Debug.WriteLine($"GameSaveService: Save complete. Success={result.Success}");
        return result;
    }

    public void RestoreGameTime(SaveGameDocument document)
    {
        if (_gameTimeService != null && document != null)
            _gameTimeService.TotalGameSeconds = document.TotalGameSeconds;
    }

    public void RestoreGameTime(SessionSaveDocument document)
    {
        if (_gameTimeService != null && document != null)
            _gameTimeService.TotalGameSeconds = document.TotalGameSeconds;
    }
}

public sealed class SaveResult
{
    public bool Success { get; set; }
    public bool CharacterSaved { get; set; }
    public bool ItemsSaved { get; set; }
    public bool DefinitionsSaved { get; set; }
    public bool PartsSaved { get; set; }
    public bool SessionSaved { get; set; }
    public System.Collections.Generic.List<string> Errors { get; } = new();
}
