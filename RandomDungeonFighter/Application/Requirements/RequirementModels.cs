namespace RandomDungeonFighter.Application.Requirements;

public sealed class RequirementsDocument
{
    public List<SectionNode> RootSections { get; set; } = [];
}

public sealed class SectionNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? Code { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }

    public List<RequirementItem> Requirements { get; set; } = [];
    public List<SectionNode> Children { get; set; } = [];
}

public sealed class RequirementItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? Code { get; set; }
    public string Title { get; set; } = "";
    public string? Details { get; set; }

    public RequirementLifecycleState State { get; set; } = RequirementLifecycleState.New;
    public RequirementPriority Priority { get; set; } = RequirementPriority.Medium;

    public List<string> Tags { get; set; } = [];
}

public enum RequirementLifecycleState
{
    New = 0,
    SelectedForImplementation = 1,
    Tested = 4,
    Implemented = 3
}

public enum RequirementPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}
