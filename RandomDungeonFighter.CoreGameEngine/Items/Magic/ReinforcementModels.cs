using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public sealed record ReinforcementDecision(
        double PhysicalTolerance,
        double EffectiveTolerance,
        double ReinforcementProvided,
        double LifeforceCost,
        double LifeforceDrained,
        bool ReinforcementApplied,
        bool ReinforcementFailed,
        bool LifeforceDepleted,
        IReadOnlyList<string> Notes);
}
