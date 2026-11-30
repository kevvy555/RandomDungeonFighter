using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class ItemDto
    {
        public int SchemaVersion { get; set; }
        public string DefinitionVersion { get; set; } = string.Empty;

        public string ItemId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string RootPartId { get; set; } = string.Empty;

        public List<PartDto> Parts { get; set; } = new();
        public List<ConnectionDto> Connections { get; set; } = new();

        public List<string> Tags { get; set; } = new();
        public string? OwnerCharacterId { get; set; }

        public string LifecycleState { get; set; } = "Draft";
        public ItemStressDto? Stress {get;set;}
        public ItemMagicDto? Magic {get;set;}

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
        public int PhysicalLifecycleState { get; set; }
        public double? GameSecondsCreated { get; set; }

        // ── Armour Coverage (Phase 6) ────────────────────────────────
        public List<ArmourPartCoverageDto>? ArmourCoverage { get; set; }
    }

    public sealed class ItemStressDto
    {
        public double CurrentStress {get;set;}
        public double MaxTolerance {get;set;}=100;
        public Dictionary<string,double> ConnectionStress {get;set;}=new();
    }
    public sealed class ItemMagicDto
    {
        public double CurrentEnergy {get;set;}
        public double MaxEnergy {get;set;}=100;
        public double InstabilityLevel {get;set;}
        public List<string> MagicDependentJoints {get;set;}=new();
        public bool IsMagicDependent {get;set;}
        public double PassiveDrainPerMinuteEstimate {get;set;}
    }

    public sealed class PartDto
    {
        public string PartId { get; set; } = string.Empty;
        public string DefinitionId { get; set; } = string.Empty;
        public string MaterialId { get; set; } = string.Empty;

        public int MQ { get; set; }
        public int AQ { get; set; }

        /// <summary>Physical width in metres. Defaults to 1.0 for saves created before Phase 2.</summary>
        public double Width { get; set; } = 1.0;
        /// <summary>Physical height in metres. Defaults to 1.0 for saves created before Phase 2.</summary>
        public double Height { get; set; } = 1.0;
        /// <summary>Physical depth in metres. Defaults to 1.0 for saves created before Phase 2.</summary>
        public double Depth { get; set; } = 1.0;

        public TransformDto Transform { get; set; } = new();
        public DurabilityDto Durability { get; set; } = new();
        public InstabilityDto Instability { get; set; } = new();

        public CompartmentDto? Compartment { get; set; }
    }

    public sealed class ConnectionDto
    {
        public string ParentPartId { get; set; } = string.Empty;
        public string ChildPartId { get; set; } = string.Empty;

        public string AnchorKind { get; set; } = "Major";
        public string? AnchorSlotId { get; set; }
    }

    public sealed class TransformDto
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double RotationDeg { get; set; }
        public double RotationXDeg { get; set; }
        public double RotationYDeg { get; set; }
        public double ScaleX { get; set; } = 1.0;
        public double ScaleY { get; set; } = 1.0;
        public double ScaleZ { get; set; } = 1.0;
    }

    public sealed class DurabilityDto
    {
        public double Current01 { get; set; } = 1.0;
    }

    public sealed class InstabilityDto
    {
        public int Current { get; set; } = 0;
    }

    public sealed class CompartmentDto
    {
        public string DisplayName { get; set; } = string.Empty;
        public double MaxVolume { get; set; }
        public double MaxWeight { get; set; }
        public double CurrentVolume { get; set; }
        public double CurrentWeight { get; set; }
        public float AccessSpeed { get; set; } = 1.0f;
        public bool IsDetachable { get; set; }
        public List<string> ContentIds { get; set; } = new();
    }
}
