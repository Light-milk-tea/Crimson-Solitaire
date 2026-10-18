using System.Reflection;
using System.Text;
using Godot;
using HarmonyLib;
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.Homeland.Encounters;
using CrimsonSolitaire.SunsetCourt.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace CrimsonSolitaire.Audio;

internal static class SolitaireMusic
{
    private const string Shop = "m_sys_rglk1shop_loop";
    private const float MusicVolume = 0.6f;
    private const float FadeSeconds = 0.9f;
    private const float SilentDb = -80f;

    private readonly record struct Cue(string Map, string Battle, string Elite);

    private readonly record struct Track(string Clip, float Volume);

    private static readonly Cue Sunset = new(
        "m_sys_rglk1phantomcastle_loop",
        "m_bat_rglk1normal1_loop",
        "m_bat_rglk1phantomcastle_loop");

    private static readonly Cue Homeland = new(
        "m_sys_rglk1distortmap_loop",
        "m_bat_rglk1normal2_loop",
        "m_bat_rglk1csghost_loop");

    private static readonly Cue BloodMoon = new(
        "m_sys_rglk1secretstage_loop",
        "m_bat_rglk1normal2_loop",
        "m_bat_rglk1normal2_loop");

    private static readonly Dictionary<string, AudioStreamWav> Cache = [];
    private static AudioStreamPlayer? _player;
    private static Tween? _levelTween;
    private static string? _clip;
    private static float _volume = MusicVolume;
    private static bool _replaced;

