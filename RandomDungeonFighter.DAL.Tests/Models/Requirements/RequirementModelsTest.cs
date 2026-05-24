using System.Text.Json;
using RandomDungeonFighter.DAL.Models.Requirements;

namespace RandomDungeonFighter.DAL.Tests.Models.Requirements;

[TestFixture]
public sealed class RequirementModelsTest
{
    [Test]
    public void RequirementsDocument_round_trips_nested_sections()
    {
        var doc = new RequirementsDocument
        {
            RootSections =
            [
                new SectionNode
                {
                    Title = "Combat",
                    Requirements = [new RequirementItem { Title = "Melee parity", Priority = RequirementPriority.High }],
                    Children = [new SectionNode { Title = "Mining" }]
                }
            ]
        };

        var restored = JsonSerializer.Deserialize<RequirementsDocument>(JsonSerializer.Serialize(doc));

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored!.RootSections[0].Requirements[0].Priority, Is.EqualTo(RequirementPriority.High));
            Assert.That(restored.RootSections[0].Children[0].Title, Is.EqualTo("Mining"));
        });
    }
}
