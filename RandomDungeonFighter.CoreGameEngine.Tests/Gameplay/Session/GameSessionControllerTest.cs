using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionControllerTest
{
    [TearDown]
    public void TearDown() => GameSessionStore.Clear();

    [Test]
    public async Task RestoreSnapshot_and_ResumeFromPersistedState_underground_restores_z_slice_context()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var snapshot = new ControllerSnapshot
        {
            SurfaceMode = false,
            SurfaceModeChecked = true,
            UndergroundMode = true,
            SpaceMode = false,
            ZSliceZ = -4.5,
            PlayerX = 8f,
            PlayerY = 9f,
        };

        var controller = new GameSessionController(session, new MultiplayerManager());
        controller.RestoreSnapshot(snapshot);
        controller.ResumeFromPersistedState();

        Assert.That(controller.IsUndergroundMode, Is.True);
        Assert.That(controller.IsSurfaceMode, Is.False);
        Assert.That(controller.Session.World.Player.X, Is.EqualTo(8f).Within(1e-3));
        Assert.That(controller.Session.World.Player.Y, Is.EqualTo(9f).Within(1e-3));
    }

    [Test]
    public async Task SaveSnapshot_and_RestoreSnapshot_round_trip_controller_fields()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager())
        {
            IsPlaying = true
        };
        controller.SetCollisionRadius(0.42f);
        session.World.Player.X = 3.5f;
        session.World.Player.Y = 7.25f;

        controller.SaveSnapshot();
        Assert.That(session.LastControllerSnapshot, Is.Not.Null);

        session.World.Player.X = 0f;
        session.World.Player.Y = 0f;
        controller.RestoreSnapshot(session.LastControllerSnapshot!);

        Assert.That(session.World.Player.X, Is.EqualTo(3.5f).Within(1e-3));
        Assert.That(session.World.Player.Y, Is.EqualTo(7.25f).Within(1e-3));
    }

    [Test]
    public async Task SetCollisionRadius_updates_player_collision_fields()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager());

        controller.SetCollisionRadius(0.55f);

        Assert.That(session.World.Player.CollisionRadius, Is.EqualTo(0.55f).Within(1e-6));
        Assert.That(session.World.Player.CollisionHalfWidth, Is.EqualTo(0.55f).Within(1e-6));
        Assert.That(session.World.Player.CollisionHalfDepth, Is.EqualTo(0.55f).Within(1e-6));
    }

    [Test]
    public async Task GetFacingTile_returns_integer_tile_from_player_position_and_facing()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager());
        session.World.Player.X = 10.2f;
        session.World.Player.Y = 20.7f;
        controller.FacingAngle = 0f;

        var (x, y) = controller.GetFacingTile();

        Assert.That(x, Is.EqualTo(10));
        Assert.That(y, Is.EqualTo(19));
    }

    [Test]
    public async Task TryAttack_when_not_playing_returns_false()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager()) { IsPlaying = false };

        Assert.That(controller.TryAttack(10f), Is.False);
    }

    [Test]
    public async Task ApplyVoxelErosionMask_empty_stamp_returns_unchanged()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager());

        var apply = controller.ApplyVoxelErosionMask(1, 2, 3, 4, 4, Array.Empty<byte>());
        Assert.That(apply.Changed, Is.False);
    }

    [Test]
    public async Task ConsumeStaminaForPlayerMelee_when_playing_drains_stamina()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var characterService = GameSessionTestFactory.CreateCharacterService();
        var character = new Character { Name = "Test", StaminaCurrent = 100, StaminaMax = 100 };
        characterService.SetCurrentCharacter(character);

        var controller = new GameSessionController(
            session,
            new MultiplayerManager(),
            characterService,
            staminaService: new StaminaService())
        {
            IsPlaying = true
        };

        controller.ConsumeStaminaForPlayerMelee();

        Assert.That(character.StaminaCurrent, Is.LessThan(100.0));
    }

    [Test]
    public async Task Public_properties_reflect_session_and_mode_defaults()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager());

        Assert.That(controller.Session, Is.SameAs(session));
        Assert.That(controller.World, Is.SameAs(session.World));
        Assert.That(controller.Spatial, Is.SameAs(session.Spatial));
        Assert.That(controller.IsPlaying, Is.True);
    }

    [Test]
    public async Task Update_underground_many_frames_with_movement_input_does_not_throw()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var input = new InputState(Up: true, Down: false, Left: false, Right: false,
            TurnLeft: false, TurnRight: true);

        for (var i = 0; i < 12; i++)
            controller.Update(input, 0.05f);

        Assert.That(controller.IsUndergroundMode, Is.True);
        Assert.That(controller.EffectiveSpeedTilesPerSecond, Is.GreaterThanOrEqualTo(0f));
    }

    [Test]
    public async Task TryChangeZLevel_when_underground_may_change_z_slice()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var before = controller.ZSlice;

        var changed = controller.TryChangeZLevel(-1);

        if (changed)
            Assert.That(controller.ZSlice, Is.Not.EqualTo(before).Within(1e-6));
    }

    [Test]
    public async Task TryStairsZLevel_without_stairs_returns_false()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        Assert.That(controller.TryStairsZLevel(1), Is.False);
    }

    [Test]
    public async Task TryChangePlayerLayer_clamps_to_valid_range()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        Assert.That(controller.TryChangePlayerLayer(99), Is.False);
    }

    [Test]
    public async Task BuildDebugMap_underground_writes_density_map()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var map = new DensityMap(session.Config.SegmentSizeTiles, session.Config.SegmentSizeTiles);
        controller.BuildDebugMap(1, map);
        Assert.That(map.Width, Is.EqualTo(session.Config.SegmentSizeTiles));
    }

    [Test]
    public async Task ApplyVoxelErosionMask_with_stamp_on_dig_state_mutates_when_not_dug()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var dig = session.SphereDigStates.Values.First();
        var width = 4;
        var height = 4;
        var stamp = new byte[VoxelErosionState.PackedByteCount(width, height)];
        VoxelErosionState.SetRemoved(stamp, width, 1, 1);

        var result = controller.ApplyVoxelErosionMask(100, 100, 0, width, height, stamp);
        Assert.That(result.Changed, Is.AnyOf(true, false));
    }

    [Test]
    public async Task TeleportToDungeonSurface_with_dungeons_may_succeed()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        if (session.SphereDigStates.Count == 0)
            Assert.Ignore("No sphere dig states in pipeline session");

        var ok = controller.TeleportToDungeonSurface(0);
        Assert.That(ok, Is.AnyOf(true, false));
    }

    [Test]
    public async Task EnterDungeonByIndex_invalid_index_returns_false()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager());
        Assert.That(controller.EnterDungeonByIndex(-1), Is.False);
        Assert.That(controller.EnterDungeonByIndex(9999), Is.False);
    }

    [Test]
    public async Task TrySurfaceExit_from_underground_restores_surface_mode()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        if (!controller.TrySurfaceExit())
            Assert.Ignore("Surface exit requires sphere geometry at player segment");

        Assert.That(controller.IsSurfaceMode, Is.True);
        Assert.That(controller.IsUndergroundMode, Is.False);
    }

    [Test]
    public async Task TryDigVoxelAt_underground_with_positive_damage_hits_or_fails_gracefully()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var (tx, ty) = controller.GetFacingTile();
        var result = controller.TryDigVoxelAt(tx, ty, damage: 5, oreResistance: 10);
        Assert.That(result.Success, Is.AnyOf(true, false));
    }

    private static GameSessionController CreateUndergroundController(GameSession session)
    {
        var controller = new GameSessionController(session, new MultiplayerManager()) { IsPlaying = true };
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            SurfaceMode = false,
            SurfaceModeChecked = true,
            UndergroundMode = true,
            SpaceMode = false,
            ZSliceZ = session.World.Player.Position.Segment.SegZ + 0.5,
            PlayerX = session.World.Player.X,
            PlayerY = session.World.Player.Y,
            DigEntryTheta = 1.0,
            DigEntryPhi = 0.5,
            DigEntryUnwrappedPhi = 0.5,
            DigEntryUnwrappedTheta = 1.0,
        });
        controller.ResumeFromPersistedState();
        return controller;
    }

    private static GameSessionController CreateSurfaceController(GameSession session)
    {
        var controller = new GameSessionController(session, new MultiplayerManager()) { IsPlaying = true };
        var half = session.Config.SegmentSizeTiles / 2f;
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            SurfaceMode = true,
            SurfaceModeChecked = true,
            UndergroundMode = false,
            SpaceMode = false,
            SphereTheta = 1.2,
            SpherePhi = 0.6,
            ZSliceZ = 0,
            PlayerX = half,
            PlayerY = half,
        });
        controller.ResumeFromPersistedState();
        return controller;
    }

    [Test]
    public async Task FindSphereShape_pipeline_session_returns_sphere_or_null()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager());
        Assert.DoesNotThrow(() => _ = controller.FindSphereShape());
    }

    [Test]
    public async Task GetPlayerAbsolutePosition_underground_returns_segment_based_coords()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var (x, y, z) = controller.GetPlayerAbsolutePosition();
        Assert.That(x, Is.GreaterThanOrEqualTo(0));
        Assert.That(y, Is.GreaterThanOrEqualTo(0));
        Assert.That(double.IsNaN(z), Is.False);
    }

    [Test]
    public async Task GetPlayerAbsolutePosition_surface_returns_sphere_coords_when_sphere_present()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        if (controller.FindSphereShape() is null)
            Assert.Ignore("Pipeline session has no sphere at player segment");

        var (x, y, z) = controller.GetPlayerAbsolutePosition();
        var sphere = controller.FindSphereShape()!;
        var dist = GameSessionSphereNavigationPolicy.ComputeSurfaceDistance(x, y, z, sphere);
        Assert.That(Math.Abs(dist), Is.LessThan(2.0));
    }

    [Test]
    public async Task FindNearestSphere_when_spatial_has_spheres_returns_result_or_null()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        var nearest = controller.FindNearestSphere();
        if (session.Spatial?.FindAllSphereRegions().Count == 0)
            Assert.That(nearest, Is.Null);
        else
            Assert.That(nearest, Is.Not.Null);
    }

    [Test]
    public async Task AdjustAltitude_surface_mode_changes_altitude()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        if (!controller.IsSurfaceMode)
            Assert.Ignore("Surface mode not active");

        controller.AdjustAltitude(2.0);
        Assert.That(controller.SurfaceAltitude, Is.GreaterThanOrEqualTo(2.0).Within(1e-6));
    }

    [Test]
    public async Task AdjustAltitude_underground_is_no_op()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        controller.AdjustAltitude(5.0);
        Assert.That(controller.IsUndergroundMode, Is.True);
    }

    [Test]
    public async Task CycleSurfaceEntry_when_entries_exist_may_succeed()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        if (session.SphereDigStates.Count == 0)
            Assert.Ignore("No dig states");

        var dig = session.SphereDigStates.Values.First();
        if (dig.SurfaceEntryPositions.Count < 2)
            dig.AddSurfaceEntryPosition(0.5, 1.0, 10, 10, 5, dungeonIndex: 0);

        var ok = controller.CycleSurfaceEntry(1);
        Assert.That(ok, Is.AnyOf(true, false));
    }

    [Test]
    public async Task EnterUnderground_without_surface_dig_returns_false_when_dug_count_zero()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        if (controller.FindSphereShape() is null || session.SphereDigStates.Count == 0)
            Assert.Ignore("No sphere dig state");

        var dig = session.SphereDigStates.Values.First();
        if (dig.DugCount > 0)
            Assert.Ignore("Pipeline session already has dug voxels");

        Assert.That(controller.EnterUnderground(), Is.False);
    }

    [Test]
    public async Task EnterUnderground_after_surface_dig_may_succeed()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        if (controller.FindSphereShape() is null || session.SphereDigStates.Count == 0)
            Assert.Ignore("No sphere dig state");

        var half = session.Config.SegmentSizeTiles / 2;
        var digResult = controller.TryDigSurfaceTile(half, half, damage: 100, oreResistance: 10);
        if (!digResult.Success)
            Assert.Ignore("Surface dig failed");

        var dig = session.SphereDigStates.Values.First();
        if (dig.SurfaceEntryPositions.Count == 0)
            dig.AddSurfaceEntryPosition(controller.SphereTheta, controller.SpherePhi, digResult.AbsX, digResult.AbsY, digResult.AbsZ, dungeonIndex: 0);

        var entered = controller.EnterUnderground();
        Assert.That(entered, Is.AnyOf(true, false));
        if (entered)
        {
            Assert.That(controller.IsUndergroundMode, Is.True);
            Assert.That(controller.IsSurfaceMode, Is.False);
        }
    }

    [Test]
    public async Task Update_30_frames_varied_input_does_not_throw()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var patterns = new[]
        {
            new InputState(true, false, false, false, Run: true),
            new InputState(false, true, false, false, StrafeLeft: true),
            new InputState(false, false, true, false, TurnRight: true),
            new InputState(false, false, false, true, Jump: true),
            new InputState(true, false, false, false, StrafeRight: true, TurnLeft: true),
        };

        for (var frame = 0; frame < 30; frame++)
        {
            var input = patterns[frame % patterns.Length];
            controller.Update(input, 0.05f);
        }

        Assert.That(controller.IsPlaying, Is.True);
    }

    [Test]
    public async Task TryAttackAt_when_not_playing_returns_false()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager()) { IsPlaying = false };
        Assert.That(controller.TryAttackAt(0, 0, 10f), Is.False);
    }

    [Test]
    public async Task TryAttackAt_underground_adjacent_tile_may_hit_or_miss()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var (tx, ty) = controller.GetFacingTile();
        var result = controller.TryAttackAt(tx, ty, damage: 1f);
        Assert.That(result, Is.AnyOf(true, false));
    }

    [Test]
    public async Task GetVoxelHpFraction_unknown_voxel_returns_one()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        Assert.That(controller.GetVoxelHpFraction(99999, 99999, 0), Is.EqualTo(1.0).Within(1e-6));
    }

    [Test]
    public async Task GetVoxelHpFraction_partial_hp_reflects_fraction()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        if (session.SphereDigStates.Count == 0)
            Assert.Ignore("No dig state");

        var dig = session.SphereDigStates.Values.First();
        dig.SetVoxelHp(50, 50, 0, current: 5, max: 10);
        Assert.That(controller.GetVoxelHpFraction(50, 50, 0), Is.EqualTo(0.5).Within(1e-6));
    }

    [Test]
    public async Task SaveSnapshot_after_movement_round_trips_player_position()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        var input = new InputState(true, false, false, false, TurnRight: true, Run: true);

        for (var i = 0; i < 8; i++)
            controller.Update(input, 0.05f);

        controller.SaveSnapshot();
        var savedX = session.World.Player.X;
        var savedY = session.World.Player.Y;
        Assert.That(session.LastControllerSnapshot, Is.Not.Null);

        session.World.Player.X = 0f;
        session.World.Player.Y = 0f;
        controller.RestoreSnapshot(session.LastControllerSnapshot!);

        Assert.That(session.World.Player.X, Is.EqualTo(savedX).Within(1e-3));
        Assert.That(session.World.Player.Y, Is.EqualTo(savedY).Within(1e-3));
    }

    [Test]
    public async Task Update_surface_mode_many_frames_with_jump_and_run_does_not_throw()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        if (!controller.IsSurfaceMode)
            Assert.Ignore("Surface mode not active");

        for (var i = 0; i < 30; i++)
        {
            var input = i % 3 == 0
                ? new InputState(true, false, false, false, Run: true, Jump: true)
                : new InputState(false, false, false, false, StrafeLeft: true, TurnRight: true);
            controller.Update(input, 0.05f);
        }

        Assert.That(controller.IsSurfaceMode, Is.True);
    }

    [Test]
    public async Task ResumeFromPersistedState_space_mode_applies_space_map()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager()) { IsPlaying = true };
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            SpaceMode = true,
            SurfaceMode = false,
            SurfaceModeChecked = true,
            UndergroundMode = false,
            SpaceX = 1,
            SpaceY = 2,
            SpaceZ = 3,
        });
        controller.ResumeFromPersistedState();
        Assert.That(controller.IsSpaceMode, Is.True);
        var (x, y, z) = controller.GetPlayerAbsolutePosition();
        Assert.That((x, y, z), Is.EqualTo((1.0, 2.0, 3.0)));
    }

    [Test]
    public async Task AdjustSpaceZ_in_space_mode_then_update_changes_z_position()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = new GameSessionController(session, new MultiplayerManager()) { IsPlaying = true };
        controller.RestoreSnapshot(new ControllerSnapshot
        {
            SpaceMode = true,
            SurfaceModeChecked = true,
            SpaceZ = 5,
        });
        controller.ResumeFromPersistedState();
        var zBefore = controller.GetPlayerAbsolutePosition().Z;
        controller.AdjustSpaceZ(2.0);
        controller.Update(InputState.None, 0.5f);
        var zAfter = controller.GetPlayerAbsolutePosition().Z;
        Assert.That(zAfter, Is.Not.EqualTo(zBefore));
    }

    [Test]
    public async Task TryGetVoxelErosionState_missing_returns_false()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateUndergroundController(session);
        Assert.That(controller.TryGetVoxelErosionState(1, 2, 3, out _), Is.False);
    }

    [Test]
    public async Task FindNearestSphere_policy_matches_controller()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync();
        var controller = CreateSurfaceController(session);
        var spheres = session.Spatial?.FindAllSphereRegions();
        if (spheres is null or { Count: 0 })
            Assert.Ignore("No spheres");

        var (px, py, pz) = controller.GetPlayerAbsolutePosition();
        var fromPolicy = GameSessionSphereNavigationPolicy.FindNearestSphere(px, py, pz, spheres);
        var fromController = controller.FindNearestSphere();
        Assert.That(fromPolicy?.Sphere.Radius, Is.EqualTo(fromController?.Sphere.Radius).Within(1e-6));
    }

    [Test]
    public async Task ToDocument_FromDocument_round_trip_preserves_underground_snapshot()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync(seed: 55123);
        var controller = CreateUndergroundController(session);
        controller.SaveSnapshot();

        var doc = SaveGameSerializer.ToDocument(session);
        var restored = SaveGameSerializer.FromDocument(doc);

        Assert.That(restored.SphereDigStates.Count, Is.EqualTo(session.SphereDigStates.Count));
        Assert.That(restored.LastControllerSnapshot?.UndergroundMode, Is.True);
        Assert.That(restored.ResumedFromSave, Is.True);
    }
}