    public static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(NRunMusicController), "UpdateMusic"),
            prefix: new HarmonyMethod(typeof(SolitaireMusic), nameof(BeforeUpdateMusic)));
        harmony.Patch(
            AccessTools.Method(typeof(NRunMusicController), "UpdateTrack", Type.EmptyTypes),
            prefix: new HarmonyMethod(typeof(SolitaireMusic), nameof(BeforeUpdateTrack)));
        harmony.Patch(
            AccessTools.Method(typeof(NRunMusicController), nameof(NRunMusicController.TriggerCampfireGoingOut)),
            prefix: new HarmonyMethod(typeof(SolitaireMusic), nameof(BeforeCampfireGoingOut)));
    }

    private static bool BeforeCampfireGoingOut()
    {
        return !_replaced;
    }

    private static bool BeforeUpdateMusic(NRunMusicController __instance)
    {
        return !Handle(__instance);
    }

    private static bool BeforeUpdateTrack(NRunMusicController __instance)
    {
        return !Handle(__instance);
    }

    private static bool Handle(NRunMusicController controller)
    {
        if (TestMode.IsOn || !TryGetAct(out IRunState? state) || state?.Act is not Acts.ISolitaireActRooms)
        {
            if (_replaced)
            {
                Stop();
                _replaced = false;
            }

            return false;
        }

        if (!_replaced || state.CurrentRoom?.RoomType is RoomType.Monster or RoomType.Elite or RoomType.Boss)
        {
            StopVanillaMusic(controller);
            _replaced = true;
        }

        Track track = TrackFor(state);
        Play(track.Clip, track.Volume);
        return true;
    }

    private static bool TryGetAct(out IRunState? state)
    {
        state = null;
        RunManager? run = RunManager.Instance;
        if (run == null || !run.IsInProgress)
        {
            return false;
        }

        PropertyInfo? property = AccessTools.Property(typeof(RunManager), "State");
        state = property?.GetValue(run) as IRunState;
        return state != null;
    }

    private static Track TrackFor(IRunState state)
    {
        Cue cue = state.CurrentActIndex switch
        {
            1 => Homeland,
            >= 2 => BloodMoon,
            _ => Sunset
        };
        if (state.CurrentRoom is CombatRoom combat && BossClip(combat.Encounter) is string boss)
        {
            return new Track(boss, MusicVolume);
        }

        return state.CurrentRoom?.RoomType switch
        {
            RoomType.Elite => new Track(cue.Battle, MusicVolume),
            RoomType.Shop => new Track(Shop, MusicVolume),
            _ => new Track(cue.Map, MusicVolume)
        };
    }

    private static string? BossClip(EncounterModel encounter) => encounter switch
    {
        LucienBoss or SadLockBoss => "m_bat_rglk1csghost_loop",
        WanderingPuppetBoss => "m_bat_rglk1phantomcastle_loop",
        SnowPairBoss or AbandonedBoss => "m_bat_rglk1normal2_loop",
        FallenKnightsBoss => "m_bat_rglk1normal1_loop",
        _ => null
    };

    private static void Play(string clip, float volume)
    {
        if (_clip == clip && _player != null && GodotObject.IsInstanceValid(_player))
        {
            if (Math.Abs(_volume - volume) < 0.02f)
            {
                return;
            }

            _volume = volume;
            _levelTween?.Kill();
            Fade(_player, volume, release: false);
            return;
        }

        AudioStreamWav? stream = Load(clip);
        if (stream == null)
        {
            return;
        }

        NRunMusicController? host = NRunMusicController.Instance;
        if (host == null)
        {
            return;
        }

        AudioStreamPlayer? previous = _player;
        _levelTween?.Kill();
        _levelTween = null;
        _player = new AudioStreamPlayer
        {
            Stream = stream,
            Bus = Bus(),
            VolumeDb = SilentDb
        };
        host.AddChild(_player);
        _player.VolumeDb = SilentDb;
        _player.Play();
        _player.VolumeDb = SilentDb;
        _clip = clip;
        _volume = volume;
        Fade(_player, volume, release: false);
        if (previous != null && GodotObject.IsInstanceValid(previous))
        {
            Fade(previous, 0f, release: true);
        }
    }

    private static void Fade(AudioStreamPlayer player, float volume, bool release)
    {
        Tween tween = player.CreateTween();
        tween.SetTrans(Tween.TransitionType.Sine);
        tween.SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(player, "volume_db", ToDb(volume), FadeSeconds);
        if (!release)
        {
            _levelTween = tween;
            return;
        }

        tween.TweenCallback(Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(player))
            {
                return;
            }

            player.Stop();
            player.QueueFree();
        }));
    }

    private static float ToDb(float linear) =>
        linear <= 0.001f ? SilentDb : 20f * MathF.Log10(linear);

    private static StringName Bus()
    {
        for (int i = 0; i < AudioServer.BusCount; i++)
        {
            if (AudioServer.GetBusName(i) == "Music")
            {
                return new StringName("Music");
            }
        }

        return new StringName("Master");
    }

    private static void StopVanillaMusic(NRunMusicController controller)
    {
        FieldInfo? proxyField = AccessTools.Field(typeof(NRunMusicController), "_proxy");
        if (proxyField?.GetValue(controller) is Node proxy && GodotObject.IsInstanceValid(proxy))
        {
            proxy.Call("stop_music");
        }

        AccessTools.Field(typeof(NRunMusicController), "_currentTrack")?.SetValue(controller, null);
    }

    private static void Stop()
    {
        AudioStreamPlayer? player = _player;
        _levelTween?.Kill();
        _levelTween = null;
        _player = null;
        _clip = null;
        if (player != null && GodotObject.IsInstanceValid(player))
        {
            Fade(player, 0f, release: true);
        }
    }

    private static AudioStreamWav? Load(string clip)
    {
        if (Cache.TryGetValue(clip, out AudioStreamWav? cached))
        {
            return cached;
        }

        string path = "res://CrimsonSolitaire/ak/music/" + clip + ".wav";
        if (!Godot.FileAccess.FileExists(path))
        {
            return null;
        }

        byte[] file = Godot.FileAccess.GetFileAsBytes(path);
        if (!TryReadPcm(file, out int rate, out bool stereo, out byte[]? pcm) || pcm == null)
        {
            return null;
        }

        int bytesPerFrame = stereo ? 4 : 2;
        AudioStreamWav stream = new()
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            Stereo = stereo,
            Data = pcm,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward,
            LoopEnd = pcm.Length / bytesPerFrame
        };
        Cache[clip] = stream;
        return stream;
    }

    private static bool TryReadPcm(byte[] file, out int rate, out bool stereo, out byte[]? pcm)
    {
        rate = 44100;
        stereo = false;
        pcm = null;
        if (file.Length < 44 || Encoding.ASCII.GetString(file, 0, 4) != "RIFF")
        {
            return false;
        }

        int offset = 12;
        while (offset + 8 <= file.Length)
        {
            string id = Encoding.ASCII.GetString(file, offset, 4);
            int size = BitConverter.ToInt32(file, offset + 4);
            int start = offset + 8;
            if (start + size > file.Length)
            {
                break;
            }

            if (id == "fmt " && size >= 16)
            {
                short format = BitConverter.ToInt16(file, start);
                int channels = BitConverter.ToInt16(file, start + 2);
                rate = BitConverter.ToInt32(file, start + 4);
                short bits = BitConverter.ToInt16(file, start + 14);
                if (format != 1 || bits != 16)
                {
                    return false;
                }

                stereo = channels > 1;
            }
            else if (id == "data")
            {
                pcm = file[start..(start + size)];
            }

            offset = start + size + (size & 1);
        }

        return pcm != null && pcm.Length > 0;
    }
}
