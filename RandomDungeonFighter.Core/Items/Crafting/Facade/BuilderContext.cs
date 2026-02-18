using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Core.Items.Crafting.Facade
{
    /// <summary>
    /// UI-oriented context used by builder/crafting screens.
    /// This is a thin wrapper so UIs can supply mode/limits/required definition version consistently.
    /// </summary>
    public sealed record BuilderContext(
        string Mode,
        DefinitionVersion RequiredDefinitionVersion,
        HardLimitsDef Limits);
}
