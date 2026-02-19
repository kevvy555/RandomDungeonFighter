using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Events
{
    public interface IGameEvent
    {
        long Tick { get; }
        string EventType { get; }
        IReadOnlyDictionary<string, string> Data { get; }
    }

    public sealed record GameEvent(
        long Tick,
        string EventType,
        IReadOnlyDictionary<string, string> Data) : IGameEvent;
}
