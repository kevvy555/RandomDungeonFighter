using System;
using System.IO;
using System.Text.Json;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>Round-trip JSON for particle tester state.</summary>
public static class ParticleGraphicsTestSerialization
{
    public const int CurrentSchemaVersion = 1;

    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Serialize(ParticleGraphicsTestSettings s)
    {
        var dto = ParticleGraphicsTestDto.FromSettings(s);
        dto.SchemaVersion = CurrentSchemaVersion;
        return JsonSerializer.Serialize(dto, Options);
    }

    public static void DeserializeInto(string json, ParticleGraphicsTestSettings target)
    {
        var dto = JsonSerializer.Deserialize<ParticleGraphicsTestDto>(json, Options);
        if (dto is null)
            throw new InvalidDataException("Invalid JSON.");
        if (dto.SchemaVersion != CurrentSchemaVersion)
            throw new InvalidDataException($"Unsupported schemaVersion {dto.SchemaVersion}.");

        dto.ApplyTo(target);
    }

    /// <summary>For unit tests: serialize defaults and parse back.</summary>
    public static bool TryRoundTrip(ParticleGraphicsTestSettings original, out ParticleGraphicsTestSettings roundTrip)
    {
        roundTrip = new ParticleGraphicsTestSettings();
        try
        {
            var json = Serialize(original);
            DeserializeInto(json, roundTrip);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>DTO shape kept Graphics-local (no Core dependency).</summary>
public sealed class ParticleGraphicsTestDto
{
    public int SchemaVersion { get; set; } = 1;

    public string EmitterType { get; set; } = nameof(ParticleEmitterType.Gravity);

    public bool InfiniteDuration { get; set; } = true;

    public float DurationSeconds { get; set; } = 1f;

    public uint MaxParticles { get; set; } = 80;

    public float EmissionRate { get; set; } = 25f;

    public bool SimulateInWorldSpace { get; set; } = true;

    public float SourcePositionVarianceX { get; set; }

    public float SourcePositionVarianceY { get; set; }

    public float Speed { get; set; }

    public float SpeedVariance { get; set; }

    public float ParticleLifespan { get; set; }

    public float ParticleLifespanVariance { get; set; }

    public float AngleDegrees { get; set; }

    public float AngleVarianceDegrees { get; set; }

    public float GravityX { get; set; }

    public float GravityY { get; set; }

    public float RadialAcceleration { get; set; }

    public float RadialAccelVariance { get; set; }

    public float TangentialAcceleration { get; set; }

    public float TangentialAccelVariance { get; set; }

    public byte StartR { get; set; }
    public byte StartG { get; set; }
    public byte StartB { get; set; }
    public byte StartA { get; set; }

    public byte FinishR { get; set; }
    public byte FinishG { get; set; }
    public byte FinishB { get; set; }
    public byte FinishA { get; set; }

    public byte StartVarR { get; set; }
    public byte StartVarG { get; set; }
    public byte StartVarB { get; set; }
    public byte StartVarA { get; set; }

    public byte FinishVarR { get; set; }
    public byte FinishVarG { get; set; }
    public byte FinishVarB { get; set; }
    public byte FinishVarA { get; set; }

    public float BaseStartParticleSize { get; set; }

    public float BaseStartParticleSizeVariance { get; set; }

    public float BaseFinishParticleSize { get; set; }

    public float BaseFinishParticleSizeVariance { get; set; }

    public float RotationStartDegrees { get; set; }

    public float RotationStartVarianceDegrees { get; set; }

    public float RotationEndDegrees { get; set; }

    public float RotationEndVarianceDegrees { get; set; }

    public float RadialMaxRadius { get; set; }

    public float RadialMaxRadiusVariance { get; set; }

    public float RadialMinRadius { get; set; }

    public float RadialMinRadiusVariance { get; set; }

    public float RotatePerSecondDegrees { get; set; }

    public float RotatePerSecondVarianceDegrees { get; set; }

    public int StartPresetIndex { get; set; }

    public int FinishPresetIndex { get; set; }

    public bool SameFinishAsStart { get; set; }

    public float EmitterVisualScale { get; set; } = 1f;

    public float LocalOffsetX { get; set; }

    public float LocalOffsetY { get; set; }

    public int BlendPresetIndex { get; set; }

    public int SpriteMode { get; set; }

    public bool CollisionEnabled { get; set; }

    public float CollisionRadiusScale { get; set; }

    public float CollisionElasticity { get; set; }

    public float CollisionFriction { get; set; }

    public float CollisionLifetimeLoss { get; set; }

    public float CollisionMinKillSpeedSquared { get; set; }

    public float CollisionGravityX { get; set; }

    public float CollisionGravityY { get; set; }

    public int CollisionLayersMask { get; set; }

    public static ParticleGraphicsTestDto FromSettings(ParticleGraphicsTestSettings s)
    {
        return new ParticleGraphicsTestDto
        {
            EmitterType = s.EmitterType.ToString(),
            InfiniteDuration = s.InfiniteDuration,
            DurationSeconds = s.DurationSeconds,
            MaxParticles = s.MaxParticles,
            EmissionRate = s.EmissionRate,
            SimulateInWorldSpace = s.SimulateInWorldSpace,
            SourcePositionVarianceX = s.SourcePositionVarianceX,
            SourcePositionVarianceY = s.SourcePositionVarianceY,
            Speed = s.Speed,
            SpeedVariance = s.SpeedVariance,
            ParticleLifespan = s.ParticleLifespan,
            ParticleLifespanVariance = s.ParticleLifespanVariance,
            AngleDegrees = s.AngleDegrees,
            AngleVarianceDegrees = s.AngleVarianceDegrees,
            GravityX = s.GravityX,
            GravityY = s.GravityY,
            RadialAcceleration = s.RadialAcceleration,
            RadialAccelVariance = s.RadialAccelVariance,
            TangentialAcceleration = s.TangentialAcceleration,
            TangentialAccelVariance = s.TangentialAccelVariance,
            StartR = s.StartColor.R,
            StartG = s.StartColor.G,
            StartB = s.StartColor.B,
            StartA = s.StartColor.A,
            FinishR = s.FinishColor.R,
            FinishG = s.FinishColor.G,
            FinishB = s.FinishColor.B,
            FinishA = s.FinishColor.A,
            StartVarR = s.StartColorVariance.R,
            StartVarG = s.StartColorVariance.G,
            StartVarB = s.StartColorVariance.B,
            StartVarA = s.StartColorVariance.A,
            FinishVarR = s.FinishColorVariance.R,
            FinishVarG = s.FinishColorVariance.G,
            FinishVarB = s.FinishColorVariance.B,
            FinishVarA = s.FinishColorVariance.A,
            BaseStartParticleSize = s.BaseStartParticleSize,
            BaseStartParticleSizeVariance = s.BaseStartParticleSizeVariance,
            BaseFinishParticleSize = s.BaseFinishParticleSize,
            BaseFinishParticleSizeVariance = s.BaseFinishParticleSizeVariance,
            RotationStartDegrees = s.RotationStartDegrees,
            RotationStartVarianceDegrees = s.RotationStartVarianceDegrees,
            RotationEndDegrees = s.RotationEndDegrees,
            RotationEndVarianceDegrees = s.RotationEndVarianceDegrees,
            RadialMaxRadius = s.RadialMaxRadius,
            RadialMaxRadiusVariance = s.RadialMaxRadiusVariance,
            RadialMinRadius = s.RadialMinRadius,
            RadialMinRadiusVariance = s.RadialMinRadiusVariance,
            RotatePerSecondDegrees = s.RotatePerSecondDegrees,
            RotatePerSecondVarianceDegrees = s.RotatePerSecondVarianceDegrees,
            StartPresetIndex = s.StartPresetIndex,
            FinishPresetIndex = s.FinishPresetIndex,
            SameFinishAsStart = s.SameFinishAsStart,
            EmitterVisualScale = s.EmitterVisualScale,
            LocalOffsetX = s.LocalOffsetX,
            LocalOffsetY = s.LocalOffsetY,
            BlendPresetIndex = s.BlendPresetIndex,
            SpriteMode = (int)s.SpriteMode,
            CollisionEnabled = s.CollisionEnabled,
            CollisionRadiusScale = s.CollisionRadiusScale,
            CollisionElasticity = s.CollisionElasticity,
            CollisionFriction = s.CollisionFriction,
            CollisionLifetimeLoss = s.CollisionLifetimeLoss,
            CollisionMinKillSpeedSquared = s.CollisionMinKillSpeedSquared,
            CollisionGravityX = s.CollisionGravityX,
            CollisionGravityY = s.CollisionGravityY,
            CollisionLayersMask = s.CollisionLayersMask
        };
    }

    public void ApplyTo(ParticleGraphicsTestSettings s)
    {
        if (!Enum.TryParse<ParticleEmitterType>(EmitterType, out var et))
            et = ParticleEmitterType.Gravity;
        s.EmitterType = et;

        s.InfiniteDuration = InfiniteDuration;
        s.DurationSeconds = DurationSeconds;
        s.MaxParticles = MaxParticles;
        s.EmissionRate = EmissionRate;
        s.SimulateInWorldSpace = SimulateInWorldSpace;
        s.SourcePositionVarianceX = SourcePositionVarianceX;
        s.SourcePositionVarianceY = SourcePositionVarianceY;
        s.Speed = Speed;
        s.SpeedVariance = SpeedVariance;
        s.ParticleLifespan = ParticleLifespan;
        s.ParticleLifespanVariance = ParticleLifespanVariance;
        s.AngleDegrees = AngleDegrees;
        s.AngleVarianceDegrees = AngleVarianceDegrees;
        s.GravityX = GravityX;
        s.GravityY = GravityY;
        s.RadialAcceleration = RadialAcceleration;
        s.RadialAccelVariance = RadialAccelVariance;
        s.TangentialAcceleration = TangentialAcceleration;
        s.TangentialAccelVariance = TangentialAccelVariance;
        s.StartColor = new Microsoft.Xna.Framework.Color(StartR, StartG, StartB, StartA);
        s.FinishColor = new Microsoft.Xna.Framework.Color(FinishR, FinishG, FinishB, FinishA);
        s.StartColorVariance = new Microsoft.Xna.Framework.Color(StartVarR, StartVarG, StartVarB, StartVarA);
        s.FinishColorVariance = new Microsoft.Xna.Framework.Color(FinishVarR, FinishVarG, FinishVarB, FinishVarA);
        s.BaseStartParticleSize = BaseStartParticleSize;
        s.BaseStartParticleSizeVariance = BaseStartParticleSizeVariance;
        s.BaseFinishParticleSize = BaseFinishParticleSize;
        s.BaseFinishParticleSizeVariance = BaseFinishParticleSizeVariance;
        s.RotationStartDegrees = RotationStartDegrees;
        s.RotationStartVarianceDegrees = RotationStartVarianceDegrees;
        s.RotationEndDegrees = RotationEndDegrees;
        s.RotationEndVarianceDegrees = RotationEndVarianceDegrees;
        s.RadialMaxRadius = RadialMaxRadius;
        s.RadialMaxRadiusVariance = RadialMaxRadiusVariance;
        s.RadialMinRadius = RadialMinRadius;
        s.RadialMinRadiusVariance = RadialMinRadiusVariance;
        s.RotatePerSecondDegrees = RotatePerSecondDegrees;
        s.RotatePerSecondVarianceDegrees = RotatePerSecondVarianceDegrees;
        s.StartPresetIndex = StartPresetIndex;
        s.FinishPresetIndex = FinishPresetIndex;
        s.SameFinishAsStart = SameFinishAsStart;
        s.EmitterVisualScale = EmitterVisualScale;
        s.LocalOffsetX = LocalOffsetX;
        s.LocalOffsetY = LocalOffsetY;
        s.BlendPresetIndex = BlendPresetIndex;
        s.SpriteMode = (ParticleGraphicsTestSpriteMode)SpriteMode;
        s.CollisionEnabled = CollisionEnabled;
        s.CollisionRadiusScale = CollisionRadiusScale;
        s.CollisionElasticity = CollisionElasticity;
        s.CollisionFriction = CollisionFriction;
        s.CollisionLifetimeLoss = CollisionLifetimeLoss;
        s.CollisionMinKillSpeedSquared = CollisionMinKillSpeedSquared;
        s.CollisionGravityX = CollisionGravityX;
        s.CollisionGravityY = CollisionGravityY;
        s.CollisionLayersMask = CollisionLayersMask;
    }
}
