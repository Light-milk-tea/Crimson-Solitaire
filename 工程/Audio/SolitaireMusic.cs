using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Acts;
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.Homeland.Acts;
using CrimsonSolitaire.Homeland.Encounters;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.ThirstHall.Acts;
using CrimsonSolitaire.ThirstHall.Encounters;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using FileAccess = Godot.FileAccess;

namespace CrimsonSolitaire.Audio;

// 在本作的四幕里换成傀影肉鸽的原声，每首用在哪按官方的音频表和关卡文件来，见《制作规划/音乐》。
internal static class SolitaireMusic
{
    private readonly record struct Score(string Map, string Fight, string Elite);

    private const string Root = "res://CrimsonSolitaire/ak/music/";
    private const string Castle = "m_sys_rglk1phantomcastle_loop";
    private const string SecretHall = "m_sys_rglk1secretstage_loop";
    private const string Shop = "m_sys_rglk1shop_loop";
    private const string Event = "m_sys_rglk0suspective_loop";
    private const string Early = "m_bat_rglk1normal1_loop";
    private const string Late = "m_bat_rglk1normal2_loop";
    private const string NextAct = "m_bat_rglk1phantomcastle_loop";
    private const string PuppetJoy = "m_bat_rglk1csghost_loop";
    private const string Writing = "m_bat_cswrtr_loop";
    private const float Volume = 0.9f;

    // 原版音乐走 FMOD，Godot 里没有音乐总线。这里自己建一条，跟着玩家的音乐音量走。
    private static readonly StringName Bus = new("CrimsonSolitaireMusic");
    private const float FadeSeconds = 0.9f;
    private const float SilentDb = -80f;

    // 原作前五层共用一首地图曲，只有隐藏层换。战斗曲前三层是《浅尝不止》，第四层起是《深层迷醉》。
    private static readonly Score Sunset = new(Castle, Early, Early);
    private static readonly Score Homeland = new(Castle, Early, Late);
    private static readonly Score BloodMoon = new(Castle, Late, Late);
    private static readonly Score Thirst = new(SecretHall, Late, Late);

    // 每个文件是“前奏 + 循环段”，这里是循环段的起点（秒）。由 tools/make_music.py 生成。
    private static readonly Dictionary<string, double> LoopStart = new()
    {
        ["m_sys_rglk1phantomcastle_loop"] = 40.043764,
        ["m_sys_rglk1secretstage_loop"] = 0.000000,
        ["m_sys_rglk1shop_loop"] = 22.058889,
        ["m_sys_rglk0suspective_loop"] = 5.414694,
        ["m_bat_rglk1normal1_loop"] = 39.781111,
        ["m_bat_rglk1normal2_loop"] = 53.749819,
        ["m_bat_rglk1phantomcastle_loop"] = 60.865692,
        ["m_bat_rglk1csghost_loop"] = 12.828912,
        ["m_bat_cswrtr_loop"] = 45.184875
    };

    // 地图曲每次从上回停下的地方接着放，不用老是从头听。
    private static readonly Dictionary<string, float> Resume = [];

    private static readonly Dictionary<string, AudioStreamOggVorbis> Cache = [];

    private static AudioStreamPlayer? _player;
    private static string? _clip;

    // 正在用本作的音乐顶替原版。
    private static bool _replaced;

