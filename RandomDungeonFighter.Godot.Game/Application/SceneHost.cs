using Godot;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Owns mounted scene nodes, not their game state. Use only on the Godot main thread.</summary>
public sealed class SceneHost(Node3D worldRoot, Control screenRoot)
{
    public void ShowWorld(Node3D? world) => Replace(worldRoot, world);
    public void ShowScreen(Control? screen) => Replace(screenRoot, screen);
    public void Clear()
    {
        ShowScreen(null);
        ShowWorld(null);
    }

    private static void Replace(Node root, Node? next)
    {
        if (next is not null && next.GetParent() is not null)
            throw new ArgumentException("A scene must be detached before mounting.", nameof(next));

        foreach (var child in root.GetChildren())
        {
            root.RemoveChild(child);
            child.QueueFree();
        }

        if (next is not null)
            root.AddChild(next);
    }
}
