using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Application boundary for the existing save service and split storage.
/// Legacy positional saves are not guessed or overwritten during migration.</summary>
public sealed class PhysicalSaveBinding(DesktopStorageClient storage, GameSaveService saves,
    SessionBinding sessionBinding, CharacterService characters)
{
    public bool HasSave => storage.SplitSaveGameExists() || storage.HasIncompleteSplitSave() || storage.SaveGameExists();

    public async Task<SaveResult> SaveAsync(CancellationToken token)
    {
        var session = GameSessionStore.Current ?? throw new InvalidOperationException("No active session.");
        if (session.LastControllerSnapshot?.Physical is null)
            throw new InvalidOperationException("Pause physical movement before saving.");
        if (characters.CurrentCharacter?.Id != session.CharacterId)
            throw new InvalidOperationException("Current character does not match the session.");
        RejectIncompleteSplitSave();
        if (storage.SplitSaveGameExists())
        {
            var previous = await storage.LoadSessionSaveAsync(token);
            if (previous?.PhysicalMovement is null)
                throw new InvalidOperationException("Existing legacy save preserved. Migration is required before overwriting it.");
        }
        else if (storage.SaveGameExists())
            throw new InvalidOperationException("Existing legacy save preserved. Migration is required before overwriting it.");

        return await saves.SaveAllAsync(session, token);
    }

    public async Task<GameSession> LoadAsync(CancellationToken token)
    {
        RejectIncompleteSplitSave();
        GameSession session;
        if (storage.SplitSaveGameExists())
        {
            var sessionDoc = await storage.LoadSessionSaveAsync(token)
                ?? throw new InvalidDataException("Missing session save.");
            var worldDoc = await storage.LoadWorldSaveAsync(token)
                ?? throw new InvalidDataException("Missing world save.");
            if (sessionDoc.PhysicalMovement is null)
                throw new NotSupportedException("This legacy save requires spatial migration. It has not been modified.");
            session = await Task.Run(() => SaveGameSerializer.FromDocuments(sessionDoc, worldDoc), token);
            await ReloadCharacter(session, token);
            saves.RestoreGameTime(sessionDoc);
        }
        else
        {
            var doc = await storage.LoadSaveGameAsync(token)
                ?? throw new InvalidDataException("Missing save game.");
            if (doc.PhysicalMovement is null)
                throw new NotSupportedException("This legacy save requires spatial migration. It has not been modified.");
            session = await Task.Run(() => SaveGameSerializer.FromDocument(doc), token);
            await ReloadCharacter(session, token);
            saves.RestoreGameTime(doc);
        }
        return session;
    }

    private void RejectIncompleteSplitSave()
    {
        if (storage.HasIncompleteSplitSave())
            throw new InvalidDataException("Incomplete split save preserved. Recover the missing save file before continuing.");
    }

    private async Task ReloadCharacter(GameSession session, CancellationToken token)
    {
        if (!await sessionBinding.ReloadCharacterAsync(session.CharacterId, token))
            throw new InvalidDataException("Saved character is missing.");
        if (characters.CurrentCharacter?.IsDead != false)
            throw new InvalidDataException("Saved character is dead.");
    }
}
