using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Display-only projection of existing Core values; never changes simulation state.</summary>
public readonly record struct ConditionMeter(double? Current, double? Maximum)
{
    public bool Available => Current.HasValue && Maximum.HasValue &&
        double.IsFinite(Current.Value) && double.IsFinite(Maximum.Value) && Maximum.Value > 0;

    public double Percent => Available ? Math.Clamp(Current!.Value / Maximum!.Value, 0, 1) * 100 : 0;

    public string Format(string name, int decimals = 1)
        => Available ? $"{name}: {Current!.Value.ToString($"F{decimals}")} / {Maximum!.Value.ToString($"F{decimals}")}"
            : $"{name}: unavailable";
}

public static class CharacterConditionView
{
    public static string Attribute(double? value)
        => value is { } number && double.IsFinite(number) ? number.ToString("F1") : "unavailable";

    public static string Weapon(Character? character, ItemInstance? weapon)
    {
        if (character is null) return "Weapon: unavailable";
        if (character.MainHandItemId is not { } id) return "Weapon: unarmed";
        if (weapon is null || weapon.ItemId != id) return "Weapon: item unavailable";

        var name = string.IsNullOrWhiteSpace(weapon.Name) ? "Unnamed item" : weapon.Name;
        var state = weapon.PhysicalLifecycleState.ToString();
        var parts = weapon.Parts.Values;
        // Show the actual weakest part rather than inventing a gameplay-wide durability statistic.
        if (parts.Count == 0 || parts.Any(p => !double.IsFinite(p.Durability.Current01)))
            return $"{name}: {state} (part condition unavailable)";
        var weakest = Math.Clamp(parts.Min(p => p.Durability.Current01), 0, 1);
        return $"{name}: {state} (weakest part {weakest:P0})";
    }
}
