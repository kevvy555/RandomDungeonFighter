using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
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

public sealed record WeaponPartCondition(EntityId Id, string Name, double? Condition);

public sealed record WeaponConditionSnapshot(string Heading, double? Overall, bool Broken,
    IReadOnlyList<WeaponPartCondition> Parts)
{
    public static WeaponConditionSnapshot Create(Character? character, ItemInstance? weapon,
        IDefinitionStore? definitions)
    {
        if (character?.MainHandItemId is not { } id || weapon is null || weapon.ItemId != id)
            return new(CharacterConditionView.Weapon(character, weapon), null, false, Array.Empty<WeaponPartCondition>());

        var parts = weapon.Parts.Values.OrderBy(p => p.PartId.Value).Select(p =>
        {
            var partName = definitions is not null && definitions.TryGetPart(p.DefinitionId, out var definition)
                ? definition.DisplayName : p.DefinitionId.Value ?? p.PartId.ToString();
            return new WeaponPartCondition(p.PartId, partName,
                double.IsFinite(p.Durability.Current01) ? p.Durability.Current01 : null);
        }).ToArray();
        var available = parts.Length > 0 && parts.All(p => p.Condition.HasValue);
        double? overall = available ? DerivedStatsService.ComputeOverallCondition(weapon) : null;
        var label = overall.HasValue ? IDurabilityService.ConditionLabel(overall.Value) : "Condition unavailable";
        var name = string.IsNullOrWhiteSpace(weapon.Name) ? "Unnamed item" : weapon.Name;
        return new($"{name} - {label}", overall,
            weapon.LifecycleState == ItemLifecycleState.Broken ||
            weapon.PhysicalLifecycleState == RandomDungeonFighter.CoreGameEngine.Items.LifecycleState.Destroyed, parts);
    }

    public static string Attributes(Character? character, double? speed)
        => $"STR {CharacterConditionView.Attribute(character?.Strength)} | DEX {CharacterConditionView.Attribute(character?.Dexterity)}\n" +
           $"INT {CharacterConditionView.Attribute(character?.Intelligence)} | Craft {CharacterConditionView.Attribute(character?.CraftingSkill)}\n" +
           $"Speed {CharacterConditionView.Attribute(speed)} tiles/s | Toughness {CharacterConditionView.Attribute(character?.SurfaceHardness)}";
}
