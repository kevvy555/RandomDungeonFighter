using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public enum PhysicalFeedbackKind { Information,Hit,Damage,Miss,Severance }

/// <summary>Immutable once-only presentation event produced by committed physical actions.
/// Null position denotes player-local feedback.</summary>
public readonly record struct PhysicalCombatFeedback(string Text,PhysicalFeedbackKind Kind,
    SpatialCoordinate? Position=null);
