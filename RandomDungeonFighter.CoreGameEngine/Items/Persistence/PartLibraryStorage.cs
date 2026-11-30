using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public sealed class PartLibraryStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public PartLibraryStorage(string filePath)
        {
            FilePath = filePath;
        }

        public string FilePath { get; }

        public IReadOnlyList<PartAuthoringDefinition> Load(bool requireValidDocument = false)
        {
            if (!File.Exists(FilePath))
                return new List<PartAuthoringDefinition>();

            var json = File.ReadAllText(FilePath);
            if (requireValidDocument)
            {
                using var document = JsonDocument.Parse(json,new JsonDocumentOptions
                {
                    AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip
                });
                if(document.RootElement.ValueKind!=JsonValueKind.Object||
                   !document.RootElement.TryGetProperty("Parts",out var parts)||
                   parts.ValueKind!=JsonValueKind.Array)
                    throw new InvalidDataException("Part library must contain a Parts array.");
            }
            var dto = JsonSerializer.Deserialize<PartLibraryDto>(json, Options);
            if (dto?.Parts == null)
                return new List<PartAuthoringDefinition>();

            return dto.Parts.Select(ToDefinition).ToList();
        }

        public void Save(IReadOnlyList<PartAuthoringDefinition> parts)
        {
            var dto = new PartLibraryDto
            {
                Parts = parts.Select(ToDto).ToList()
            };

            var json = JsonSerializer.Serialize(dto, Options);
            AtomicFileWriter.WriteAllTextAtomic(FilePath, json);
        }

        public static string GetDefaultPath()
            => Path.Combine(AppContext.BaseDirectory, "part-library.json");

        private static PartAuthoringDefinition ToDefinition(PartDefinitionDto dto)
        {
            var anchors = dto.Anchors.Select(a => new AnchorAuthoringDef(
                AnchorSlotId: a.AnchorSlotId,
                Kind: Enum.TryParse<AnchorKind>(a.Kind, out var kind) ? kind : AnchorKind.Major,
                NormalizedX: a.NormalizedX,
                NormalizedY: a.NormalizedY,
                AllowsMultipleChildren: a.AllowsMultipleChildren,
                MaxChildren: a.MaxChildren,
                SnapRotationDeg: a.SnapRotationDeg,
                SnapRadiusLocal: a.SnapRadiusLocal,
                Label: a.Label,
                ChildLocalSnapX: a.ChildLocalSnapX,
                ChildLocalSnapY: a.ChildLocalSnapY,
                NormalizedZ: a.NormalizedZ,
                ChildLocalSnapZ: a.ChildLocalSnapZ)).ToList();

            IReadOnlySet<MaterialCategory> allowedCategories = null;
            if (dto.AllowedMaterialCategories is { Count: > 0 })
            {
                var set = new HashSet<MaterialCategory>();
                foreach (var s in dto.AllowedMaterialCategories)
                {
                    if (Enum.TryParse<MaterialCategory>(s, out var mc))
                        set.Add(mc);
                }
                if (set.Count > 0)
                    allowedCategories = set;
            }

            return new PartAuthoringDefinition(
                Id: new DefinitionId(dto.Id),
                DisplayName: dto.DisplayName,
                Category: Enum.TryParse<PartCategory>(dto.Category, out var cat) ? cat : PartCategory.Structural,
                DefaultWidth: dto.DefaultWidth,
                DefaultHeight: dto.DefaultHeight,
                DefaultDepth: dto.DefaultDepth,
                Anchors: anchors,
                DefaultSprite: string.IsNullOrWhiteSpace(dto.SpriteAssetPath) ? null : new SpriteRef(dto.SpriteAssetPath),
                AllowedMaterialCategories: allowedCategories,
                CombatDamageType: Enum.TryParse<WeaponType>(dto.CombatDamageType, out var wt) ? wt : WeaponType.Blunt,
                ContactWeight: dto.ContactWeight,
                Thickness: dto.Thickness);
        }

        private static PartDefinitionDto ToDto(PartAuthoringDefinition def)
        {
            return new PartDefinitionDto
            {
                Id = def.Id.Value,
                DisplayName = def.DisplayName,
                Category = def.Category.ToString(),
                DefaultWidth = def.DefaultWidth,
                DefaultHeight = def.DefaultHeight,
                DefaultDepth = def.DefaultDepth,
                SpriteAssetPath = def.DefaultSprite?.AssetPath,
                AllowedMaterialCategories = def.AllowedMaterialCategories?.Select(c => c.ToString()).ToList(),
                CombatDamageType = def.CombatDamageType.ToString(),
                ContactWeight = def.ContactWeight,
                Thickness = def.Thickness,
                Anchors = def.Anchors.Select(a => new AnchorDefinitionDto
                {
                    AnchorSlotId = a.AnchorSlotId,
                    Kind = a.Kind.ToString(),
                    NormalizedX = a.NormalizedX,
                    NormalizedY = a.NormalizedY,
                    NormalizedZ = a.NormalizedZ,
                    AllowsMultipleChildren = a.AllowsMultipleChildren,
                    MaxChildren = a.MaxChildren,
                    SnapRotationDeg = a.SnapRotationDeg,
                    SnapRadiusLocal = a.SnapRadiusLocal,
                    Label = a.Label,
                    ChildLocalSnapX = a.ChildLocalSnapX,
                    ChildLocalSnapY = a.ChildLocalSnapY,
                    ChildLocalSnapZ = a.ChildLocalSnapZ
                }).ToList()
            };
        }
    }
}
