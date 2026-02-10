using RandomDungeonFighter.Application.Requirements;

namespace RandomDungeonFighter.Components.Pages;

public sealed class RequirementEditModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Details { get; set; }
    public RequirementLifecycleState State { get; set; } = RequirementLifecycleState.New;
    public RequirementPriority Priority { get; set; } = RequirementPriority.Medium;
}
