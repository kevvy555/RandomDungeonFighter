using System;
using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Species;

[TestFixture]
public sealed class SpeciesDataValidatorTest
{
    // ── Valid definition ─────────────────────────────────────────

    [Test]
    public void Validate_validMinimalDefinition_doesNotThrow()
    {
        var definition = MakeMinimalDefinition();
        Assert.DoesNotThrow(() => SpeciesDataValidator.Validate(definition));
    }

    [Test]
    public void Validate_validDefinitionWithOrgan_doesNotThrow()
    {
        var definition = MakeMinimalDefinition() with
        {
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Torso, IsVital = true }
            }
        };
        Assert.DoesNotThrow(() => SpeciesDataValidator.Validate(definition));
    }

    // ── Null guard ───────────────────────────────────────────────

    [Test]
    public void Validate_nullDefinition_throwsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => SpeciesDataValidator.Validate(null!));
    }

    // ── SpeciesId ────────────────────────────────────────────────

    [Test]
    public void Validate_emptySpeciesId_throwsInvalidOperationException()
    {
        var definition = MakeDefinition(speciesId: "");
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    [Test]
    public void Validate_whitespaceSpeciesId_throwsInvalidOperationException()
    {
        var definition = MakeDefinition(speciesId: "   ");
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    // ── BodyPartSlots ────────────────────────────────────────────

    [Test]
    public void Validate_emptyBodyPartSlots_throwsInvalidOperationException()
    {
        var definition = MakeDefinition(slots: new List<BodyPartSlotTemplate>());
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    // ── Organs ───────────────────────────────────────────────────

    [Test]
    public void Validate_organWithZeroCount_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Heart, Count = 0, ContainedIn = BodyPartType.Torso }
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    [Test]
    public void Validate_organReferencesUnknownPartType_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            Organs = new List<OrganDefinition>
            {
                // Foot is not in the minimal definition's slots
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Foot }
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    [Test]
    public void Validate_organWithNegativeDeathTimer_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            Organs = new List<OrganDefinition>
            {
                new()
                {
                    OrganType = BodyPartType.Heart,
                    Count = 1,
                    ContainedIn = BodyPartType.Torso,
                    IsVital = true,
                    DeathTimerSeconds = -1.0
                }
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    [Test]
    public void Validate_organWithFailureOrganHealthMaxAbove1_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            Organs = new List<OrganDefinition>
            {
                new()
                {
                    OrganType = BodyPartType.Heart,
                    Count = 1,
                    ContainedIn = BodyPartType.Torso,
                    FailureOrganHealthMax = 1.5f
                }
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    // ── WearCapabilities ─────────────────────────────────────────

    [Test]
    public void Validate_wearCapabilityReferencesUnknownPartType_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            WearCapabilities = new Dictionary<BodyPartType, BodyPartWearCapability>
            {
                // Foot is not in the slots
                [BodyPartType.Foot] = new BodyPartWearCapability { CanWear = true }
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    [Test]
    public void Validate_wearCapabilityNegativeMaxWearSlots_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            WearCapabilities = new Dictionary<BodyPartType, BodyPartWearCapability>
            {
                [BodyPartType.Torso] = new BodyPartWearCapability { MaxWearSlots = -1 }
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    // ── SeveranceBleedRates ──────────────────────────────────────

    [Test]
    public void Validate_severanceBleedRateNegative_throwsInvalidOperationException()
    {
        var definition = MakeMinimalDefinition() with
        {
            SeveranceBleedRates = new Dictionary<BodyPartType, float>
            {
                [BodyPartType.Torso] = -0.5f
            }
        };
        Assert.Throws<InvalidOperationException>(() => SpeciesDataValidator.Validate(definition));
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static SpeciesDefinition MakeMinimalDefinition() =>
        MakeDefinition("test_species", new List<BodyPartSlotTemplate>
        {
            MakeSlot(BodyPartType.Head),
            MakeSlot(BodyPartType.Torso),
        });

    private static SpeciesDefinition MakeDefinition(
        string speciesId = "test_species",
        IReadOnlyList<BodyPartSlotTemplate>? slots = null)
    {
        return new SpeciesDefinition(
            SpeciesId: speciesId,
            DisplayName: "Test Species",
            BodyPartSlots: slots ?? new List<BodyPartSlotTemplate> { MakeSlot(BodyPartType.Torso) },
            DefaultBodyMaterialId: new DefinitionId("mat_flesh"),
            MinTotalHeight: 1.5,
            MaxTotalHeight: 2.0);
    }

    private static BodyPartSlotTemplate MakeSlot(BodyPartType partType)
    {
        return new BodyPartSlotTemplate(
            PartType: partType,
            MinCount: 1,
            MaxCount: 1,
            MinWidth: 0.3,
            MaxWidth: 0.4,
            MinHeight: 0.2,
            MaxHeight: 0.3,
            MinDepth: 0.2,
            MaxDepth: 0.3,
            MaterialOverride: null,
            BleedRateMultiplier: 1.0,
            Tissues: new List<BodyPartTissue> { BodyPartTissue.Skin, BodyPartTissue.Flesh });
    }
}
