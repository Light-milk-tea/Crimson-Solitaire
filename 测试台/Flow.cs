using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.AutoSlay;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace CrimsonBench;

// 整局流程：让游戏自带的自动游玩从主菜单点到结局，这里只负责旁听和记录。
public static partial class Bench
{
    private static bool Ours(ActModel act) => act.Id.Entry.StartsWith("CRIMSON_SOLITAIRE");

    private static async Task WalkWholeRun()
    {
        // 全新存档直接开局，不做任何手脚：玩家第一次装上 mod 就该进本作的三幕。
        Type? fork = AccessTools.TypeByName("ActLikeIt2.Events.ForkInTheRoadEvent");
        if (fork != null)
        {
            new Harmony("crimson.fork").Patch(AccessTools.Method(fork, "GenerateInitialOptions"), postfix: new HarmonyMethod(typeof(Bench), nameof(PickOurs)));
        }

        if (_config.Acts.Length > 0)
        {
            new Harmony("crimson.bench").Patch(
                AccessTools.Method(typeof(ActModel), nameof(ActModel.GetRandomList)),
                postfix: new HarmonyMethod(typeof(Bench), nameof(ForceActs)) { priority = Priority.Last });
        }

        new AutoSlayer().Start(_config.Seed, _config.Mode, Path.Combine(_config.Out, "autoslay.log"));
        string last = "";
        bool given = false;
        FieldInfo? playing = AccessTools.TypeByName("CrimsonSolitaire.Audio.SolitaireMusic")?.GetField("_clip", BindingFlags.NonPublic | BindingFlags.Static);
        string heard = "";
        while (true)
        {
            await Frames(5);
            RunState? run = RunManager.Instance.DebugOnlyGetState();
            if (run?.CurrentRoom == null || run.CurrentRoom.RoomType == RoomType.Unassigned)
            {
                if (last != "" && !AutoSlayer.IsActive)
                {
                    return;
                }

                continue;
            }

            Player player = run.Players[0];
            if (!given)
            {
                given = true;
                await GiveRelics(player);
                Write(new { kind = "run", character = player.Character.Id.Entry, acts = run.Acts.Select(act => act.Id.Entry).ToArray(), mode = run.GameMode.ToString(), run.AscensionLevel });
            }

            string clip = playing?.GetValue(null) as string ?? "";
            if (clip != heard)
            {
                heard = clip;
                Write(new { kind = "clip", clip, act = run.CurrentActIndex, room = run.CurrentRoom.RoomType.ToString(), id = RoomName(run.CurrentRoom), won = (run.CurrentRoom as CombatRoom)?.IsPreFinished });
            }

            string now = $"{run.CurrentActIndex}/{run.ActFloor}/{run.CurrentRoom.RoomType}/{RoomName(run.CurrentRoom)}";
            if (now != last)
            {
                last = now;
                Write(new { kind = "room", act = run.CurrentActIndex, actId = run.Act.Id.Entry, floor = run.TotalFloor, room = run.CurrentRoom.RoomType.ToString(), id = RoomName(run.CurrentRoom), hp = player.Creature.CurrentHp, gold = player.Gold, relics = player.Relics.Count });
            }
        }
    }

    // 同装 Act Like It 2 时，选幕界面只留下我们的幕，自动游玩就会照常去点它。
    private static void PickOurs(ref IReadOnlyList<MegaCrit.Sts2.Core.Events.EventOption> __result)
    {
        Write(new { kind = "fork", options = __result.Select(option => option.TextKey + "=" + option.Title.GetFormattedText()).ToArray() });
        List<MegaCrit.Sts2.Core.Events.EventOption> ours = __result.Where(option => ModelDb.Acts.Where(Ours).Any(act => act.Title.GetFormattedText() == option.Title.GetFormattedText())).ToList();
        if (ours.Count > 0)
        {
            __result = ours;
            // 开局那次自动游玩会自己点；幕间那次它只会干等，得替它选。
            if (RunManager.Instance.DebugOnlyGetState() is { TotalFloor: > 1 })
            {
                MegaCrit.Sts2.Core.Helpers.TaskHelper.RunSafely(ChooseSoon(ours[0]));
            }
        }
    }

    private static async Task ChooseSoon(MegaCrit.Sts2.Core.Events.EventOption option)
    {
        await Wait(3);
        await option.Chosen();
    }

    private static void ForceActs(ref IEnumerable<ActModel> __result) =>
        __result = _config.Acts.Take(3).Select(name => ModelDb.Acts.First(act => act.Id.Entry == name)).ToList();

