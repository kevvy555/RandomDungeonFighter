using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public sealed class ItemSerializer : IItemSerializer
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public ItemInstanceDto ToDto(ItemInstance item)
        {
            return new ItemInstanceDto(
                SchemaVersion: item.SchemaVersion.Value.ToString(),
                DefinitionVersion: item.DefinitionVersion.Value,
                ItemId: item.ItemId.Value.ToString(),
                RootPartId: item.RootPartId.Value.ToString(),
                LifecycleState: item.LifecycleState.ToString(),
                Parts: item.Parts.Values
                    .OrderBy(p => p.PartId.Value)
                    .Select(p => ToDto(p))
                    .ToList(),
                Connections: item.Connections
                    .OrderBy(c => c.AnchorKind)
                    .ThenBy(c => c.ParentPartId.Value)
                    .ThenBy(c => c.ChildPartId.Value)
                    .ThenBy(c => c.AnchorSlotId, StringComparer.Ordinal)
                    .Select(ToDto)
                    .ToList()
            )
            {
                IsScrap = item.IsScrap,
                ArmourCoverage = item.ArmourCoverage is { Count: > 0 }
                    ? item.ArmourCoverage.Select(ac => new ArmourPartCoverageDto
                    {
                        ItemPartId = ac.ItemPartId.Value.ToString(),
                        BodyPartId = ac.BodyPartId.Value.ToString(),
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

        public ItemInstance FromDto(ItemInstanceDto dto)
        {
            var schema = new SchemaVersion(int.Parse(dto.SchemaVersion));
            var defs = new DefinitionVersion(dto.DefinitionVersion);

            var itemId = new EntityId(Guid.Parse(dto.ItemId));
            var rootId = new EntityId(Guid.Parse(dto.RootPartId));

            var item = new ItemInstance(schema, defs, itemId, rootId);

            // Parts
            foreach (var p in dto.Parts.OrderBy(p => p.PartId, StringComparer.Ordinal))
            {
                var pi = FromDto(p);
                item.Parts[pi.PartId] = pi;
            }

            // Connections
            item.Connections.Clear();
            foreach (var c in dto.Connections
                .OrderBy(c => c.AnchorKind, StringComparer.Ordinal)
                .ThenBy(c => c.ParentPartId, StringComparer.Ordinal)
                .ThenBy(c => c.ChildPartId, StringComparer.Ordinal)
                .ThenBy(c => c.AnchorSlotId, StringComparer.Ordinal))
            {
                item.Connections.Add(FromDto(c));
            }

            // Lifecycle
            if (Enum.TryParse<ItemLifecycleState>(dto.LifecycleState, out var ls))
                item.LifecycleState = ls;

            // Scrap flag
            item.IsScrap = dto.IsScrap;

            // Armour coverage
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

            // Runtime-only state is intentionally not loaded (StressState/MagicState reset)

            return item;
        }

        public PartInstanceDto ToDto(ItemPartComponent part)
        {
            return new PartInstanceDto(
                PartId: part.PartId.Value.ToString(),
                DefinitionId: part.DefinitionId.Value,
                MaterialId: part.MaterialId.Value,
                MQ: part.MQ,
                AQ: part.AQ,
                Transform: new TransformDto
                {
                    X = part.Transform.X,
                    Y = part.Transform.Y,
                    Z = part.Transform.Z,
                    RotationDeg = part.Transform.RotationDeg,
                    ScaleX = part.Transform.ScaleX,
                    ScaleY = part.Transform.ScaleY,
                    ScaleZ = part.Transform.ScaleZ
                })
            {
                Compartment = part.Compartment is { } c ? new CompartmentDto
                {
                    MaxVolume = c.MaxVolume,
                    MaxWeight = c.MaxWeight,
                    CurrentVolume = c.CurrentVolume,
                    CurrentWeight = c.CurrentWeight,
                    AccessSpeed = c.AccessSpeed,
                    IsDetachable = c.IsDetachable,
                    ContentIds = c.Contents.Select(id => id.Value.ToString()).ToList(),
                } : null,
            };
        }

        public ItemPartComponent FromDto(PartInstanceDto dto)
        {
            var part = new ItemPartComponent(
                componentId: new EntityId(Guid.Parse(dto.PartId)),
                definitionId: new DefinitionId(dto.DefinitionId),
                materialId: new DefinitionId(dto.MaterialId),
                mq: dto.MQ,
                aq: dto.AQ,
                transform: new Transform3D(dto.Transform.X, dto.Transform.Y, dto.Transform.Z,
                                           dto.Transform.RotationDeg,
                                           dto.Transform.ScaleX, dto.Transform.ScaleY, dto.Transform.ScaleZ),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0),
                width: 1.0, height: 1.0, depth: 1.0);

            // Restore compartment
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
                foreach (var idStr in cd.ContentIds)
                {
                    if (Guid.TryParse(idStr, out var g))
                        compartment.Contents.Add(new EntityId(g));
                }
                part.Compartment = compartment;
            }

            return part;
        }

        public ConnectionInstanceDto ToDto(ConnectionInstance c)
        {
            return new ConnectionInstanceDto(
                ParentPartId: c.ParentPartId.Value.ToString(),
                ChildPartId: c.ChildPartId.Value.ToString(),
                AnchorKind: c.AnchorKind.ToString(),
                AnchorSlotId: c.AnchorSlotId);
        }

        public ConnectionInstance FromDto(ConnectionInstanceDto dto)
        {
            var anchorKind = Enum.Parse<AnchorKind>(dto.AnchorKind);
            return new ConnectionInstance(
                ParentPartId: new EntityId(Guid.Parse(dto.ParentPartId)),
                ChildPartId: new EntityId(Guid.Parse(dto.ChildPartId)),
                AnchorKind: anchorKind,
                AnchorSlotId: dto.AnchorSlotId);
        }

        public StatusEffectInstanceDto ToDto(StatusEffectInstance status)
        {
            return new StatusEffectInstanceDto(
                StatusId: status.StatusId.Value,
                SourceItemId: status.SourceItemId.Value.ToString(),
                TargetId: status.TargetId.Value.ToString(),
                Stacks: status.Stacks,
                RemainingSeconds: status.RemainingSeconds);
        }

        public StatusEffectInstance FromDto(StatusEffectInstanceDto dto)
        {
            return new StatusEffectInstance(
                StatusId: new DefinitionId(dto.StatusId),
                SourceItemId: new EntityId(Guid.Parse(dto.SourceItemId)),
                TargetId: new EntityId(Guid.Parse(dto.TargetId)),
                Stacks: dto.Stacks,
                RemainingSeconds: dto.RemainingSeconds);
        }

        public CharacterSnapshotDto ToDto(ICreatureStats character)
        {
            return new CharacterSnapshotDto(
                CharacterId: character.CharacterId.Value.ToString(),
                LifeforceCurrent: character.LifeforceCurrent,
                LifeforceMax: character.LifeforceMax,
                LifeforceRegenPerSecond: character.LifeforceRegenPerSecond,
                CurrentCarryMass: character.CurrentCarryMass,
                MaxCarryMass: character.MaxCarryMass,
                Strength: character.Strength,
                Dexterity: character.Dexterity,
                Intelligence: character.Intelligence,
                CraftingSkill: character.CraftingSkill);
        }

        public ICreatureStats FromDto(CharacterSnapshotDto dto)
        {
            var c = new MinimalCreatureStats(new EntityId(Guid.Parse(dto.CharacterId)))
            {
                LifeforceCurrent = dto.LifeforceCurrent,
                LifeforceMax = dto.LifeforceMax,
                LifeforceRegenPerSecond = dto.LifeforceRegenPerSecond,
                CurrentCarryMass = dto.CurrentCarryMass,
                MaxCarryMass = dto.MaxCarryMass,
                Strength = dto.Strength,
                Dexterity = dto.Dexterity,
                Intelligence = dto.Intelligence,
                CraftingSkill = dto.CraftingSkill
            };

            return c;
        }

        public string ToJson<T>(T dto, bool indented = true)
        {
            var opts = new JsonSerializerOptions(Options) { WriteIndented = indented };
            return JsonSerializer.Serialize(dto, opts);
        }

        public T FromJson<T>(string json)
        {
            var obj = JsonSerializer.Deserialize<T>(json, Options);
            if (obj is null) throw new InvalidOperationException("Failed to deserialize JSON.");
            return obj;
        }
    }
}
