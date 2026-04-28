using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Creates and configures Nez <see cref="ParticleEmitter"/> instances for
/// blood drip particles that flow along the room's floor direction at the
/// leading edge of a blood pool.
/// </summary>
internal static class BloodDripEmitterFactory
{
    private const float BaseEmissionRate = 30f;
    private const float BaseSpeed = 40f;
    private const float LifespanSec = 0.8f;
    private const float StartSize = 2.5f;
    private const float FinishSize = 4f;
    private const uint DefaultMaxParticles = 80;
    private const float AngleVarianceDeg = 15f;

    /// <summary>
    /// Creates a configured <see cref="ParticleEmitter"/> and its config for blood drip particles.
    /// The caller must add the emitter to a Nez <see cref="Nez.Entity"/>.
    /// The returned config reference can be mutated each frame to adjust emission rate.
    /// </summary>
    public static (ParticleEmitter Emitter, ParticleEmitterConfig Config) Create(
        uint bloodColorPacked,
        float flowDirX, float flowDirY,
        double initialBloodLitres)
    {
        var r = (int)((bloodColorPacked >> 24) & 0xFF);
        var g = (int)((bloodColorPacked >> 16) & 0xFF);
        var b = (int)((bloodColorPacked >> 8) & 0xFF);

        var startColor = new Color(r, g, b, 200);
        var finishColor = new Color(r, g, b, 0);

        var flowAngle = MathF.Atan2(flowDirY, flowDirX);
        var angleDeg = MathHelper.ToDegrees(flowAngle);

        var intensityScale = (float)Math.Clamp(initialBloodLitres / 0.5, 0.2, 3.0);

        var config = new ParticleEmitterConfig
        {
            EmitterType = ParticleEmitterType.Gravity,
            Duration = -1f,
            MaxParticles = DefaultMaxParticles,
            EmissionRate = BaseEmissionRate * intensityScale,

            Speed = BaseSpeed * intensityScale,
            SpeedVariance = BaseSpeed * 0.3f,

            Angle = angleDeg,
            AngleVariance = AngleVarianceDeg,

            Gravity = new Vector2(flowDirX * 20f, flowDirY * 20f),

            StartColor = startColor,
            StartColorVariance = new Color(10, 5, 5, 30),
            FinishColor = finishColor,
            FinishColorVariance = new Color(5, 3, 3, 10),

            StartParticleSize = StartSize * intensityScale,
            StartParticleSizeVariance = 1f,
            FinishParticleSize = FinishSize * intensityScale,
            FinishParticleSizeVariance = 1.5f,

            ParticleLifespan = LifespanSec,
            ParticleLifespanVariance = 0.2f,

            SourcePositionVariance = new Vector2(4f, 4f),

            SimulateInWorldSpace = true,

            BlendFuncSource = Blend.SourceAlpha,
            BlendFuncDestination = Blend.InverseSourceAlpha
        };

        var emitter = new ParticleEmitter(config, playOnAwake: false);
        return (emitter, config);
    }

    /// <summary>
    /// Adjusts the emission rate and speed of an emitter's config based on the
    /// current drain ratio (1.0 = full, 0.0 = empty). Call each frame.
    /// </summary>
    public static void UpdateDrainRate(ParticleEmitterConfig config, double remainingRatio, double initialBloodLitres)
    {
        var intensityScale = (float)Math.Clamp(initialBloodLitres / 0.5, 0.2, 3.0);
        var ratioF = (float)Math.Max(remainingRatio, 0.0);

        config.EmissionRate = BaseEmissionRate * intensityScale * ratioF;
        config.Speed = BaseSpeed * intensityScale * (0.3f + 0.7f * ratioF);
    }
}
