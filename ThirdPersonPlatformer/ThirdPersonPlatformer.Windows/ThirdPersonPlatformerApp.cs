using System.IO;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using ThirdPersonPlatformer;

// Parse optional --config <path> argument written by the MonoGame launcher.
SessionConfig? config = null;
for (var i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--config" && File.Exists(args[i + 1]))
    {
        config = SessionConfigSerializer.FromJson(File.ReadAllText(args[i + 1]));
        break;
    }
}

using var game = new DungeonGame { ConfigOverride = config };
game.Run();

