using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace CrimsonBench;

// 联机测试：两个进程真连一局。正式版关掉了剧本工具的入口，这里打开。
public static partial class Bench
{
    private static void OpenCoop()
    {
        Harmony harmony = new("crimson.coop");
        harmony.Patch(AccessTools.Method(typeof(NGame), nameof(NGame.IsReleaseGame)),
            postfix: new HarmonyMethod(typeof(Bench), nameof(NotRelease)));
        harmony.Patch(AccessTools.Method(typeof(ActModel), nameof(ActModel.GetRandomList)),
            postfix: new HarmonyMethod(typeof(Bench), nameof(ForceAllActs)) { priority = Priority.Last });
        if (_config.Peer >= 0)
        {
            Godot.Callable.From(() => { TaskHelper.RunSafely(Hands()); }).CallDeferred();
        }
    }

    private static void NotRelease(ref bool __result) => __result = false;

    private static void ForceAllActs(ref IEnumerable<ActModel> __result) =>
        __result = _config.Acts.Select(name => ModelDb.Acts.First(act => act.Id.Entry == name)).ToList();

    // 每个进程自己替自己选事件选项、领奖励。两人故意选不同的，会开打的事件则投同一票。
    private static async Task Hands()
    {
        Dictionary<string, int> seen = [];
        EventModel? current = null;
        EventOption? last = null;
        while (true)
        {
            await Frames(10);
            if (RunManager.Instance?.DebugOnlyGetState() is not RunState run || CombatManager.Instance.IsInProgress)
            {
                continue;
            }

            try
            {
                if (NOverlayStack.Instance?.ScreenCount > 0)
                {
                    if (NOverlayStack.Instance.Peek() is Godot.CanvasItem cover && !cover.IsVisibleInTree())
                    {
                        Write(new { kind = "hidden", id = current?.Id.Entry, screen = cover.GetType().Name, map = NMapScreen.Instance?.IsOpen, self = cover.Visible, stack = NOverlayStack.Instance.Visible, problem = "" });
                        NMapScreen.Instance?.Close(false);
                        await Wait(0.5);
                        continue;
                    }

                    await Clear();
                    continue;
                }

                if (run.CurrentRoom is not EventRoom room || !room.CanonicalEvent.Id.Entry.StartsWith("CRIMSON"))
                {
                    continue;
                }

                if (!RunManager.Instance.EventSynchronizer.Events.Any())
                {
                    continue;
                }

                EventModel live = RunManager.Instance.EventSynchronizer.GetLocalEvent();
                if (live == current && live.IsFinished)
                {
                    Write(new { kind = "coop_end", id = live.Id.Entry, problem = "" });
                    current = null;
                }

                if (live.Id != room.CanonicalEvent.Id || live.IsFinished || live.CurrentOptions.Count == 0 || (last != null && live.CurrentOptions.Contains(last)))
                {
                    continue;
                }

                if (live != current)
                {
                    current = live;
                    seen[live.Id.Entry] = seen.GetValueOrDefault(live.Id.Entry, -1) + 1;
                    Write(new { kind = "coop_begin", id = live.Id.Entry, problem = "" });
                }

                List<EventOption> usable = live.CurrentOptions.Where(option => !option.IsLocked).ToList();
                if (usable.Count == 0)
                {
                    Write(new { kind = "coop", id = live.Id.Entry, problem = "没有能选的选项" });
                    current = null;
                    await Wait(3);
                    continue;
                }

                last = usable[(seen[live.Id.Entry] + (live.IsShared ? 0 : _config.Peer)) % usable.Count];
                Write(new { kind = "coop", id = live.Id.Entry, option = last.TextKey, problem = "" });
                RunManager.Instance.EventSynchronizer.ChooseLocalOption(live.CurrentOptions.ToList().IndexOf(last));
            }
            catch (Exception exception)
            {
                Write(new { kind = "coop", id = current?.Id.Entry, problem = exception.ToString() });
                await Wait(1);
            }
        }
    }
}

// 剧本里用：双方一起走进下一幕，和打完首领点继续是同一个入口。
public sealed class NextActCmd : AbstractConsoleCmd
{
    public override string CmdName => "crimsonnext";

    public override string Args => "";

    public override string Description => "Test only: enters the next act.";

    public override bool IsNetworked => true;

    public override CmdResult Process(Player? issuingPlayer, string[] args) =>
        new(RunManager.Instance.EnterNextAct(), success: true, "next act");
}

// 自带的 event 命令不记录开战前的状态，事件里一开打就会报错；这里走正常的进房流程。
public sealed class VisitEventCmd : AbstractConsoleCmd
{
    public override string CmdName => "crimsonevent";

    public override string Args => "<id:string>";

    public override string Description => "Test only: enters an event room.";

    public override bool IsNetworked => true;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        EventModel model = ModelDb.AllEvents.First(item => item.Id.Entry == args[0]);
        return new(RunManager.Instance.EnterRoomDebug(RoomType.Event, MegaCrit.Sts2.Core.Map.MapPointType.Unassigned, model, false), success: true, args[0]);
    }
}
