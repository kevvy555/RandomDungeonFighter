using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Validation
{
    public sealed record ValidationContext(
        GameMode Mode,
        DefinitionVersion RequiredDefinitionVersion,
        HardLimitsDef Limits,
        ValidationScope Scope,
        IDefinitionStore? Definitions = null);

    public sealed record ValidationViolation(string Code, string Message);

    public sealed record RepairAction(string ActionType, IReadOnlyDictionary<string, string> Parameters);

    public sealed record RepairPlan(IReadOnlyList<RepairAction> Actions);

    public sealed record ValidationResult(
        bool IsValid,
        IReadOnlyList<ValidationViolation> Violations,
        RepairPlan? RepairPlan);
}
