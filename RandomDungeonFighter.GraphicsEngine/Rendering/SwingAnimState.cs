using Nez;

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

    public void Activate()
    {
        IsActive = true;
        Timer = Duration;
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
