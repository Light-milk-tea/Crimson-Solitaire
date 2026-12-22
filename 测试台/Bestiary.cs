using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.Bestiary;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace CrimsonBench;

// 图鉴和遗物：打开真的怪物图鉴，把本作每只怪的每个招式点一遍；再逐件读遗物文字、核对触发数值。
public static partial class Bench
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private static bool Ours(AbstractModel model) => model.Id.Entry.StartsWith("CRIMSON_SOLITAIRE");

    private static async Task WalkBestiary()
    {
        ProgressState progress = SaveManager.Instance.Progress;
        HashSet<ModelId> discovered = (HashSet<ModelId>)typeof(ProgressState).GetField("_discoveredActs", Hidden)!.GetValue(progress)!;
        discovered.UnionWith(ModelDb.Acts.Select(act => act.Id));
        ModelId hero = ModelDb.Character<Ironclad>().Id;
        foreach (MonsterModel monster in ModelDb.AllEncounters.Concat(ModelDb.EventEncounters).SelectMany(e => e.AllPossibleMonsters).DistinctBy(m => m.Id).Where(Ours).ToList())
        {
            progress.GetOrCreateEnemyStats(monster.Id).FightStats.Add(new FightStats { Character = hero, Wins = 1 });
        }

        await Until(() => NGame.Instance!.MainMenu != null, 30);
        NGame.Instance!.MainMenu!.OpenCompendiumSubmenu().OpenBestiary();
        await Wait(1);
        NBestiary book = NBestiary.Instance!;
        Control list = (Control)typeof(NBestiary).GetField("_bestiaryList", Hidden)!.GetValue(book)!;
        MethodInfo select = typeof(NBestiary).GetMethod("SelectMonster", Hidden)!;
        FieldInfo moves = typeof(NBestiary).GetField("_moveList", Hidden)!;
        FieldInfo layout = typeof(NBestiary).GetField("_currentLayout", Hidden)!;
        List<NBestiaryEntry> entries = list.GetChildren().OfType<NBestiaryEntry>().Where(e => e.IsDiscovered && e.Entry.monsterModel != null && Ours(e.Entry.monsterModel)).ToList();
        Write(new { kind = "bestiary", total = list.GetChildCount(), ours = entries.Count });
        foreach (NBestiaryEntry entry in entries)
        {
            string id = entry.Entry.monsterModel!.Id.Entry;
            if (_config.Only.Length > 0 && !_config.Only.Any(id.Contains))
            {
                continue;
            }

            List<string> done = [], bad = [];
            try
            {
                select.Invoke(book, [entry]);
                await Wait(0.4);
                await Shot("book_" + id);
                NCreature creature = ((NBestiaryLayout)layout.GetValue(book)!).GetCreatures().Single();
                foreach (NBestiaryMoveButton button in ((Node)moves.GetValue(book)!).GetChildren().OfType<NBestiaryMoveButton>().Where(b => !b.IsQueuedForDeletion()).ToList())
                {
                    BestiaryMonsterMove move = button.Move;
                    done.Add(move.displayName);
                    try
                    {
                        Task task = Task.CompletedTask;
                        if (move.stateId != null)
                        {
                            MonsterModel monster = creature.Entity.Monster!;
                            monster.BeforeAnimPlayedInCompendium(move.stateId);
                            monster.SetMoveImmediate((MoveState)monster.MoveStateMachine!.States[move.stateId], true);
                            task = monster.PerformMove();
                        }
                        else if (move.action != null)
                        {
                            task = move.action();
                        }

                        if (await Task.WhenAny(task, Task.Delay(8000)) != task)
                        {
                            bad.Add(move.displayName + "：没有结束");
                        }

                        await task.WaitAsync(TimeSpan.FromMilliseconds(1));
                    }
                    catch (Exception exception)
                    {
                        bad.Add(move.displayName + "：" + exception.ToString()[..Math.Min(700, exception.ToString().Length)]);
                    }

                    await Frames(3);
                }
            }
            catch (Exception exception)
            {
                bad.Add("打开：" + (exception.InnerException ?? exception).ToString()[..700]);
            }

            Write(new { kind = "book", id, moves = done, bad });
        }
    }

    private static async Task CheckRelics(List<ActModel> acts)
    {
        foreach (RelicModel relic in ModelDb.AllRelics.Where(Ours))
        {
            string problem = "";
            string[] tips = [];
            try
            {
                _ = relic.Title.GetFormattedText() + relic.Flavor.GetFormattedText();
                tips = relic.HoverTips.OfType<HoverTip>().Select(tip => tip.Title + "：" + tip.Description).ToArray();
            }
            catch (Exception exception)
            {
                problem = exception.Message;
            }

            Write(new { kind = "relic", id = relic.Id.Entry, tips, problem });
        }

        Player player = Player.CreateForNewRun<Ironclad>(new UnlockState(SaveManager.Instance.Progress), 1uL);
        RunState run = await NGame.Instance!.StartNewSingleplayerRun(player, false, acts, Array.Empty<ModifierModel>(), _config.Seed, GameMode.Standard, false, 0);
        await Until(() => run.CurrentRoom != null && run.CurrentRoom.RoomType != RoomType.Unassigned, 30);
        foreach (string name in new[] { "RIGHT_MIGRATORY_EYE", "LEFT_MIGRATORY_EYE", "EPIPHANY", "BLANK_WILL" })
        {
            await RelicCmd.Obtain(ModelDb.AllRelics.First(r => r.Id.Entry.EndsWith("RELIC_" + name)).ToMutable(), player);
        }

        EncounterModel boss = ModelDb.AllEncounters.First(e => e.Id.Entry.EndsWith("COLOSSUS_BOSS")).ToMutable();
        await RunManager.Instance.EnterRoomDebug(boss.RoomType, MapPointType.Unassigned, boss, true);
        for (int round = 1; round <= 2; round++)
        {
            int now = round;
            await Until(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play && player.PlayerCombatState.TurnNumber == now, 40);
            await Wait(0.6);
            CombatState state = CombatManager.Instance.DebugOnlyGetState()!;
            Creature foe = state.Enemies.First();
            await PlayerCmd.GainEnergy(5, player);
            foreach (string entry in new[] { "STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "DEFEND_IRONCLAD", "DEFEND_IRONCLAD" })
            {
                CardModel card = state.CreateCard(ModelDb.AllCards.First(c => c.Id.Entry == entry), player);
                await CardPileCmd.Add(card, PileType.Hand);
            }

            Write(new { kind = "start", round, energy = player.PlayerCombatState!.Energy, powers = player.Creature.Powers.Select(p => p.Id.Entry + p.Amount), foe = foe.Powers.Select(p => p.Id.Entry + p.Amount), lit = player.Relics.Where(r => r.Status == RelicStatus.Active).Select(r => r.Id.Entry) });
            if (round == 1)
            {
                await Shot("relics");
            }

            foreach (string entry in new[] { "STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "DEFEND_IRONCLAD", "DEFEND_IRONCLAD" })
            {
                CardModel card = PileType.Hand.GetPile(player).Cards.First(c => c.Id.Entry == entry);
                Creature? target = entry.StartsWith("STRIKE") ? foe : null;
                double shown = Shown(card, target == null ? "Block" : "Damage", target);
                int hp = foe.CurrentHp, foeBlock = foe.Block, block = player.Creature.Block;
                bool ok = card.TryManualPlay(target);
                await Frames(2);
                await Until(() => !RunManager.Instance.ActionExecutor.IsRunning && !PileType.Hand.GetPile(player).Cards.Contains(card), 8);
                await Wait(0.3);
                Write(new { kind = "play", round, entry, ok, shown, damage = hp - foe.CurrentHp + foeBlock - foe.Block, block = player.Creature.Block - block });
            }

            PlayerCmd.EndTurn(player, false);
        }

        await Wait(3);
    }
}
