namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Result of an equip or unequip operation.
/// Immutable value object carrying success/failure state and a human-readable reason.
/// </summary>
public sealed class EquipResult
{
    /// <summary>Whether the operation succeeded.</summary>
    public bool Success { get; }

    /// <summary>
    /// Human-readable reason for the result.
    /// <see langword="null"/> on success; descriptive message on failure.
    /// </summary>
    public string? Reason { get; }

    private EquipResult(bool success, string? reason)
    {
        Success = success;
        Reason = reason;
    }

    /// <summary>Creates a successful result.</summary>
    public static EquipResult Ok() => new(true, null);

    /// <summary>Creates a failed result with the given reason.</summary>
    public static EquipResult Fail(string reason) => new(false, reason);
}
