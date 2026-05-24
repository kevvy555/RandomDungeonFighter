using System;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Pure save/continue and main-menu routing decisions for <see cref="Game1"/>.
/// Keeps scene transition policy testable without booting MonoGame/Nez.
/// </summary>
public static class GameBootstrapPolicy
{
    public enum ContinueLoadOutcome
    {
        SuccessFromSplit,
        SuccessFromLegacy,
        NoLegacySaveFound,
        SplitFilesPresentButUnloadable,
    }

    public static bool HasContinueSave(bool splitSaveExists, bool legacySaveExists) =>
        splitSaveExists || legacySaveExists;

    public static ContinueLoadOutcome ResolveContinueLoad(
        bool splitSaveLoaded,
        bool splitSaveFilesExist,
        bool legacySaveLoaded)
    {
        if (splitSaveLoaded)
            return ContinueLoadOutcome.SuccessFromSplit;

        if (!splitSaveFilesExist)
            return legacySaveLoaded
                ? ContinueLoadOutcome.SuccessFromLegacy
                : ContinueLoadOutcome.NoLegacySaveFound;

        return ContinueLoadOutcome.SplitFilesPresentButUnloadable;
    }

    public static EntityId ResolveSinglePlayerCharacterId(EntityId? currentCharacterId) =>
        currentCharacterId ?? EntityId.New();

    public static bool ShouldAbortArenaFightToSetup(bool characterFoundInRoster) =>
        !characterFoundInRoster;

    /// <summary>
    /// Mirrors <c>Game1.Initialize</c> stale-definition detection before re-seeding JSON.
    /// </summary>
    public static bool ShouldReseedDefinitions(GameDefinitionsDocument loaded, GameDefinitionsDocument seedDoc) =>
        loaded.Materials.Count == 0
        || !loaded.Materials.Exists(m => m.MapColor != 0)
        || loaded.Recipes.Count < seedDoc.Recipes.Count
        || loaded.Materials.Count < seedDoc.Materials.Count
        || !loaded.Materials.Exists(m => m.Category == MaterialCategory.RefinedMetal);

    public static bool ShouldSkipWindowedResizeWhenFullscreen(bool isFullscreenBorderless) =>
        isFullscreenBorderless;

    public static Point ComputeCenteredWindowPosition(int displayWidth, int displayHeight, int windowWidth, int windowHeight) =>
        new((displayWidth - windowWidth) / 2, (displayHeight - windowHeight) / 2);

    public static float ClampVolume(float volume) => Math.Clamp(volume, 0f, 1f);
}
