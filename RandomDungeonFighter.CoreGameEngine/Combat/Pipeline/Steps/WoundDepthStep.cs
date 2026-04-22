using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

/// <summary>
/// Step 5: Determines whether the wound reaches an organ.
/// Supports three organ damage paths:
/// 1. Piercing/slashing: penetration depth reaches OrganReach (torso/head only)
/// 2. Blunt trauma: force transmission from DeepWound+ on torso/head (bypasses tissue depth)
/// 3. Head severed: immediate brain destruction regardless of damage type
/// </summary>
public sealed class WoundDepthStep : IPipelineStep
{
    private readonly WoundDepthService _woundDepthService;

    public WoundDepthStep(WoundDepthService woundDepthService)
    {
        _woundDepthService = woundDepthService;
    }

    public void Execute(PipelineContext context, DamageReport report)
    {
        if (report.HitBodyPart == null)
            return;

        // Path 1: Head severed -> immediate brain organ destruction
        if (report.HitBodyPart.PartType == BodyPartType.Head
            && report.WoundSeverityResult == WoundSeverity.Severed)
        {
            var brain = _woundDepthService.FindBrainOrgan(report.HitBodyPart, context.Target.BodyParts);
            if (brain != null)
            {
                brain.OrganHealth = 0f;
                report.OrgansHit.Add(brain);
            }
            return;
        }

        // Path 2: Blunt trauma -> force-based organ damage (bypasses tissue depth)
        if (context.Damage.WeaponType == WeaponType.Blunt)
        {
            var organ = _woundDepthService.RollBluntTraumaOrganHit(
                report.HitBodyPart,
                report.WoundSeverityResult,
                context.Target.BodyParts,
                context.Rng);

            if (organ != null)
                report.OrgansHit.Add(organ);

            return;
        }

        // Path 3: Piercing/slashing -> penetration-based organ damage
        var organHit = _woundDepthService.RollOrganHit(
            report.HitBodyPart,
            report.PenetrationDepthResult,
            context.Damage.WeaponType,
            context.Target.BodyParts,
            context.Rng);

        if (organHit != null)
            report.OrgansHit.Add(organHit);
    }
}
