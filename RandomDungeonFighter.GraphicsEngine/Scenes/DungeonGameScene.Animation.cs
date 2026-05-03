using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Sound;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

public sealed partial class DungeonGameScene
{
    // -----------------------------------------------------------------------
    //  Animation event handlers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Handles animation events fired by the player's articulated animation controller.
    /// Routes events to gameplay systems (sound, combat timing, visual feedback).
    /// </summary>
    private void HandlePlayerAnimationEvent(AnimationEvent evt)
    {
        switch (evt.EventId)
        {
            case AnimationEventId.SwingStart:
                _soundService?.Play(GameSoundId.PlayerSwing);
                break;

            case AnimationEventId.Impact:
                _soundService?.Play(GameSoundId.WeaponHit);
                break;

            case AnimationEventId.SwingEnd:
                break;

            case AnimationEventId.Footstep:
                _soundService?.Play(GameSoundId.PlayerFootstep);
                break;
        }
    }

    /// <summary>
    /// Handles animation events fired by per-monster articulated animation controllers.
    /// Routes impact events to sound effects; future expansion can synchronise
    /// monster damage timing with the animated impact point.
    /// </summary>
    private void HandleMonsterAnimationEvent(EntityId monsterId, AnimationEvent evt)
    {
        switch (evt.EventId)
        {
            case AnimationEventId.Impact:
                var monster = _monsterService?.Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (monster is not null)
                    _soundService?.PlayAt(GameSoundId.MonsterSwing, monster.X, monster.Y);
                break;

            case AnimationEventId.Footstep:
                var footstepMonster = _monsterService?.Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (footstepMonster is not null)
                    _soundService?.PlayAt(GameSoundId.MonsterFootstep, footstepMonster.X, footstepMonster.Y);
                break;
        }
    }
}
