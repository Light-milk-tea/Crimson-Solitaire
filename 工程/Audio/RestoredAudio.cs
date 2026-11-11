// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.Homeland.Encounters;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.ThirstHall.Encounters;
using FileAccess = Godot.FileAccess;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using System.Collections.Generic;
using System.Text;
using System;

namespace CrimsonSolitaire.Audio;

internal static class SolitaireMusic
{
	private readonly record struct Cue(string Map, string Battle, string Elite);

	private readonly record struct Track(string Clip, float Volume);

	private const string Shop = "m_sys_rglk1shop_loop";

	private const float MusicVolume = 0.6f;

	private const float FadeSeconds = 0.9f;

	private const float SilentDb = -80f;

	private static readonly Cue Sunset = new Cue("m_sys_rglk1phantomcastle_loop", "m_bat_rglk1normal1_loop", "m_bat_rglk1phantomcastle_loop");

	private static readonly Cue Homeland = new Cue("m_sys_rglk1distortmap_loop", "m_bat_rglk1normal2_loop", "m_bat_rglk1csghost_loop");

	private static readonly Cue BloodMoon = new Cue("m_bat_rglk1normal2_loop", "m_bat_rglk1normal2_loop", "m_bat_rglk1normal2_loop");

	private static readonly Cue Thirst = new Cue("m_sys_rglk1secretstage_loop", "m_bat_rglk1normal2_loop", "m_bat_rglk1csghost_loop");

	private static readonly Dictionary<string, AudioStreamWav> Cache = new Dictionary<string, AudioStreamWav>();

	private static AudioStreamPlayer? _player;

	private static Tween? _levelTween;

	private static string? _clip;

	private static float _volume = 0.6f;

	private static bool _replaced;

	private static int _yieldDepth;

	public static void Install(Harmony harmony)
	{
		harmony.Patch(AccessTools.Method(typeof(NRunMusicController), "UpdateMusic"), new HarmonyMethod(typeof(SolitaireMusic), "BeforeUpdateMusic"));
		harmony.Patch(AccessTools.Method(typeof(NRunMusicController), "UpdateTrack", Type.EmptyTypes), new HarmonyMethod(typeof(SolitaireMusic), "BeforeUpdateTrack"));
		harmony.Patch(AccessTools.Method(typeof(NRunMusicController), "TriggerCampfireGoingOut"), new HarmonyMethod(typeof(SolitaireMusic), "BeforeCampfireGoingOut"));
	}

	private static bool BeforeCampfireGoingOut()
	{
		return !_replaced;
	}

	private static bool BeforeUpdateMusic(NRunMusicController __instance)
	{
		if (_yieldDepth > 0)
		{
			return true;
		}
		return !Handle(__instance, restartVanilla: false);
	}

	private static bool BeforeUpdateTrack(NRunMusicController __instance)
	{
		if (_yieldDepth > 0)
		{
			return true;
		}
		return !Handle(__instance, restartVanilla: true);
	}

	private static bool Handle(NRunMusicController controller, bool restartVanilla)
	{
		if (TestMode.IsOn || !TryGetAct(out IRunState state) || !(state?.Act is ISolitaireActRooms))
		{
			if (_replaced)
			{
				Stop();
				_replaced = false;
			}
			return false;
		}
		if (YieldsToVanilla(state))
		{
			if (_replaced)
			{
				Stop();
				_replaced = false;
			}
			if (restartVanilla && VanillaTrack(controller) == null)
			{
				_yieldDepth++;
				try
				{
					controller.UpdateMusic();
				}
				finally
				{
					_yieldDepth--;
				}
			}
			return false;
		}
		bool flag = !_replaced;
		bool flag2;
		if (!flag)
		{
			RoomType? roomType = state.CurrentRoom?.RoomType;
			if (roomType.HasValue)
			{
				RoomType valueOrDefault = roomType.GetValueOrDefault();
				if ((uint)(valueOrDefault - 1) <= 2u)
				{
					flag2 = true;
					goto IL_00cd;
				}
			}
			flag2 = false;
			goto IL_00cd;
		}
		goto IL_00d0;
		IL_00d0:
		if (flag)
		{
			StopVanillaMusic(controller);
			_replaced = true;
		}
		Track track = TrackFor(state);
		Play(track.Clip, track.Volume);
		return true;
		IL_00cd:
		flag = flag2;
		goto IL_00d0;
	}

	private static bool YieldsToVanilla(IRunState state)
	{
		if (!(state.CurrentRoom is EventRoom room))
		{
			return false;
		}
		EventModel evt = room.CanonicalEvent;
		if (evt is AncientEventModel || evt is TheArchitect)
		{
			return true;
		}
		return false;
	}

	private static string? VanillaTrack(NRunMusicController controller)
	{
		return AccessTools.Field(typeof(NRunMusicController), "_currentTrack")?.GetValue(controller) as string;
	}

	private static bool TryGetAct(out IRunState? state)
	{
		state = null;
		RunManager run = RunManager.Instance;
		if (run == null || !run.IsInProgress)
		{
			return false;
		}
		state = AccessTools.Property(typeof(RunManager), "State")?.GetValue(run) as IRunState;
		return state != null;
	}

