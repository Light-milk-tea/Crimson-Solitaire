using Godot;
using MegaCrit.Sts2.Core.AutoSlay.Handlers.Screens;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace CrimsonBench;

// 把每个事件的每条选项路径都走一遍：重开一局、进事件、按路径选，记录走完前后的变化。
public static partial class Bench
{
    private static readonly string[] Keepsakes = ["KAND_FLOWER", "FRIENDSHIP_PROOF", "BROKEN_DOLL"];

    private static async Task WalkEvents(List<ActModel> acts)
    {
        HashSet<string> seen = [];
        foreach (int index in _config.ActIndexes)
        {
            foreach (EventModel model in acts[index].AllEvents.ToList())
            {
                string id = model.Id.Entry;
                if (!seen.Add(id) || (_config.Only.Length > 0 && !_config.Only.Any(id.Contains)))
                {
                    continue;
                }

                // 富裕：带着所有信物和钱；拮据：1 点血、没有钱，看锁定说明。
                Queue<int[]> paths = new([[]]);
                int walked = 0;
                while (paths.Count > 0 && walked++ < 24)
                {
                    int[] path = paths.Dequeue();
                    for (int next = 0, count = await WalkPath(acts, index, model, path, false); next < count; next++)
                    {
                        paths.Enqueue([.. path, next]);
                    }
                }

                await WalkPath(acts, index, model, [], true);
            }
        }
    }

    private static string Snapshot(Player player) =>
        $"hp {player.Creature.CurrentHp}/{player.Creature.MaxHp} gold {player.Gold} deck {PileType.Deck.GetPile(player).Cards.Count}(+{PileType.Deck.GetPile(player).Cards.Count(card => card.IsUpgraded)}) relics {player.Relics.Count} potions {player.PotionSlots.Count(potion => potion != null)}";

    // 返回走到头之后还能选几个；事件已经结束则返回 0。
    private static async Task<int> WalkPath(List<ActModel> acts, int index, EventModel model, int[] path, bool poor)
    {
        string id = model.Id.Entry;
        string problem = "", before = "", after = "", page = "";
        List<string> chosen = [];
        List<object> options = [];
        int open = 0;
        try
        {
            if (RunManager.Instance.DebugOnlyGetState() != null)
            {
                RunManager.Instance.CleanUp();
                await Frames(5);
            }

            Player player = Player.CreateForNewRun<Ironclad>(new UnlockState(SaveManager.Instance.Progress), 1uL);
            RunState run = await NGame.Instance!.StartNewSingleplayerRun(player, false, acts, Array.Empty<ModifierModel>(), _config.Seed + path.Sum(), GameMode.Standard, false, _config.Ascension);
            await Until(() => run.CurrentRoom != null && run.CurrentRoom.RoomType != RoomType.Unassigned, 30);
            if (index > 0)
            {
                await RunManager.Instance.EnterAct(index, false);
            }

            if (poor)
            {
                await PlayerCmd.LoseGold(player.Gold, player, GoldLossType.Spent);
                await CreatureCmd.SetCurrentHp(player.Creature, 1);
            }
            else
            {
                await PlayerCmd.GainGold(200, player);
                foreach (string name in Keepsakes)
                {
                    await RelicCmd.Obtain(ModelDb.GetById<RelicModel>(new ModelId("RELIC", "CRIMSON_SOLITAIRE_RELIC_" + name)).ToMutable(), player);
                }

                await CreatureCmd.SetCurrentHp(player.Creature, 45);
            }

            await RunManager.Instance.EnterRoomDebug(RoomType.Event, MapPointType.Unassigned, model, false);
            await Until(() => RunManager.Instance.EventSynchronizer.GetLocalEvent() is { CurrentOptions.Count: > 0 }, 15);
            before = Snapshot(player);
            foreach (int choice in path)
            {
                EventModel live = RunManager.Instance.EventSynchronizer.GetLocalEvent();
                List<EventOption> usable = live.CurrentOptions.Where(option => !option.IsLocked).ToList();
                EventOption pick = usable[choice];
                chosen.Add(pick.Title.GetFormattedText());
                RunManager.Instance.EventSynchronizer.ChooseLocalOption(live.CurrentOptions.ToList().IndexOf(pick));
                ulong start = Time.GetTicksMsec();
                bool fought = false;
                while (true)
                {
                    await Frames(5);
                    if (Time.GetTicksMsec() - start > 40000)
                    {
                        problem = "选完后没有反应";
                        break;
                    }

                    if (CombatManager.Instance.IsInProgress)
                    {
                        fought = true;
                        await WinNow();
                        continue;
                    }

                    if (NOverlayStack.Instance?.ScreenCount > 0)
                    {
                        await Clear();
                        continue;
                    }

                    live = RunManager.Instance.EventSynchronizer.GetLocalEvent();
                    if (live.IsFinished || (live.CurrentOptions.Count > 0 && !live.CurrentOptions.Contains(pick)))
                    {
                        if (!fought || run.CurrentRoom is EventRoom)
                        {
                            break;
                        }
                    }
                }

                if (problem != "")
                {
                    break;
                }
            }

            EventModel end = RunManager.Instance.EventSynchronizer.GetLocalEvent();
            page = end.Description?.GetFormattedText() ?? "";
            after = Snapshot(player);
            if (!end.IsFinished && problem == "")
            {
                foreach (EventOption option in end.CurrentOptions)
                {
                    options.Add(new { locked = option.IsLocked, title = option.Title.GetFormattedText(), text = option.Description.GetFormattedText() });
                }

                open = poor ? 0 : end.CurrentOptions.Count(option => !option.IsLocked);
            }

            if (_config.Shots)
            {
                await Wait(1.2);
                await Shot($"{id}_{(poor ? "poor" : string.Join("", path))}");
            }
        }
        catch (Exception exception)
        {
            problem = exception.ToString();
        }

        Write(new { kind = "event", id, poor, path = string.Join(" > ", chosen), before, after, page, options, problem });
        return problem == "" ? open : 0;
    }

