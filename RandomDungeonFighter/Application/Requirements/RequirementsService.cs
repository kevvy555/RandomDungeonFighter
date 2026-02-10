namespace RandomDungeonFighter.Application.Requirements;

public sealed class RequirementsService
{
    private readonly IRequirementsStore _store;
    private RequirementsDocument? _doc;

    public RequirementsService(IRequirementsStore store)
    {
        _store = store;
    }

    public async Task RestoreSeedAsync(CancellationToken cancellationToken = default)
    {
        if (_store is JsonFileRequirementsStore fileStore)
        {
            await fileStore.RestoreSeedAsync(cancellationToken);
            _doc = null;
            await GetAsync(cancellationToken);
        }
    }

    public async Task<RequirementsDocument> GetAsync(CancellationToken cancellationToken = default)
    {
        _doc ??= await _store.LoadAsync(cancellationToken);
        EnsureCodes(_doc);
        await _store.SaveAsync(_doc, cancellationToken);
        return _doc;
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        if (_doc is null)
            return;

        await _store.SaveAsync(_doc, cancellationToken);
    }

    public async Task<SectionNode> AddRootSectionAsync(string title, string? description, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var node = new SectionNode { Title = title, Description = description };
        doc.RootSections.Add(node);
        EnsureCodes(doc);
        await SaveAsync(cancellationToken);
        return node;
    }

    public async Task<SectionNode?> AddChildSectionAsync(Guid parentSectionId, string title, string? description, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var parent = FindSection(doc.RootSections, parentSectionId);
        if (parent is null)
            return null;

        var node = new SectionNode { Title = title, Description = description };
        parent.Children.Add(node);
        EnsureCodes(doc);
        await SaveAsync(cancellationToken);
        return node;
    }

    public async Task<bool> UpdateSectionAsync(Guid sectionId, string title, string? description, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var section = FindSection(doc.RootSections, sectionId);
        if (section is null)
            return false;

        section.Title = title;
        section.Description = description;
        await SaveAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteSectionAsync(Guid sectionId, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var removed = RemoveSection(doc.RootSections, sectionId);
        if (!removed)
            return false;

        await SaveAsync(cancellationToken);
        return true;
    }

    public async Task<RequirementItem?> AddRequirementAsync(Guid sectionId, string title, string? details, RequirementPriority priority, RequirementLifecycleState state, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var section = FindSection(doc.RootSections, sectionId);
        if (section is null)
            return null;

        var req = new RequirementItem { Title = title, Details = details, Priority = priority, State = state };
        section.Requirements.Add(req);
        EnsureCodes(doc);
        await SaveAsync(cancellationToken);
        return req;
    }

    private static void EnsureCodes(RequirementsDocument doc)
    {
        for (var i = 0; i < doc.RootSections.Count; i++)
            EnsureCodes(doc.RootSections[i], (i + 1).ToString());
    }

    private static void EnsureCodes(SectionNode section, string sectionCode)
    {
        section.Code = sectionCode;

        for (var i = 0; i < section.Children.Count; i++)
        {
            var childCode = $"{sectionCode}.{i + 1}";
            EnsureCodes(section.Children[i], childCode);
        }

        // Requirements live under the section; they extend the section code.
        for (var i = 0; i < section.Requirements.Count; i++)
        {
            var req = section.Requirements[i];
            if (string.IsNullOrWhiteSpace(req.Code))
                req.Code = $"{sectionCode}.{i + 1}";
        }
    }

    public async Task<bool> UpdateRequirementAsync(Guid sectionId, RequirementItem updated, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var section = FindSection(doc.RootSections, sectionId);
        if (section is null)
            return false;

        var req = section.Requirements.FirstOrDefault(r => r.Id == updated.Id);
        if (req is null)
            return false;

        req.Code = updated.Code;
        req.Title = updated.Title;
        req.Details = updated.Details;
        req.Priority = updated.Priority;
        req.State = updated.State;
        req.Tags = updated.Tags;
        await SaveAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MarkTestedAsync(string code, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var (section, requirement) = FindRequirementByCode(doc.RootSections, code);
        if (section is null || requirement is null)
            return false;

        requirement.State = RequirementLifecycleState.Tested;
        await SaveAsync(cancellationToken);
        return true;
    }

    public async Task<bool> MarkImplementedAsync(string code, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var (section, requirement) = FindRequirementByCode(doc.RootSections, code);
        if (section is null || requirement is null)
            return false;

        requirement.State = RequirementLifecycleState.Implemented;
        await SaveAsync(cancellationToken);
        return true;
    }

    public static (SectionNode? Section, RequirementItem? Requirement) FindRequirementByCode(IEnumerable<SectionNode> sections, string code)
    {
        foreach (var section in sections)
        {
            var req = section.Requirements.FirstOrDefault(r => string.Equals(r.Code, code, StringComparison.OrdinalIgnoreCase));
            if (req is not null)
                return (section, req);

            var found = FindRequirementByCode(section.Children, code);
            if (found.Requirement is not null)
                return found;
        }

        return (null, null);
    }

    public async Task<bool> DeleteRequirementAsync(Guid sectionId, Guid requirementId, CancellationToken cancellationToken = default)
    {
        var doc = await GetAsync(cancellationToken);
        var section = FindSection(doc.RootSections, sectionId);
        if (section is null)
            return false;

        var removed = section.Requirements.RemoveAll(r => r.Id == requirementId) > 0;
        if (!removed)
            return false;

        await SaveAsync(cancellationToken);
        return true;
    }

    public static SectionNode? FindSection(IEnumerable<SectionNode> sections, Guid id)
    {
        foreach (var section in sections)
        {
            if (section.Id == id)
                return section;

            var found = FindSection(section.Children, id);
            if (found is not null)
                return found;
        }

        return null;
    }

    private static bool RemoveSection(List<SectionNode> sections, Guid id)
    {
        for (var i = 0; i < sections.Count; i++)
        {
            if (sections[i].Id == id)
            {
                sections.RemoveAt(i);
                return true;
            }

            if (RemoveSection(sections[i].Children, id))
                return true;
        }

        return false;
    }
}
