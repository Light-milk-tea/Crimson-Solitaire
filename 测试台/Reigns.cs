using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace CrimsonBench;

// 恐惧模式的支配：指定首领开一局，看普通战和精英有没有吃到效果、首领战里有没有撤掉。
public static partial class Bench
{
    private static async Task CheckReigns(List<ActModel> acts)
    {
        for (int index = 0; index < acts.Count; index++)
        {
            foreach (EncounterModel boss in acts[index].AllBossEncounters.ToList())
            {
                EncounterModel[] fights =
                [
                    acts[index].AllEncounters.FirstOrDefault(e => e.RoomType == RoomType.Monster && !e.IsWeak) ?? boss,
                    acts[index].AllEncounters.FirstOrDefault(e => e.RoomType == RoomType.Elite) ?? boss,
                    boss
                ];
                foreach (EncounterModel fight in fights.Distinct())
                {
                    Log.Info($"[Bench] BEGIN REIGN {boss.Id.Entry} {fight.Id.Entry}");
                    if (RunManager.Instance.DebugOnlyGetState() != null)
                    {
                        RunManager.Instance.CleanUp();
                        await Frames(5);
                    }

                    Player player = Player.CreateForNewRun(ModelDb.AllCharacters.First(who => who.Id.Entry == _config.Character), new UnlockState(SaveManager.Instance.Progress), 1uL);
                    RunState run = await NGame.Instance!.StartNewSingleplayerRun(player, false, acts, Array.Empty<ModifierModel>(), _config.Seed, GameMode.Dread, false, 10);
                    await Until(() => run.CurrentRoom != null && run.CurrentRoom.RoomType != RoomType.Unassigned, 30);
                    if (index > 0)
                    {
                        await RunManager.Instance.EnterAct(index, false);
                    }

                    run.Act.SetBossEncounter(boss);
                    run.RunModels.OfType<DreadRunModel>().First().AfterRunLoaded();
                    Write(new
                    {
                        kind = "reign",
                        boss = boss.Id.Entry,
                        fight = fight.Id.Entry,
                        dominion = run.Dominion?.Id.Entry,
                        text = run.Dominion?.Description.GetFormattedText(),
                        tips = run.Dominion?.ExtraHoverTips.Select(tip => tip is HoverTip hover ? hover.Title : tip.GetType().Name).ToArray(),
                        gold = player.Gold
                    });
                    await GiveDeck(run, player, index);
                    await Fight(fight, index, 0, run, player);
                    Write(new { kind = "after", left = run.Dominion?.Id.Entry, gold = player.Gold });
                    await Frames(5);
                }
            }
        }
    }
}
