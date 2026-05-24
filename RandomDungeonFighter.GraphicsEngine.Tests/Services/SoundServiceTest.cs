using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework.Audio;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

[TestFixture]
public sealed class SoundServiceTest
{
    private static SoundService CreateService()
    {
        var service = new SoundService();
        typeof(SoundService)
            .GetField("_sounds", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(service, new Dictionary<GameSoundId, SoundEffect[]>());
        return service;
    }

    [Test]
    public void Volume_setters_clamp_to_unit_range()
    {
        var service = CreateService();
        service.SetMasterVolume(2f);
        service.SetEffectsVolume(-1f);

        Assert.Multiple(() =>
        {
            Assert.That(service.MasterVolume, Is.EqualTo(1f));
            Assert.That(service.EffectsVolume, Is.EqualTo(0f));
        });
    }

    [Test]
    public void Play_when_muted_does_not_throw_or_add_cooldown()
    {
        var service = CreateService();
        service.SetMuted(true);

        Assert.DoesNotThrow(() => service.Play(GameSoundId.DoorOpen));

        var cooldowns = (Dictionary<GameSoundId, float>)typeof(SoundService)
            .GetField("_cooldowns", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(service)!;
        Assert.That(cooldowns, Is.Empty);
    }

    [Test]
    public void PlayAt_beyond_audible_distance_does_not_register_cooldown()
    {
        var service = CreateService();
        service.SetListenerPosition(0f, 0f);
        service.PlayAt(GameSoundId.WeaponHit, sourceX: 100f, sourceY: 0f);

        var cooldowns = (Dictionary<GameSoundId, float>)typeof(SoundService)
            .GetField("_cooldowns", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(service)!;
        Assert.That(cooldowns, Is.Empty);
    }

    [Test]
    public void Update_ticks_active_cooldowns_down()
    {
        var service = CreateService();
        var cooldowns = (Dictionary<GameSoundId, float>)typeof(SoundService)
            .GetField("_cooldowns", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(service)!;
        cooldowns[GameSoundId.PlayerSwing] = 0.05f;

        service.Update(0.1f);

        Assert.That(cooldowns.ContainsKey(GameSoundId.PlayerSwing), Is.False);
    }

    [Test]
    public void SetMuted_updates_flag()
    {
        var service = CreateService();
        service.SetMuted(true);
        Assert.That(service.IsMuted, Is.True);
        service.SetMuted(false);
        Assert.That(service.IsMuted, Is.False);
    }
}
