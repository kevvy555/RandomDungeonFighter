using System;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Serializable document for player/session state — persisted as savegame-session.json.
/// Contains everything that is NOT world/celestial body state.
/// </summary>
public sealed class SessionSaveDocument
{
    public Guid CharacterId { get; set; }
    public string SessionConfigJson { get; set; } = string.Empty;
    public double TotalGameSeconds { get; set; }
    public int MinRadius { get; set; }
    public int MaxRadius { get; set; }
    public SpatialManagerDto SpatialManager { get; set; } = new();
    public PlayerPositionDto PlayerPosition { get; set; } = new();
    public ControllerStateDto? ControllerState { get; set; }
    public List<DungeonScenarioStateDto> DungeonScenarios { get; set; } = [];
}