    private static string RoomName(AbstractRoom? room) => room switch
    {
        CombatRoom combat => combat.Encounter.Id.Entry,
        EventRoom talk => talk.CanonicalEvent.Id.Entry,
        null => "",
        _ => room.GetType().Name
    };

    private static async Task GiveRelics(Player player)
    {
        foreach (string id in _config.Relics)
        {
            await RelicCmd.Obtain(ModelDb.GetById<RelicModel>(new ModelId("RELIC", id)).ToMutable(), player);
        }
    }

    // 存读档：每一幕走进一间房，存盘、退出、按“继续”的步骤读回来，前后逐项对比。
    private static async Task CheckReload(List<ActModel> acts)
    {
        for (int index = 0; index < 4; index++)
        {
            string stage = "开局";
            try
            {
                if (RunManager.Instance.DebugOnlyGetState() != null)
                {
                    RunManager.Instance.CleanUp();
                    await Frames(5);
                }

                Player player = Player.CreateForNewRun(ModelDb.AllCharacters.First(who => who.Id.Entry == _config.Character), new UnlockState(SaveManager.Instance.Progress), 1uL);
                RunState run = await NGame.Instance!.StartNewSingleplayerRun(player, true, acts.Take(3).ToList(), Array.Empty<ModifierModel>(), _config.Seed + index, GameMode.Standard, false, _config.Ascension);
                await Until(() => run.CurrentRoom != null && run.CurrentRoom.RoomType != RoomType.Unassigned, 30);
                await GiveRelics(player);
                await GiveDeck(run, player, index);
                stage = "进幕";
                if (index is 1 or 2)
                {
                    await RunManager.Instance.EnterAct(index, false);
                }
                else if (index == 3)
                {
                    // 第四幕只能照真实流程从第三幕接过去。
                    await RunManager.Instance.EnterAct(2, false);
                    await RunManager.Instance.EnterNextAct();
                }

                await Frames(10);
                stage = "走图";
                MapPoint start = run.Map.StartingMapPoint;
                if (index > 0)
                {
                    await RunManager.Instance.EnterMapCoord(start.coord);
                    await Wait(0.5);
                }

                if (_config.Deep)
                {
                    await RunManager.Instance.EnterMapCoord(start.Children.First().coord);
                    await Wait(1.5);
                }

                stage = "存盘";
                // 用游戏进房间时自己存的那份，和玩家中途退出时一样。
                if (SaveManager.Instance.CurrentRunSaveTask != null)
                {
                    await SaveManager.Instance.CurrentRunSaveTask;
                }

                string[] before = Snapshot(run);
                RunManager.Instance.CleanUp();
                await Frames(10);

                stage = "读档";
                SerializableRun save = SaveManager.Instance.LoadRunSave().SaveData!;
                RunState loaded = RunState.FromSerializable(save);
                await RunManager.Instance.SetUpSavedSingleplayer(loaded, save);
                NGame.Instance.ReactionContainer.InitializeNetworking(new NetSingleplayerGameService());
                await NGame.Instance.LoadRun(loaded, save.PreFinishedRoom);
                await Wait(1.5);
                string[] after = Snapshot(loaded);
                Write(new
                {
                    kind = "reload",
                    index,
                    same = before.SequenceEqual(after),
                    diff = before.Zip(after).Where(pair => pair.First != pair.Second).Select(pair => pair.First + "  =>  " + pair.Second).ToArray(),
                    state = after
                });
                await Shot("reload_" + index);
            }
            catch (Exception exception)
            {
                Write(new { kind = "reload", index, same = false, stage, error = exception.ToString() });
            }
        }
    }

    private static string[] Snapshot(RunState run)
    {
        Player player = run.Players[0];
        return
        [
            "幕 " + string.Join(",", run.Acts.Select(act => act.Id.Entry)) + " 当前 " + run.CurrentActIndex,
            "首领 " + run.Act.BossEncounter.Id.Entry,
            "节点 " + run.Map.GetAllMapPoints().Count() + " 位置 " + run.CurrentMapCoord,
            "房间 " + run.CurrentRoom?.RoomType + " " + RoomName(run.CurrentRoom),
            $"生命 {player.Creature.CurrentHp}/{player.Creature.MaxHp} 金币 {player.Gold}",
            "遗物 " + string.Join(",", player.Relics.Select(relic => relic.Id.Entry)),
            "牌组 " + string.Join(",", player.Deck.Cards.Select(card => card.Id.Entry + (card.IsUpgraded ? "+" : "")))
        ];
    }
}
