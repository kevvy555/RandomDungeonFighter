using System;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Points at one published split save generation (session + world pair).
/// Written last so a crash mid-save never surfaces a partial generation as current.
/// </summary>
public sealed class SaveBundleManifest
{
    public Guid GenerationId { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string SessionFileName { get; set; } = "savegame-session.json";
    public string WorldFileName { get; set; } = "savegame-world.json";
    public long SessionByteLength { get; set; }
    public long WorldByteLength { get; set; }
}
