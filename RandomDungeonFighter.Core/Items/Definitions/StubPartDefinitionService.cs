using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Core.Items.Definitions
{
    /// <summary>
    /// Stub service for part definitions until real data is available.
    /// Provides sample parts for testing the crafting UI.
    /// </summary>
    public sealed class StubPartDefinitionService
    {
        private readonly List<PartDefStub> _parts = new();

        public StubPartDefinitionService()
        {
            InitializeSampleParts();
        }

        public IReadOnlyList<PartDefStub> GetAllParts() => _parts;

        public IReadOnlyList<PartDefStub> GetPartsByCategory(PartCategory category)
            => _parts.Where(p => p.Category == category).ToList();

        public PartDefStub? GetPartById(string id)
            => _parts.FirstOrDefault(p => p.Id == id);

        private void InitializeSampleParts()
        {
            // Structural parts
            _parts.Add(new PartDefStub
            {
                Id = "struct_pole_short",
                Name = "Short Pole",
                Category = PartCategory.Structural,
                Description = "A short wooden pole for weapon construction",
                DefaultWidth = 10,
                DefaultHeight = 100,
                MajorAnchorCount = 2,
                AugmentAnchorCount = 1
            });

            _parts.Add(new PartDefStub
            {
                Id = "struct_pole_long",
                Name = "Long Pole",
                Category = PartCategory.Structural,
                Description = "A long pole for extended reach weapons",
                DefaultWidth = 12,
                DefaultHeight = 200,
                MajorAnchorCount = 2,
                AugmentAnchorCount = 2
            });

            _parts.Add(new PartDefStub
            {
                Id = "struct_handle",
                Name = "Handle",
                Category = PartCategory.Structural,
                Description = "Standard weapon handle",
                DefaultWidth = 15,
                DefaultHeight = 60,
                MajorAnchorCount = 2,
                AugmentAnchorCount = 1
            });

            // Finishing parts
            _parts.Add(new PartDefStub
            {
                Id = "finish_blade_short",
                Name = "Short Blade",
                Category = PartCategory.Finishing,
                Description = "A short cutting blade",
                DefaultWidth = 30,
                DefaultHeight = 80,
                MajorAnchorCount = 1,
                AugmentAnchorCount = 2
            });

            _parts.Add(new PartDefStub
            {
                Id = "finish_blade_long",
                Name = "Long Blade",
                Category = PartCategory.Finishing,
                Description = "A long slashing blade",
                DefaultWidth = 35,
                DefaultHeight = 150,
                MajorAnchorCount = 1,
                AugmentAnchorCount = 3
            });

            _parts.Add(new PartDefStub
            {
                Id = "finish_axe_head",
                Name = "Axe Head",
                Category = PartCategory.Finishing,
                Description = "Heavy chopping head",
                DefaultWidth = 50,
                DefaultHeight = 60,
                MajorAnchorCount = 1,
                AugmentAnchorCount = 1
            });

            _parts.Add(new PartDefStub
            {
                Id = "finish_spear_point",
                Name = "Spear Point",
                Category = PartCategory.Finishing,
                Description = "Piercing spear tip",
                DefaultWidth = 20,
                DefaultHeight = 40,
                MajorAnchorCount = 1,
                AugmentAnchorCount = 1
            });

            // Augment parts
            _parts.Add(new PartDefStub
            {
                Id = "aug_gem_small",
                Name = "Small Gem",
                Category = PartCategory.Augment,
                Description = "Small magical gem socket",
                DefaultWidth = 8,
                DefaultHeight = 8,
                MajorAnchorCount = 0,
                AugmentAnchorCount = 0
            });

            _parts.Add(new PartDefStub
            {
                Id = "aug_spike",
                Name = "Spike",
                Category = PartCategory.Augment,
                Description = "Decorative or functional spike",
                DefaultWidth = 5,
                DefaultHeight = 15,
                MajorAnchorCount = 0,
                AugmentAnchorCount = 0
            });

            _parts.Add(new PartDefStub
            {
                Id = "aug_rune_slot",
                Name = "Rune Slot",
                Category = PartCategory.Augment,
                Description = "Socket for magical runes",
                DefaultWidth = 10,
                DefaultHeight = 10,
                MajorAnchorCount = 0,
                AugmentAnchorCount = 1
            });
        }
    }

    /// <summary>
    /// Stub part definition for UI prototyping.
    /// Replace with real PartDef once definition system is fully implemented.
    /// </summary>
    public sealed class PartDefStub
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public PartCategory Category { get; init; }
        public string Description { get; init; } = string.Empty;
        public double DefaultWidth { get; init; }
        public double DefaultHeight { get; init; }
        public int MajorAnchorCount { get; init; }
        public int AugmentAnchorCount { get; init; }
    }
}