	private static Track TrackFor(IRunState state)
	{
		int currentActIndex = state.CurrentActIndex;
		Cue cue = ((currentActIndex >= 3) ? Thirst : (currentActIndex switch
		{
			1 => Homeland, 
			2 => BloodMoon, 
			_ => Sunset, 
		}));
		Cue cue2 = cue;
		if (state.CurrentRoom is CombatRoom combat)
		{
			string boss = BossClip(combat.Encounter);
			if (boss != null)
			{
				return new Track(boss, 0.6f);
			}
		}
		return state.CurrentRoom?.RoomType switch
		{
			RoomType.Elite => new Track(cue2.Battle, 0.6f), 
			RoomType.Shop => new Track("m_sys_rglk1shop_loop", 0.6f), 
			_ => new Track(cue2.Map, 0.6f), 
		};
	}

	private static string? BossClip(EncounterModel encounter)
	{
		if (!(encounter is LucienBoss) && !(encounter is SadLockBoss) && !(encounter is MouthpieceBoss))
		{
			if (!(encounter is WanderingPuppetBoss))
			{
				if (!(encounter is SnowPairBoss) && !(encounter is AbandonedBoss) && !(encounter is ColossusBoss) && !(encounter is JetBoss))
				{
					if (!(encounter is FallenKnightsBoss))
					{
						if (encounter is PlaywrightBoss)
						{
							return "m_bat_cswrtr_loop";
						}
						return null;
					}
					return "m_bat_rglk1normal1_loop";
				}
				return "m_bat_rglk1normal2_loop";
			}
			return "m_bat_rglk1phantomcastle_loop";
		}
		return "m_bat_rglk1csghost_loop";
	}

	private static void Play(string clip, float volume)
	{
		if (_clip == clip && _player != null && GodotObject.IsInstanceValid(_player))
		{
			if (!(Math.Abs(_volume - volume) < 0.02f))
			{
				_volume = volume;
				_levelTween?.Kill();
				Fade(_player, volume, release: false);
			}
			return;
		}
		AudioStreamWav stream = Load(clip);
		if (stream == null)
		{
			return;
		}
		NRunMusicController host = NRunMusicController.Instance;
		if (host != null)
		{
			AudioStreamPlayer previous = _player;
			_levelTween?.Kill();
			_levelTween = null;
			_player = new AudioStreamPlayer
			{
				Stream = stream,
				Bus = Bus(),
				VolumeDb = -80f
			};
			host.AddChild(_player, forceReadableName: false, Node.InternalMode.Disabled);
			_player.VolumeDb = -80f;
			_player.Play();
			_player.VolumeDb = -80f;
			_clip = clip;
			_volume = volume;
			Fade(_player, volume, release: false);
			if (previous != null && GodotObject.IsInstanceValid(previous))
			{
				Fade(previous, 0f, release: true);
			}
		}
	}

	private static void Fade(AudioStreamPlayer player, float volume, bool release)
	{
		Tween tween = player.CreateTween();
		tween.SetTrans(Tween.TransitionType.Sine);
		tween.SetEase(Tween.EaseType.InOut);
		tween.TweenProperty(player, "volume_db", ToDb(volume), 0.8999999761581421);
		if (!release)
		{
			_levelTween = tween;
			return;
		}
		tween.TweenCallback(Callable.From(delegate
		{
			if (GodotObject.IsInstanceValid(player))
			{
				player.Stop();
				player.QueueFree();
			}
		}));
	}

	private static float ToDb(float linear)
	{
		if (!(linear <= 0.001f))
		{
			return 20f * MathF.Log10(linear);
		}
		return -80f;
	}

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
		if (AccessTools.Field(typeof(NRunMusicController), "_proxy")?.GetValue(controller) is Node proxy && GodotObject.IsInstanceValid(proxy))
		{
			proxy.Call("stop_music");
		}
		AccessTools.Field(typeof(NRunMusicController), "_currentTrack")?.SetValue(controller, null);
	}

	private static void Stop()
	{
		AudioStreamPlayer player = _player;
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
		if (Cache.TryGetValue(clip, out AudioStreamWav cached))
		{
			return cached;
		}
		string path = "res://CrimsonSolitaire/ak/music/" + clip + ".wav";
		if (!FileAccess.FileExists(path))
		{
			return null;
		}
		if (!TryReadPcm(FileAccess.GetFileAsBytes(path), out int rate, out bool stereo, out byte[] pcm) || pcm == null)
		{
			return null;
		}
		int bytesPerFrame = (stereo ? 4 : 2);
		AudioStreamWav stream = new AudioStreamWav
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
				short num = BitConverter.ToInt16(file, start);
				int channels = BitConverter.ToInt16(file, start + 2);
				rate = BitConverter.ToInt32(file, start + 4);
				short bits = BitConverter.ToInt16(file, start + 14);
				if (num != 1 || bits != 16)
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
		if (pcm != null)
		{
			return pcm.Length != 0;
		}
		return false;
	}
}
