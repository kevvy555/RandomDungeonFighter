using Microsoft.Xna.Framework;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Input;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Debug overlays and debug log display
    // -----------------------------------------------------------------------

    /// <summary>
    /// Keeps melee weapon hitbox debug geometry aligned with the player during the swing animation;
    /// clears it when collision debug is off or the swing has finished (avoids stale world-space boxes).
    /// </summary>
    private void UpdateMeleeHitboxDebugOverlayForFrame()
    {
        if (_creatureMeleeCombat is null)
            return;

        var collisionDbg = _renderState.Collision != ComponentRenderMode.Invisible;
        if (!collisionDbg)
        {
            _creatureMeleeCombat.ClearMeleeHitboxDebugSnapshot();
            return;
        }

        if (!_swingAnim.IsActive)
        {
            _creatureMeleeCombat.ClearMeleeHitboxDebugSnapshot();
            return;
        }

        var character = _characterService.GetCurrentCharacter();
        if (character is null || !character.IsActive)
            return;

        if (IsArenaMode)
            _creatureMeleeCombat.RefreshPlayerMeleeHitboxDebugPreview(BuildPlayerMeleeDebugRequest(character, GetArenaContext()));
        else if (TryGetDungeonContext(out var dungeonCtx))
            _creatureMeleeCombat.RefreshPlayerMeleeHitboxDebugPreview(BuildPlayerMeleeDebugRequest(character, dungeonCtx));
    }

    private void RefreshDebugLog()
    {
        var entries = DebugLog.GetSnapshot();
        var maxLabels = _debugLogLabels.Length;

        var filtered = new List<DebugLogEntry>(maxLabels);
        for (var i = entries.Count - 1; i >= 0 && filtered.Count < maxLabels; i--)
        {
            var entry = entries[i];
            if (!IsSeverityVisible(entry.Severity))
                continue;
            filtered.Add(entry);
        }
        filtered.Reverse();

        for (var i = 0; i < maxLabels; i++)
        {
            var label = _debugLogLabels[i];
            if (label is null) continue;

            if (i < filtered.Count)
            {
                var entry = filtered[i];
                label.SetText(entry.ToSingleLineString());
                label.SetFontColor(entry.Severity switch
                {
                    DebugLogSeverity.Error => Color.OrangeRed,
                    DebugLogSeverity.Warning => Color.Khaki,
                    _ => Color.LightGray
                });
                label.SetVisible(true);
            }
            else
            {
                label.SetVisible(false);
            }
        }
    }

    private bool IsSeverityVisible(DebugLogSeverity severity)
    {
        return severity switch
        {
            DebugLogSeverity.Error => _showDebugErrors,
            DebugLogSeverity.Warning => _showDebugWarnings,
            _ => _showDebugInfo
        };
    }
}
