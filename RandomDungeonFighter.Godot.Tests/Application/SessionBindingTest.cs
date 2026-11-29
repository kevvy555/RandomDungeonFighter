using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Tests.Application;

[NonParallelizable]
public sealed class SessionBindingTest
{
    [Test]
    public void MissingCanonicalSessionIsRejected()
    {
        var old = GameSessionStore.Current;
        try
        {
            GameSessionStore.Clear();
            using var multiplayer = new MultiplayerManager();
            var binding = new SessionBinding(new CharacterService(new CharacterStore(),
                new ItemStorageService()), multiplayer);
            Assert.Throws<InvalidOperationException>(() => binding.AttachCurrent());
            Assert.That(binding.Controller, Is.Null);
            binding.Suspend();
        }
        finally
        {
            GameSessionStore.Current = old;
        }
    }

    private sealed class CharacterStore : ICharacterStore
    {
        public Task<CharactersDocument> GetAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new CharactersDocument());
        public Task SaveAsync(CharactersDocument doc, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
