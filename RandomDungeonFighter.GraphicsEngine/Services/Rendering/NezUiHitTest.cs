using Nez.UI;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Small Nez UI helpers for input routing (e.g. deciding when game-level scroll zoom should yield to HUD).
/// </summary>
public static class NezUiHitTest
{
    public static bool IsDescendantOf(Element? hit, Element? ancestor)
    {
        if (ancestor is null)
            return false;

        for (var n = hit; n is not null; n = n.GetParent())
        {
            if (ReferenceEquals(n, ancestor))
                return true;
        }

        return false;
    }
}
