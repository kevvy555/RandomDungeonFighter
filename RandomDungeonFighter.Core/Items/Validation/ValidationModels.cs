using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Core.Items.Validation
{
    public sealed record ValidationContext(
        GameMode Mode,
        DefinitionVersion RequiredDefinitionVersion,
        HardLimitsDef Limits,
        ValidationScope Scope);

    public sealed record ValidationViolation(string Code, string Message);

    public sealed record RepairAction(string ActionType, IReadOnlyDictionary<string, string> Parameters);

    public sealed record RepairPlan(IReadOnlyList<RepairAction> Actions);

    public sealed record ValidationResult(
        bool IsValid,
        IReadOnlyList<ValidationViolation> Violations,
        RepairPlan? RepairPlan);
}
