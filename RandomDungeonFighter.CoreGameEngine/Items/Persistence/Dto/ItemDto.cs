using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class ItemDto
    {
        public int SchemaVersion { get; set; }
        public string DefinitionVersion { get; set; } = string.Empty;

        public string ItemId { get; set; } = string.Empty;
        public string RootPartId { get; set; } = string.Empty;

        public List<PartDto> Parts { get; set; } = new();
        public List<ConnectionDto> Connections { get; set; } = new();

        public List<string> Tags { get; set; } = new();
        public string? OwnerCharacterId { get; set; }

        public string LifecycleState { get; set; } = "Draft";

        // ── Placement ────────────────────────────────────────────────
        public bool IsPlaceable { get; set; }
        public bool IsWearable { get; set; }
        public string? EquipMode { get; set; }

        // ── Container ────────────────────────────────────────────────
        public double? MaxVolume { get; set; }
        public double? MaxWeight { get; set; }
        public List<Guid>? ContainedItemIds { get; set; }

        // ── Scrap / Lifecycle ─────────────────────────────────────────
        public bool IsScrap { get; set; }
        public double? GameSecondsCreated { get; set; }

        // ── Armour Coverage (Phase 6) ────────────────────────────────
        public List<ArmourPartCoverageDto>? ArmourCoverage { get; set; }

        /// <summary>Per-joint accumulated impact damage (weapon stress state).</summary>
        public List<ConnectionStressDto>? ConnectionStress { get; set; }
    }
}
