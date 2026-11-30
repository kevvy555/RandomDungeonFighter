using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping
{
    public static partial class DtoMapping
    {
        public static ItemDto ToDto(this ItemInstance item)
        {
            return new ItemDto
            {
                SchemaVersion = item.SchemaVersion.Value,
                DefinitionVersion = item.DefinitionVersion.Value,
                ItemId = item.ItemId.Value.ToString("D"),
                Name = item.Name,
                RootPartId = item.RootPartId.Value.ToString("D"),
                LifecycleState = item.LifecycleState.ToString(),
                Stress=new ItemStressDto{CurrentStress=item.StressState.CurrentStress,MaxTolerance=item.StressState.MaxTolerance,
                    ConnectionStress=new(item.StressState.ConnectionStress)},
                Magic=new ItemMagicDto{CurrentEnergy=item.MagicState.CurrentEnergy,MaxEnergy=item.MagicState.MaxEnergy,
                    InstabilityLevel=item.MagicState.InstabilityLevel,MagicDependentJoints=item.MagicState.MagicDependentJoints.OrderBy(x=>x,StringComparer.Ordinal).ToList(),
                    IsMagicDependent=item.MagicState.IsMagicDependent,PassiveDrainPerMinuteEstimate=item.MagicState.PassiveDrainPerMinuteEstimate},
                OwnerCharacterId = item.OwnerCharacterId?.Value.ToString("D"),
                IsPlaceable = item.IsPlaceable,
                IsWearable = item.IsWearable,
                EquipMode = item.EquipMode.ToString(),
                IsScrap = item.IsScrap,
                PhysicalLifecycleState = (int)item.PhysicalLifecycleState,
                ArmourCoverage = item.ArmourCoverage?.Select(ac => new ArmourPartCoverageDto
                {
                    ItemPartId = ac.ItemPartId.Value.ToString("D"), BodyPartId = ac.BodyPartId.Value.ToString("D"),
                    CoveragePercent = ac.CoveragePercent, ThicknessAtPart = ac.ThicknessAtPart,
                    CurrentDurability = ac.Durability, MaxDurability = ac.MaxDurability
                }).ToList(),
                Tags = item.Tags.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                Parts = item.Parts.Values
                    .OrderBy(p => p.PartId.Value)
                    .Select(p => p.ToDto())
                    .ToList(),
                Connections = item.Connections
                    .OrderBy(c => c.ParentPartId.Value)
                    .ThenBy(c => c.ChildPartId.Value)
                    .ThenBy(c => c.AnchorKind)
                    .ThenBy(c => c.AnchorSlotId ?? string.Empty, StringComparer.Ordinal)
                    .Select(c => c.ToDto())
                    .ToList()
            };
        }

        public static PartDto ToDto(this ItemPartComponent part)
        {
            return new PartDto
            {
                PartId = part.PartId.Value.ToString("D"),
                DefinitionId = part.DefinitionId.Value,
                MaterialId = part.MaterialId.Value,
                MQ = part.MQ,
                AQ = part.AQ,
                Width = part.Width,
                Height = part.Height,
                Depth = part.Depth,
                Transform = new TransformDto
                {
                    X = part.Transform.X,
                    Y = part.Transform.Y,
                    Z = part.Transform.Z,
                    RotationDeg = part.Transform.RotationDeg,
                    RotationXDeg = part.Transform.RotationXDeg,
                    RotationYDeg = part.Transform.RotationYDeg,
                    ScaleX = part.Transform.ScaleX,
                    ScaleY = part.Transform.ScaleY,
                    ScaleZ = part.Transform.ScaleZ
                },
                Durability = new DurabilityDto { Current01 = part.Durability.Current01 },
                Instability = new InstabilityDto { Current = part.Instability.Current },
                Compartment = part.Compartment is { } compartment ? ToCompartmentDto(compartment) : null
            };
        }

        public static ConnectionDto ToDto(this ConnectionInstance c)
        {
            return new ConnectionDto
            {
                ParentPartId = c.ParentPartId.Value.ToString("D"),
                ChildPartId = c.ChildPartId.Value.ToString("D"),
                AnchorKind = c.AnchorKind.ToString(),
                AnchorSlotId = c.AnchorSlotId
            };
        }

        public static ItemInstance ToDomain(this ItemDto dto)
        {
            var schema = new SchemaVersion(dto.SchemaVersion);
            var defVer = new DefinitionVersion(dto.DefinitionVersion);

            var itemId = new EntityId(Guid.Parse(dto.ItemId));
            var rootId = new EntityId(Guid.Parse(dto.RootPartId));

            var item = new ItemInstance(schema, defVer, itemId, rootId)
            {
                Name = dto.Name, IsPlaceable = dto.IsPlaceable, IsWearable = dto.IsWearable,
                IsScrap = dto.IsScrap,
                PhysicalLifecycleState = (LifecycleState)dto.PhysicalLifecycleState
            };
            if(dto.Stress is { } stress)
            {
                item.StressState.CurrentStress=stress.CurrentStress;item.StressState.MaxTolerance=stress.MaxTolerance;
                foreach(var pair in stress.ConnectionStress)item.StressState.ConnectionStress.Add(pair.Key,pair.Value);
            }
            if(dto.Magic is { } magic)
            {
                item.MagicState.CurrentEnergy=magic.CurrentEnergy;item.MagicState.MaxEnergy=magic.MaxEnergy;
                item.MagicState.InstabilityLevel=magic.InstabilityLevel;item.MagicState.IsMagicDependent=magic.IsMagicDependent;
                item.MagicState.PassiveDrainPerMinuteEstimate=magic.PassiveDrainPerMinuteEstimate;
                item.MagicState.MagicDependentJoints.UnionWith(magic.MagicDependentJoints);
            }
            if (Enum.TryParse<EquipMode>(dto.EquipMode, out var equipMode)) item.EquipMode = equipMode;
            item.ArmourCoverage = dto.ArmourCoverage?.Select(ac => new ArmourPartCoverage
            {
                ItemPartId = new EntityId(Guid.Parse(ac.ItemPartId)), BodyPartId = new EntityId(Guid.Parse(ac.BodyPartId)),
                CoveragePercent = ac.CoveragePercent, ThicknessAtPart = ac.ThicknessAtPart,
                Durability = ac.CurrentDurability, MaxDurability = ac.MaxDurability
            }).ToList();

            if (Enum.TryParse<ItemLifecycleState>(dto.LifecycleState, ignoreCase: true, out var state))
                item.LifecycleState = state;

            if (!string.IsNullOrWhiteSpace(dto.OwnerCharacterId))
                item.OwnerCharacterId = new EntityId(Guid.Parse(dto.OwnerCharacterId));

            foreach (var t in dto.Tags ?? new List<string>())
                item.Tags.Add(t);

            foreach (var pDto in dto.Parts ?? new List<PartDto>())
            {
                var p = pDto.ToDomain();
                item.Parts[p.PartId] = p;
            }

            foreach (var cDto in dto.Connections ?? new List<ConnectionDto>())
                item.Connections.Add(cDto.ToDomain());

            return item;
        }

        public static ItemPartComponent ToDomain(this PartDto dto)
        {
            var part = new ItemPartComponent(
                new EntityId(Guid.Parse(dto.PartId)),
                new DefinitionId(dto.DefinitionId),
                new DefinitionId(dto.MaterialId),
                dto.MQ,
                dto.AQ,
                new Transform3D(dto.Transform.X, dto.Transform.Y, dto.Transform.Z,
                                dto.Transform.RotationDeg,
                                dto.Transform.ScaleX, dto.Transform.ScaleY, dto.Transform.ScaleZ,
                                dto.Transform.RotationXDeg, dto.Transform.RotationYDeg),
                new DurabilityState(dto.Durability.Current01),
                new InstabilityState(dto.Instability.Current),
                width: dto.Width,
                height: dto.Height,
                depth: dto.Depth
            );
            if (dto.Compartment is { } compartment) part.Compartment = FromCompartmentDto(compartment, part.PartId);
            return part;
        }

        public static CompartmentDto ToCompartmentDto(Compartment c) => new()
        {
            DisplayName = c.DisplayName, MaxVolume = c.MaxVolume, MaxWeight = c.MaxWeight,
            CurrentVolume = c.CurrentVolume, CurrentWeight = c.CurrentWeight,
            AccessSpeed = c.AccessSpeed, IsDetachable = c.IsDetachable,
            ContentIds = c.Contents.Select(id => id.Value.ToString("D")).ToList()
        };

        public static Compartment FromCompartmentDto(CompartmentDto dto, EntityId sourcePartId)
        {
            var c = new Compartment
            {
                SourcePartId = sourcePartId, DisplayName = dto.DisplayName,
                MaxVolume = dto.MaxVolume, MaxWeight = dto.MaxWeight,
                CurrentVolume = dto.CurrentVolume, CurrentWeight = dto.CurrentWeight,
                AccessSpeed = dto.AccessSpeed, IsDetachable = dto.IsDetachable
            };
            foreach (var id in dto.ContentIds ?? new()) c.Contents.Add(new EntityId(Guid.Parse(id)));
            return c;
        }

        public static ConnectionInstance ToDomain(this ConnectionDto dto)
        {
            var kind = Enum.TryParse<AnchorKind>(dto.AnchorKind, ignoreCase: true, out var k) ? k : AnchorKind.Major;
            return new ConnectionInstance(
                new EntityId(Guid.Parse(dto.ParentPartId)),
                new EntityId(Guid.Parse(dto.ChildPartId)),
                kind,
                dto.AnchorSlotId
            );
        }
    }
}
