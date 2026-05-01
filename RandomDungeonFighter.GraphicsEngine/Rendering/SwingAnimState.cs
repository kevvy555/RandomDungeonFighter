using System;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Shared mutable state for the player weapon-swing animation.
/// Held by the scene; read by DungeonTileRenderer, written by MiningSwingHandler.
/// </summary>
internal sealed class SwingAnimState
{
    public bool IsActive;
    public float Timer;
    public const float Duration = 0.25f;
    public const float ArcDeg = 90f;

    /// <summary>Duration passed to the last <see cref="Activate(float, MeleeSwingType)"/>; used for normalized phase.</summary>
    public float TotalDurationSeconds { get; private set; } = Duration;

    /// <summary>Swing style for this activation (combat channel + visual parity).</summary>
    public MeleeSwingType ActiveSwingType { get; private set; } = MeleeSwingType.Forward;

    /// <summary>0 at swing start, 1 at swing end (while active).</summary>
    public float NormalizedTime01 =>
        !IsActive || TotalDurationSeconds <= 1e-6f
            ? 0f
            : 1f - (Timer / TotalDurationSeconds);

    public void Activate() => Activate(Duration, MeleeSwingType.Forward);

    /// <param name="durationSeconds">Visible swing length; use longer when injury slows attack rate.</param>
    public void Activate(float durationSeconds, MeleeSwingType swingType = MeleeSwingType.Forward)
    {
        IsActive = true;
        Timer = durationSeconds;
        TotalDurationSeconds = (float)Math.Max(durationSeconds, 1e-4);
        ActiveSwingType = swingType;
    }

    public void Tick(float deltaTime)
    {
        if (!IsActive) return;
        Timer -= deltaTime;
        if (Timer <= 0f)
        {
            IsActive = false;
            Timer = 0f;
        }
    }
}
