namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;

/// <summary>
/// Bootstrap constants and guards for <see cref="DungeonGameScene"/> partials.
/// </summary>
public static class DungeonGameSceneBootstrapPolicy
{
    public const float PlayerCollisionRadiusTiles = 0.1f;
    public const int HudRenderLayer = 999;
    public const int ParticleRenderLayer = 998;
    public const float DebugCameraSpeed = 15f;
    public const float PlayerMeleeBaseRecoverySeconds = 0.35f;
    public const float FootstepDistanceThreshold = 0.55f;

    public static bool ShouldSyncCollisionFromBodyParts(int bodyPartCount) => bodyPartCount > 0;
}