    private static async Task WinNow()
    {
        await Until(() => !CombatManager.Instance.IsInProgress || CombatManager.Instance.DebugOnlyGetState()?.Enemies.Count > 0, 10);
        await Wait(0.5);
        for (int i = 0; i < 12 && CombatManager.Instance.IsInProgress; i++)
        {
            List<Creature> alive = CombatManager.Instance.DebugOnlyGetState()?.Enemies.Where(enemy => enemy.IsAlive).ToList() ?? [];
            if (alive.Count > 0)
            {
                await CreatureCmd.Kill(alive);
            }

            await Wait(0.5);
            await CombatManager.Instance.CheckWinCondition();
        }

        await Until(() => NOverlayStack.Instance?.ScreenCount > 0, 8);
    }

    // 把奖励界面领完关掉，用的是游戏自带的自动通关组件。
    private static async Task Clear()
    {
        Rng rng = new(7u);
        using CancellationTokenSource limit = new(TimeSpan.FromSeconds(25));
        IOverlayScreen? screen = NOverlayStack.Instance?.Peek();
        if (screen is NCardRewardSelectionScreen)
        {
            await new CardRewardScreenHandler().HandleAsync(rng, limit.Token);
        }
        else if (screen is NRewardsScreen)
        {
            await new RewardsScreenHandler().HandleAsync(rng, limit.Token);
        }
        else if (screen is NDeckUpgradeSelectScreen)
        {
            await new DeckUpgradeScreenHandler().HandleAsync(rng, limit.Token);
        }
        else if (screen is NDeckTransformSelectScreen)
        {
            await new DeckTransformScreenHandler().HandleAsync(rng, limit.Token);
        }
        else if (screen is NDeckCardSelectScreen)
        {
            await new DeckCardSelectScreenHandler().HandleAsync(rng, limit.Token);
        }
        else
        {
            await Wait(0.3);
        }
    }
}