    // 正在主动叫原版恢复播放，这期间不拦截。
    private static bool _yielding;

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(NRunMusicController), "UpdateMusic"), new HarmonyMethod(typeof(SolitaireMusic), nameof(BeforeUpdateMusic)));
        harmony.Patch(AccessTools.Method(typeof(NRunMusicController), "UpdateTrack", Type.EmptyTypes), new HarmonyMethod(typeof(SolitaireMusic), nameof(BeforeUpdateTrack)));
        harmony.Patch(AccessTools.Method(typeof(NRunMusicController), "TriggerCampfireGoingOut"), new HarmonyMethod(typeof(SolitaireMusic), nameof(BeforeCampfireGoingOut)));
        harmony.Patch(AccessTools.Method(typeof(NAudioManager), nameof(NAudioManager.SetBgmVol)), postfix: new HarmonyMethod(typeof(SolitaireMusic), nameof(AfterSetBgmVol)));
    }

    private static void AfterSetBgmVol(float volume)
    {
        int index = AudioServer.GetBusIndex(Bus);
        if (index < 0)
        {
            index = AudioServer.BusCount;
            AudioServer.AddBus(index);
            AudioServer.SetBusName(index, Bus);
            AudioServer.SetBusSend(index, "Master");
        }

        // 和原版一样按平方换算。
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(volume * volume));
    }

    private static bool BeforeCampfireGoingOut() => !_replaced;

    private static bool BeforeUpdateMusic(NRunMusicController __instance) => _yielding || !Handle(__instance, false);

    private static bool BeforeUpdateTrack(NRunMusicController __instance) => _yielding || !Handle(__instance, true);

    // 返回真表示音乐已由本作接管。
    private static bool Handle(NRunMusicController controller, bool restartVanilla)
    {
        IRunState? state = CurrentRun();
        if (TestMode.IsOn || state?.Act is not ISolitaireActRooms)
        {
            Release();
            return false;
        }

        // 先古之民和最终事件用原版音乐。
        if (state.CurrentRoom is EventRoom { CanonicalEvent: AncientEventModel or TheArchitect })
        {
            Release();
            if (restartVanilla && AccessTools.Field(typeof(NRunMusicController), "_currentTrack")?.GetValue(controller) == null)
            {
                _yielding = true;
                try
                {
                    controller.UpdateMusic();
                }
                finally
                {
                    _yielding = false;
                }
            }

            return false;
        }

        // 进战斗时原版会再起一首，所以每次都要重新压掉。
        if (!_replaced || state.CurrentRoom is CombatRoom)
        {
            StopVanilla(controller);
            _replaced = true;
        }

        Play(ClipFor(state));
        return true;
    }

    private static IRunState? CurrentRun()
    {
        RunManager? run = RunManager.Instance;
        return run is { IsInProgress: true } ? AccessTools.Property(typeof(RunManager), "State")?.GetValue(run) as IRunState : null;
    }

    private static string ClipFor(IRunState state)
    {
        Score score = state.Act switch
        {
            HomelandAct => Homeland,
            BloodMoonAct => BloodMoon,
            ThirstHallAct => Thirst,
            _ => Sunset
        };
        // 打完就回地图曲。
        if (state.CurrentRoom is CombatRoom { IsPreFinished: true })
        {
            return score.Map;
        }

        return state.CurrentRoom?.RoomType switch
        {
            RoomType.Shop => Shop,
            RoomType.Event => Event,
            RoomType.Monster => score.Fight,
            RoomType.Elite => score.Elite,
            RoomType.Boss => (state.CurrentRoom as CombatRoom)?.Encounter switch
            {
                DejaVuBoss => Early,
                SadLockBoss or LucienBoss => NextAct,
                MouthpieceBoss => PuppetJoy,
                PlaywrightBoss => Writing,
                _ => Late
            },
            _ => score.Map
        };
    }

    private static void Play(string clip)
    {
        if (_clip == clip && _player != null && GodotObject.IsInstanceValid(_player))
        {
            return;
        }

        AudioStreamOggVorbis? stream = Load(clip);
        NRunMusicController? host = NRunMusicController.Instance;
        if (stream == null || host == null)
        {
            return;
        }

        AfterSetBgmVol(SaveManager.Instance.SettingsSave.VolumeBgm);
        AudioStreamPlayer? previous = _player;
        if (_clip != null && previous != null && GodotObject.IsInstanceValid(previous))
        {
            Resume[_clip] = previous.GetPlaybackPosition();
        }

        _player = new AudioStreamPlayer { Stream = stream, Bus = Bus, VolumeDb = SilentDb };
        _clip = clip;
        host.AddChild(_player);
        _player.Play(clip is Castle or SecretHall ? Resume.GetValueOrDefault(clip) : 0f);
        Fade(_player, Mathf.LinearToDb(Volume), false);
        FadeOut(previous);
    }

    private static void Release()
    {
        if (!_replaced)
        {
            return;
        }

        FadeOut(_player);
        _player = null;
        _clip = null;
        _replaced = false;
    }

    private static void FadeOut(AudioStreamPlayer? player)
    {
        if (player != null && GodotObject.IsInstanceValid(player))
        {
            Fade(player, SilentDb, true);
        }
    }

    private static void Fade(AudioStreamPlayer player, float decibels, bool release)
    {
        Tween tween = player.CreateTween();
        tween.SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(player, "volume_db", decibels, FadeSeconds);
        if (release)
        {
            tween.TweenCallback(Callable.From(player.QueueFree));
        }
    }

    private static void StopVanilla(NRunMusicController controller)
    {
        if (AccessTools.Field(typeof(NRunMusicController), "_proxy")?.GetValue(controller) is Node proxy && GodotObject.IsInstanceValid(proxy))
        {
            proxy.Call("stop_music");
        }

        AccessTools.Field(typeof(NRunMusicController), "_currentTrack")?.SetValue(controller, null);
    }

    private static AudioStreamOggVorbis? Load(string clip)
    {
        if (Cache.TryGetValue(clip, out AudioStreamOggVorbis? cached))
        {
            return cached;
        }

        string path = Root + clip + ".ogg";
        AudioStreamOggVorbis? stream = FileAccess.FileExists(path) ? AudioStreamOggVorbis.LoadFromBuffer(FileAccess.GetFileAsBytes(path)) : null;
        if (stream == null)
        {
            Log.Warn("[CrimsonSolitaire] 缺少音乐 " + path, 2);
            return null;
        }

        stream.Loop = true;
        stream.LoopOffset = LoopStart.GetValueOrDefault(clip);
        Cache[clip] = stream;
        return stream;
    }
}
