using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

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
                RootPartId = item.RootPartId.Value.ToString("D"),
                LifecycleState = item.LifecycleState.ToString(),
                OwnerCharacterId = item.OwnerCharacterId?.Value.ToString("D"),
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
                    .ToList(),
                IsPlaceable = item.IsPlaceable,
                IsWearable = item.IsWearable,
                EquipMode = item.EquipMode.ToString(),
                IsScrap = item.IsScrap,
                ConnectionStress = item.StressState.ConnectionStress.Count > 0
                    ? item.StressState.ConnectionStress
                        .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                        .Select(kv => new ConnectionStressDto
                        {
                            JointKey = kv.Key,
                            AccumulatedDamage = kv.Value
                        })
                        .ToList()
                    : null,
                ArmourCoverage = item.ArmourCoverage is { Count: > 0 }
                    ? item.ArmourCoverage.Select(ac => new ArmourPartCoverageDto
                    {
                        ItemPartId = ac.ItemPartId.Value.ToString("D"),
                        BodyPartId = ac.BodyPartId.Value.ToString("D"),
                        CoveragePercent = ac.CoveragePercent,
                        ThicknessAtPart = ac.ThicknessAtPart,
                        ArmourVolumeAtPart = ac.ArmourVolumeAtPart,
                        ArmourMassAtPart = ac.ArmourMassAtPart,
                        MaterialStructuralStrength = ac.MaterialStructuralStrength,
                        MaterialDurability = ac.MaterialDurability,
                        MaterialDensity = ac.MaterialDensity,
                        ProtectionRating = ac.ProtectionRating,
                        WearResistance = ac.WearResistance,
                        CurrentDurability = ac.Durability,
                        MaxDurability = ac.MaxDurability,
                    }).ToList()
                    : null,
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
                    ScaleX = part.Transform.ScaleX,
                    ScaleY = part.Transform.ScaleY,
                    ScaleZ = part.Transform.ScaleZ
                },
                Durability = new DurabilityDto { Current01 = part.Durability.Current01 },
                Instability = new InstabilityDto { Current = part.Instability.Current },
                Compartment = part.Compartment is { } c
                    ? new CompartmentDto
                    {
                        MaxVolume = c.MaxVolume,
                        MaxWeight = c.MaxWeight,
                        CurrentVolume = c.CurrentVolume,
                        CurrentWeight = c.CurrentWeight,
                        AccessSpeed = c.AccessSpeed,
                        IsDetachable = c.IsDetachable,
                        ContentIds = c.Contents.Select(id => id.Value.ToString("D")).ToList(),
                    }
                    : null,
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

        public static ItemInstance ToDomain(this ItemDto dto, IDefinitionStore? definitionStore = null)
        {
            var schema = new SchemaVersion(dto.SchemaVersion);
            var defVer = new DefinitionVersion(dto.DefinitionVersion);

            var itemId = new EntityId(Guid.Parse(dto.ItemId));
            var rootId = new EntityId(Guid.Parse(dto.RootPartId));

            var item = new ItemInstance(schema, defVer, itemId, rootId);

            if (Enum.TryParse<ItemLifecycleState>(dto.LifecycleState, ignoreCase: true, out var state))
                item.LifecycleState = state;

            if (!string.IsNullOrWhiteSpace(dto.OwnerCharacterId))
                item.OwnerCharacterId = new EntityId(Guid.Parse(dto.OwnerCharacterId));

            foreach (var t in dto.Tags ?? new List<string>())
                item.Tags.Add(t);

            foreach (var pDto in dto.Parts ?? new List<PartDto>())
            {
                var p = pDto.ToDomain(definitionStore);
                item.Parts[p.PartId] = p;
            }

            foreach (var cDto in dto.Connections ?? new List<ConnectionDto>())
                item.Connections.Add(cDto.ToDomain());

            item.IsScrap = dto.IsScrap;
            item.IsPlaceable = dto.IsPlaceable;
            item.IsWearable = dto.IsWearable;
            if (!string.IsNullOrWhiteSpace(dto.EquipMode)
                && Enum.TryParse<EquipMode>(dto.EquipMode, ignoreCase: true, out var equipMode))
                item.EquipMode = equipMode;

            if (dto.ConnectionStress is { Count: > 0 })
            {
                foreach (var cs in dto.ConnectionStress)
                {
                    if (!string.IsNullOrWhiteSpace(cs.JointKey))
                        item.StressState.ConnectionStress[cs.JointKey] = cs.AccumulatedDamage;
                }
            }

            if (dto.ArmourCoverage is { Count: > 0 })
            {
                item.ArmourCoverage = new List<ArmourPartCoverage>(dto.ArmourCoverage.Count);
                foreach (var ac in dto.ArmourCoverage)
                {
                    if (Guid.TryParse(ac.ItemPartId, out var ipGuid)
                        && Guid.TryParse(ac.BodyPartId, out var bpGuid))
                    {
                        item.ArmourCoverage.Add(new ArmourPartCoverage
                        {
                            ItemPartId = new EntityId(ipGuid),
                            BodyPartId = new EntityId(bpGuid),
                            CoveragePercent = ac.CoveragePercent,
                            ThicknessAtPart = ac.ThicknessAtPart,
                            ArmourVolumeAtPart = ac.ArmourVolumeAtPart,
                            ArmourMassAtPart = ac.ArmourMassAtPart,
                            MaterialStructuralStrength = ac.MaterialStructuralStrength,
                            MaterialDurability = ac.MaterialDurability,
                            MaterialDensity = ac.MaterialDensity,
                            ProtectionRating = ac.ProtectionRating,
                            WearResistance = ac.WearResistance,
                            Durability = ac.CurrentDurability,
                            MaxDurability = ac.MaxDurability,
                        });
                    }
                }
            }

            return item;
        }

        public static ItemPartComponent ToDomain(this PartDto dto, IDefinitionStore? definitionStore = null)
        {
            var part = new ItemPartComponent(
                new EntityId(Guid.Parse(dto.PartId)),
                new DefinitionId(dto.DefinitionId),
                new DefinitionId(dto.MaterialId),
                dto.MQ,
                dto.AQ,
                new Transform3D(dto.Transform.X, dto.Transform.Y, dto.Transform.Z,
                                dto.Transform.RotationDeg,
                                dto.Transform.ScaleX, dto.Transform.ScaleY, dto.Transform.ScaleZ),
                new DurabilityState(dto.Durability?.Current01 ?? 1.0),
                new InstabilityState(dto.Instability?.Current ?? 0),
                width: dto.Width,
                height: dto.Height,
                depth: dto.Depth
            );

            ItemPartLibraryExtents.TryApplyCanonicalExtents(part, definitionStore);

            if (dto.Compartment is { } cd)
            {
                var compartment = new Compartment
                {
                    SourcePartId = part.PartId,
                    MaxVolume = cd.MaxVolume,
                    MaxWeight = cd.MaxWeight,
                    CurrentVolume = cd.CurrentVolume,
                    CurrentWeight = cd.CurrentWeight,
                    AccessSpeed = cd.AccessSpeed,
                    IsDetachable = cd.IsDetachable,
                };
                foreach (var idStr in cd.ContentIds ?? new List<string>())
                {
                    if (Guid.TryParse(idStr, out var g))
                        compartment.Contents.Add(new EntityId(g));
                }

                part.Compartment = compartment;
            }

            return part;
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
