using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;

namespace RandomDungeonFighter.Core.Items.Magic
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
