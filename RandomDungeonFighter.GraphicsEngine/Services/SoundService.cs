using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Debugging;
using RandomDungeonFighter.CoreGameEngine.Sound;

namespace RandomDungeonFighter.GraphicsEngine.Services;

/// <summary>
/// MonoGame implementation of <see cref="ISoundService"/>.
/// Loads <see cref="SoundEffect"/> assets via the content pipeline and plays
/// random variants with optional positional volume/pan.
/// </summary>
internal sealed class SoundService : ISoundService
{
    // ── Tuning constants ────────────────────────────────────────────
    /// <summary>Maximum distance (in tiles) at which a positional sound is still audible.</summary>
    private const float MaxAudibleDistance = 12f;

    /// <summary>Minimum seconds between plays of the same sound group (prevents stacking).</summary>
    private const float GroupCooldownSeconds = 0.08f;

    // ── State ───────────────────────────────────────────────────────
    private readonly Dictionary<GameSoundId, SoundEffect[]> _sounds = new();
    private readonly Dictionary<GameSoundId, float> _cooldowns = new();
    private readonly System.Random _rng = new();

    private float _listenerX;
    private float _listenerY;
    private float _masterVolume = 0.8f;
    private float _effectsVolume = 0.8f;
    private bool _muted;

    // ── Asset path mapping ──────────────────────────────────────────
    private static readonly (GameSoundId Id, string[] Paths)[] SoundMap =
    [
        (GameSoundId.DoorOpen, [
            "Sounds/05_door_open_1",
            "Sounds/05_door_open_2"
        ]),
        (GameSoundId.DoorClose, [
            "Sounds/06_door_close_1",
            "Sounds/06_door_close_2"
        ]),
        (GameSoundId.PlayerSwing, [
            "Sounds/07_human_atk_sword_1",
            "Sounds/07_human_atk_sword_2",
            "Sounds/07_human_atk_sword_3"
        ]),
        (GameSoundId.PlayerDamage, [
            "Sounds/11_human_damage_1",
            "Sounds/11_human_damage_2",
            "Sounds/11_human_damage_3"
        ]),
        (GameSoundId.PlayerFootstep, [
            "Sounds/16_human_walk_stone_1",
            "Sounds/16_human_walk_stone_2",
            "Sounds/16_human_walk_stone_3"
        ]),
        (GameSoundId.MonsterSwing, [
            "Sounds/17_orc_atk_sword_1",
            "Sounds/17_orc_atk_sword_2",
            "Sounds/17_orc_atk_sword_3"
        ]),
        (GameSoundId.MonsterDamage, [
            "Sounds/21_orc_damage_1",
            "Sounds/21_orc_damage_2",
            "Sounds/21_orc_damage_3"
        ]),
        (GameSoundId.MonsterFootstep, [
            "Sounds/25_orc_walk_stone_1",
            "Sounds/25_orc_walk_stone_2",
            "Sounds/25_orc_walk_stone_3"
        ]),
        (GameSoundId.WeaponHit, [
            "Sounds/26_sword_hit_1",
            "Sounds/26_sword_hit_2",
            "Sounds/26_sword_hit_3"
        ]),
        (GameSoundId.WeaponMiss, [
            "Sounds/27_sword_miss_1",
            "Sounds/27_sword_miss_2",
            "Sounds/27_sword_miss_3"
        ]),
    ];

    // ── Initialisation ──────────────────────────────────────────────

    /// <summary>
    /// Loads all sound effects from the content pipeline.
    /// Call once after the scene's Content manager is available.
    /// </summary>
    public void LoadContent()
    {
        foreach (var (id, paths) in SoundMap)
        {
            var loaded = new List<SoundEffect>();
            foreach (var path in paths)
            {
                try
                {
                    var sfx = Core.Content.Load<SoundEffect>(path);
                    loaded.Add(sfx);
                }
                catch (Exception ex)
                {
                    DebugLog.Log($"[SOUND] Failed to load '{path}': {ex.Message}", DebugLogSeverity.Warning);
                }
            }

            if (loaded.Count > 0)
            {
                _sounds[id] = loaded.ToArray();
                DebugLog.Log($"[SOUND] Loaded {loaded.Count} variant(s) for {id}");
            }
        }
    }

    // ── ISoundService ───────────────────────────────────────────────

    public float MasterVolume => _masterVolume;
    public float EffectsVolume => _effectsVolume;
    public bool IsMuted => _muted;

    public void SetMasterVolume(float volume) => _masterVolume = Math.Clamp(volume, 0f, 1f);
    public void SetEffectsVolume(float volume) => _effectsVolume = Math.Clamp(volume, 0f, 1f);
    public void SetMuted(bool muted) => _muted = muted;

    public void SetListenerPosition(float x, float y)
    {
        _listenerX = x;
        _listenerY = y;
    }

    public void Play(GameSoundId id)
    {
        PlayInternal(id, volume: 1f, pan: 0f);
    }

    public void PlayAt(GameSoundId id, float sourceX, float sourceY)
    {
        var dx = sourceX - _listenerX;
        var dy = sourceY - _listenerY;
        var dist = MathF.Sqrt(dx * dx + dy * dy);

        if (dist > MaxAudibleDistance) return;

        // Linear falloff
        var volume = 1f - (dist / MaxAudibleDistance);

        // Stereo pan: -1 = left, +1 = right, based on X offset
        var pan = Math.Clamp(dx / (MaxAudibleDistance * 0.5f), -1f, 1f);

        PlayInternal(id, volume, pan);
    }

    /// <summary>
    /// Ticks cooldown timers.  Call once per frame with <see cref="Nez.Time.DeltaTime"/>.
    /// </summary>
    public void Update(float deltaTime)
    {
        // Tick cooldowns
        var keys = new List<GameSoundId>(_cooldowns.Keys);
        foreach (var key in keys)
        {
            _cooldowns[key] -= deltaTime;
            if (_cooldowns[key] <= 0f)
                _cooldowns.Remove(key);
        }
    }

    // ── Private ─────────────────────────────────────────────────────

    private void PlayInternal(GameSoundId id, float volume, float pan)
    {
        if (_muted) return;
        if (!_sounds.TryGetValue(id, out var variants) || variants.Length == 0) return;

        // Respect per-group cooldown to prevent stacking
        if (_cooldowns.TryGetValue(id, out var remaining) && remaining > 0f)
            return;

        var effectiveVolume = volume * _masterVolume * _effectsVolume;
        if (effectiveVolume <= 0.001f) return;

        var sfx = variants[_rng.Next(variants.Length)];
        sfx.Play(effectiveVolume, pitch: 0f, pan);

        _cooldowns[id] = GroupCooldownSeconds;
    }
}
