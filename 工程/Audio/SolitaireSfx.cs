using System.Text;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.TestSupport;

namespace CrimsonSolitaire.Audio;

internal static class SolitaireSfx
{
    public const string Root = "res://CrimsonSolitaire/ak/sfx/";

    private static readonly StringName SfxBus = new("SFX");
    private static readonly HashSet<string> MissingReported = [];
    private static readonly Dictionary<string, AudioStreamWav> Cache = [];

    public static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(SfxCmd), "PlayDamage"),
            prefix: new HarmonyMethod(typeof(SolitaireSfx), nameof(SkipVanillaImpact)));
    }

    private static bool SkipVanillaImpact(MonsterModel? monster)
    {
        return monster is not Monsters.SolitaireMonster;
    }

    public static void Play(string? clip, float volume = 1f)
    {
        if (string.IsNullOrEmpty(clip) || TestMode.IsOn)
        {
            return;
        }

        // 原版获得格挡会播 event:/sfx/block_gain。这里再叠一层技能音会盖过它。
        if (clip == "e_skill_buff")
        {
            volume = Math.Min(volume, 0.22f);
        }

        try
        {
            Node? host = Host();
            if (host == null)
            {
                return;
            }

            string path = Root + clip + ".wav";
            if (!Cache.TryGetValue(path, out AudioStreamWav? stream))
            {
                stream = LoadWav(path);
                if (stream != null)
                {
                    Cache[path] = stream;
                }
            }

            if (stream == null)
            {
                if (MissingReported.Add(path))
                {
                    Log.Warn("[CrimsonSolitaire] 缺少音效 " + path, 2);
                }

                return;
            }

            AudioStreamPlayer player = new()
            {
                Stream = stream,
                Bus = SfxBus,
                VolumeLinear = volume,
                Autoplay = true
            };
            player.Finished += player.QueueFree;
            host.AddChild(player);
        }
        catch (Exception exception)
        {
            Log.Warn($"[CrimsonSolitaire] 无法播放 {clip}：{exception.Message}", 2);
        }
    }

    private static AudioStreamWav? LoadWav(string path)
    {
        if (!Godot.FileAccess.FileExists(path))
        {
            return null;
        }

        byte[] file = Godot.FileAccess.GetFileAsBytes(path);
        if (file.Length < 44 || Encoding.ASCII.GetString(file, 0, 4) != "RIFF")
        {
            return null;
        }

        int channels = 1;
        int rate = 44100;
        byte[]? pcm = null;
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
                channels = BitConverter.ToInt16(file, start + 2);
                rate = BitConverter.ToInt32(file, start + 4);
                short bits = BitConverter.ToInt16(file, start + 14);
                if (format != 1 || bits != 16)
                {
                    return null;
                }
            }
            else if (id == "data")
            {
                pcm = file[start..(start + size)];
            }

            offset = start + size + (size & 1);
        }

        if (pcm == null || pcm.Length == 0)
        {
            return null;
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            Stereo = channels > 1,
            Data = pcm
        };
    }

    private static Node? Host()
    {
        return (Node?)NDebugAudioManager.Instance ?? NGame.Instance;
    }
}
