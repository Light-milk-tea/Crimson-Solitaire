using MegaCrit.Sts2.Core.HoverTips;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;

namespace CrimsonBench;

// 只在沙盒里用的测试台：按配置逐场进战斗，用同一套打法打完，记录回合数、掉血和截图。
[ModInitializer("Initialize")]
public static partial class Bench
{
    public sealed class Config
    {
        public string Out { get; set; } = "";
        public string[] Acts { get; set; } = [];
        public int[] ActIndexes { get; set; } = [];
        public string[] Only { get; set; } = [];
        // 只打点名的遭遇（事件战不在怪池里，只能这样进），用 ActIndexes 的第一项当幕数。
        public string[] Encounters { get; set; } = [];
        public int Repeats { get; set; } = 1;
        public bool Shots { get; set; }
        public bool Fast { get; set; } = true;
        public int Ascension { get; set; }
        public string Character { get; set; } = "IRONCLAD";
        public bool Dummy { get; set; }
        // 只拍开场和前两回合，然后直接结束这一场。
        public bool Peek { get; set; }
        // 不打架，改为走一遍各幕事件的所有选项。
        public bool Events { get; set; }

        // 用游戏自带的自动游玩跑完整局。Mode 可以是 standard、blitz、dread。
        public bool Whole { get; set; }
        public string? Mode { get; set; }

        // 每一幕存盘再读回来。Deep 表示先走进第一间房。
        public bool Reload { get; set; }
        public bool Deep { get; set; }
        public string[] Relics { get; set; } = [];

        // 恐惧模式：逐个首领验证支配，各打普通战、精英和首领本人。
        public bool Reigns { get; set; }

        // 联机：交给游戏自带的联机剧本工具，脚本由 coop.py 生成。
        public bool Coop { get; set; }

        // 联机事件测试时是第几个玩家；-1 表示不自动选事件。
        public int Peer { get; set; } = -1;

        public bool Measure { get; set; }

        // 敌方回合连拍，看特效。
        public bool Dense { get; set; }
        public int DenseRounds { get; set; } = 4;

        // 点一遍怪物图鉴，核对遗物。
        public bool Book { get; set; }
        public string Seed { get; set; } = "CRIMSON1";
    }

    private static Config _config = new();
    private static StreamWriter? _log;

    public static void Initialize()
    {
        string? path = CommandLineHelper.GetValue("bench");
        if (path == null)
        {
            return;
        }

        _config = JsonSerializer.Deserialize<Config>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        Directory.CreateDirectory(_config.Out);
        _log = new StreamWriter(Path.Combine(_config.Out, "bench.jsonl"), false) { AutoFlush = true };
        if (_config.Coop)
        {
            OpenCoop();
            return;
        }

        Callable.From(() => { TaskHelper.RunSafely(Run()); }).CallDeferred();
    }

    private static void Write(object row) => _log!.WriteLine(JsonSerializer.Serialize(row, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private static async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task<bool> Until(Func<bool> condition, double seconds)
    {
        ulong start = Time.GetTicksMsec();
        while (!condition())
        {
            if (Time.GetTicksMsec() - start > seconds * 1000)
            {
                return false;
            }

            await Frames(1);
        }

        return true;
    }

    private static async Task Run()
    {
        try
        {
            while (NGame.Instance == null)
            {
                await Frames(1);
            }

            await NGame.Instance.GameStartupComplete;
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus, true);
            DisplayServer.WindowSetPosition(new Vector2I(-4000, 100));
            await Frames(30);
            if (_config.Whole)
            {
                await WalkWholeRun();
                Write(new { kind = "done" });
                return;
            }

            SaveManager.Instance.PrefsSave.FastMode = _config.Fast ? FastModeType.Instant : _config.Dense ? FastModeType.Normal : FastModeType.Fast;
            SaveManager.Instance.SetFtuesEnabled(false);
            Rng picks = new(12345u);
            CardSelectorStack.SetTestSelector(new AutoSlayCardSelector(picks));

            List<ActModel> all = ModelDb.Acts.ToList();
            Write(new { kind = "acts", acts = all.Select(act => act.Id.Entry).ToArray() });
            List<ActModel> acts = _config.Acts.Length == 0
                ? ActModel.GetDefaultList().ToList()
                : _config.Acts.Select(name => all.First(act => act.Id.Entry == name)).ToList();

            if (_config.Measure)
            {
                await MeasureBodies();
                Write(new { kind = "done" });
                return;
            }

            if (_config.Reload)
            {
                await CheckReload(acts);
                Write(new { kind = "done" });
                return;
            }

            if (_config.Reigns)
            {
                await CheckReigns(acts);
                Write(new { kind = "done" });
                return;
            }

            if (_config.Book)
            {
                await WalkBestiary();
                await CheckRelics(acts);
                Write(new { kind = "done" });
                return;
            }

            if (_config.Events)
            {
                await WalkEvents(acts);
                Write(new { kind = "done" });
                return;
            }

            foreach (int index in _config.ActIndexes.Length == 0 ? Enumerable.Range(0, acts.Count) : _config.ActIndexes)
            {
                for (int repeat = 0; repeat < _config.Repeats; repeat++)
                {
                    await RunAct(acts, index, repeat);
                }
            }

            Write(new { kind = "done" });
        }
        catch (Exception exception)
        {
            Write(new { kind = "crash", error = exception.ToString() });
        }
        finally
        {
            _log!.Close();
            Tree.Quit();
        }
    }

    private static async Task RunAct(List<ActModel> acts, int index, int repeat)
    {
        IEnumerable<EncounterModel> pool = _config.Encounters.Length > 0
            ? _config.Encounters.Select(name => ModelDb.GetById<EncounterModel>(new ModelId("ENCOUNTER", name)))
            : acts[index].AllEncounters.OrderBy(e => e.RoomType).ThenBy(e => e.IsWeak ? 0 : 1);
        foreach (EncounterModel encounter in pool.ToList())
        {
            string id = encounter.Id.Entry;
            if (_config.Only.Length > 0 && !_config.Only.Any(id.Contains))
            {
                continue;
            }

            Log.Info($"[Bench] BEGIN {id}");
            if (RunManager.Instance.DebugOnlyGetState() != null)
            {
                RunManager.Instance.CleanUp();
                await Frames(5);
            }

            Player player = Player.CreateForNewRun(ModelDb.AllCharacters.First(who => who.Id.Entry == _config.Character), new UnlockState(SaveManager.Instance.Progress), 1uL);
            RunState run = await NGame.Instance!.StartNewSingleplayerRun(player, false, acts, Array.Empty<ModifierModel>(), _config.Seed + repeat, GameMode.Standard, false, _config.Ascension);
            await Until(() => run.CurrentRoom != null && run.CurrentRoom.RoomType != RoomType.Unassigned, 30);
            if (index > 0)
            {
                await RunManager.Instance.EnterAct(index, false);
            }

            await GiveDeck(run, player, index);
            await Fight(encounter, index, repeat, run, player);
            Log.Info($"[Bench] END {id}");
            await Frames(5);
        }
    }

    private static readonly string[][] Extra =
    [
        ["POMMEL_STRIKE", "SHRUG_IT_OFF", "TWIN_STRIKE", "IRON_WAVE"],
        ["POMMEL_STRIKE+", "SHRUG_IT_OFF+", "SHRUG_IT_OFF", "TWIN_STRIKE+", "IRON_WAVE+", "UPPERCUT", "INFLAME+", "FLAME_BARRIER", "THUNDERCLAP", "HEMOKINESIS+"],
        ["POMMEL_STRIKE+", "POMMEL_STRIKE+", "SHRUG_IT_OFF+", "SHRUG_IT_OFF+", "TWIN_STRIKE+", "UPPERCUT+", "INFLAME+", "INFLAME+", "FLAME_BARRIER+", "IMPERVIOUS+", "THUNDERCLAP+", "HEMOKINESIS+", "BLUDGEON+", "BATTLE_TRANCE+", "OFFERING+"],
        ["POMMEL_STRIKE+", "POMMEL_STRIKE+", "SHRUG_IT_OFF+", "SHRUG_IT_OFF+", "TWIN_STRIKE+", "UPPERCUT+", "INFLAME+", "INFLAME+", "FLAME_BARRIER+", "IMPERVIOUS+", "THUNDERCLAP+", "HEMOKINESIS+", "BLUDGEON+", "BATTLE_TRANCE+", "OFFERING+", "DEMON_FORM+", "FLAME_BARRIER+"],
    ];

    // 其他角色的牌：故意挑会碰到各种机制的（多段、中毒、随从攻击、充能球、星星）。每幕在前一幕基础上往上加。
    private static readonly Dictionary<string, string[][]> Others = new()
    {
        ["SILENT"] =
        [
            ["POISONED_STAB", "DEADLY_POISON", "BACKFLIP", "CLOAK_AND_DAGGER"],
            ["BLADE_DANCE+", "DAGGER_SPRAY+", "FOOTWORK+", "LEG_SWEEP+", "NOXIOUS_FUMES", "DASH+"],
            ["PREDATOR+", "BLADE_DANCE+", "ACCURACY+", "BOUNCING_FLASK+", "ADRENALINE+", "BLUR+", "DODGE_AND_ROLL+"],
            ["ECHOING_SLASH+", "AFTERIMAGE+"],
        ],
        ["REGENT"] =
        [
            ["PHOTON_CUT", "GLOW", "PATTER", "CLOAK_OF_STARS"],
            ["ASTRAL_PULSE+", "GAMMA_BLAST+", "KINGLY_KICK+", "PARTICLE_WALL+", "SOLAR_STRIKE+", "GATHER_LIGHT+"],
            ["SEVEN_STARS+", "BOMBARDMENT+", "GENESIS+", "NEUTRON_AEGIS+", "BULWARK+", "SHINING_STRIKE+", "BIG_BANG+"],
            ["COMET+", "CRASH_LANDING+"],
        ],
        ["NECROBINDER"] =
        [
            ["POKE", "FETCH", "DEFY", "BLIGHT_STRIKE"],
            ["RATTLE+", "FLATTEN+", "GRAVE_WARDEN+", "SIC_EM+", "PULL_AGGRO+", "REAP+"],
            ["HIGH_FIVE+", "BONE_SHARDS+", "COUNTDOWN+", "DEATHBRINGER+", "SPUR+", "LETHALITY+", "REANIMATE+"],
            ["SQUEEZE+", "NECRO_MASTERY+"],
        ],
        ["DEFECT"] =
        [
            ["BALL_LIGHTNING", "COLD_SNAP", "LEAP", "BEAM_CELL"],
            ["GLACIER+", "DEFRAGMENT+", "SWEEPING_BEAM+", "COOLHEADED+", "BARRAGE+", "THUNDER+"],
            ["HYPERBEAM+", "RAINBOW+", "DARKNESS+", "BUFFER+", "SUNDER+", "BOOT_SEQUENCE+", "FUSION+"],
            ["ECHO_FORM+", "METEOR_STRIKE+"],
        ],
        ["FOOL"] =
        [
            ["ARROW_STAB", "TWIN_SHOT", "NOCK", "BRACE"],
            ["QUICK_SHOT+", "HEAVY_SHOT+", "HOBBLING_SHOT+", "RAIN_SHOT+", "HARMONIC_SHIELD+", "COVERING_FIRE+"],
            ["EXPLOSIVE_ARROWS+", "SERRATED_ARROWS+", "REPEAT_SHOT+", "TRICK_SHOT+", "WAH_BLAST+", "CHO_FIRM+", "QUIVER+"],
            ["DIVINE_SHOT+", "MYTHIC_FORM+"],
        ],
    };

    private static IEnumerable<string> Pack(int act) => Others.TryGetValue(_config.Character, out string[][]? packs)
        ? packs.Take(act + 1).SelectMany(pack => pack)
        : Extra[Math.Min(act, Extra.Length - 1)];

    private static async Task GiveDeck(RunState run, Player player, int act)
    {
        foreach (string entry in Pack(act))
        {
            CardModel? canonical = ModelDb.AllCards.FirstOrDefault(card => card.Id.Entry == entry.TrimEnd('+'));
            if (canonical == null)
            {
                Write(new { kind = "nocard", entry });
                continue;
            }

            CardModel card = run.CreateCard(canonical, player);
            if (entry.EndsWith('+'))
            {
                CardCmd.Upgrade(card, CardPreviewStyle.None);
            }

            await CardPileCmd.Add(card, PileType.Deck, CardPilePosition.Bottom, null, true);
        }

        foreach (CardModel basic in PileType.Deck.GetPile(player).Cards.Where(card => card.Id.Entry == "BASH").ToList())
        {
            if (act > 0)
            {
                CardCmd.Upgrade(basic, CardPreviewStyle.None);
            }
        }
    }

    private static async Task Fight(EncounterModel canonical, int act, int repeat, RunState run, Player player)
    {
        string id = canonical.Id.Entry;
        EncounterModel encounter = canonical.ToMutable();
        encounter.DebugSetRng((ulong)(1000 + repeat));
        List<object> turns = [];
        string problem = "";
        int lost = 0, startHp = player.Creature.MaxHp, enemyHp = 0, round = 0, worst = 0;
        ulong began = Time.GetTicksMsec();
        try
        {
            await RunManager.Instance.EnterRoomDebug(encounter.RoomType, MapPointType.Unassigned, encounter, !_config.Fast);
            if (!await Until(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, 40))
            {
                problem = "never reached first turn";
            }

            enemyHp = CombatManager.Instance.DebugOnlyGetState()?.Enemies.Sum(e => e.MaxHp) ?? 0;
            await Music(id);
            int last = 0;
            while (problem == "" && CombatManager.Instance.IsInProgress)
            {
                CombatState state = CombatManager.Instance.DebugOnlyGetState()!;
                round = player.PlayerCombatState!.TurnNumber;
                last = round;
                string intents = string.Join(" | ", state.Enemies.Where(e => e.IsAlive).Select(Describe));
                int incoming = Incoming(state, player.Creature);
                if (_config.Shots && (round <= 7 || round % 4 == 0))
                {
                    await Wait(_config.Peek ? 3.5 : 1.0);
                    await Shot($"{id}_t{round:00}");
                }

                if (!_config.Dummy)
                {
                    if (round > 15 && _config.Character != "IRONCLAD")
                {
                    // 机器人不会玩的角色会拖很久，后面逐回合加力量收尾；这种场次只看稳定，不看掉血。
                    await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), player.Creature, 8, player.Creature, null);
                }

                await PlayTurn(player, round);
                }

                if (!CombatManager.Instance.IsInProgress)
                {
                    turns.Add(new { round, intents, incoming, lost = 0 });
                    break;
                }

                int before = player.Creature.CurrentHp;
                int block = player.Creature.Block;
                if (player.PlayerCombatState.Phase == PlayerTurnPhase.Play && player.PlayerCombatState.TurnNumber == round)
                {
                    PlayerCmd.EndTurn(player, false);
                }

                if (_config.Dense && round <= _config.DenseRounds)
                {
                    // 等到真的轮到敌人再开拍，一直拍到玩家能出牌为止。
                    await Until(() => !CombatManager.Instance.IsInProgress || CombatManager.Instance.DebugOnlyGetState()?.CurrentSide == CombatSide.Enemy, 10);
                    for (int frame = 0; frame < 70 && CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Phase != PlayerTurnPhase.Play; frame++)
                    {
                        await Shot($"{id}_t{round:00}_f{frame:00}");
                        await Wait(0.05);
                    }
                }
                else if (_config.Shots && round <= 6)
                {
                    await Wait(0.9);
                    await Shot($"{id}_t{round:00}e");
                }

                if (!await Until(() => !CombatManager.Instance.IsInProgress || player.Creature.IsDead || (player.PlayerCombatState?.Phase == PlayerTurnPhase.Play && player.PlayerCombatState.TurnNumber > last), 60))
                {
                    problem = $"stuck after turn {round}, phase={player.PlayerCombatState?.Phase}";
                    await Shot($"{id}_STUCK");
                    break;
                }

                int now = player.Creature.CurrentHp;
                int hit = Math.Max(0, before - now);
                lost += hit;
                worst = Math.Max(worst, hit);
                turns.Add(new { round, intents, incoming, block, lost = hit, powers = string.Join(",", player.Creature.Powers.Select(p => $"{p.Id.Entry}:{p.Amount}")) });
                if (player.Creature.IsDead)
                {
                    problem = "player died in one turn";
                    break;
                }

                if (CombatManager.Instance.IsInProgress)
                {
                    await CreatureCmd.SetCurrentHp(player.Creature, player.Creature.MaxHp);
                }

                if (_config.Peek && round >= 2)
                {
                    await WinNow();
                    break;
                }

                if (round >= 40)
                {
                    problem = "over 40 turns";
                }
            }

            await Until(() => !CombatManager.Instance.IsInProgress, 5);
        }
        catch (Exception exception)
        {
            problem = exception.ToString();
        }

        Write(new { kind = "fight", act, repeat, id, room = canonical.RoomType.ToString(), weak = canonical.IsWeak, enemyHp, rounds = round, lost, worst, startHp, problem, ms = Time.GetTicksMsec() - began, turns });
    }

    private static readonly HashSet<string> Told = [];

    // 每个能力第一次出现时，记下玩家悬停时真正看到的文字。
    // 记下正在放的曲子、进度有没有往前走、总线音量是否跟着设置变。
    private static async Task Music(string id)
    {
        await Wait(1.2);
        List<AudioStreamPlayer> players = Tree.Root.FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>()
            .Where(node => node.Stream is AudioStreamOggVorbis && node.Playing && !node.IsQueuedForDeletion()).ToList();
        float[] before = players.Select(node => node.GetPlaybackPosition()).ToArray();
        await Wait(0.3);
        Write(new
        {
            kind = "music",
            id,
            players = players.Select((node, i) => !GodotObject.IsInstanceValid(node) ? "已淡出" : $"{node.Stream.GetLength():0}s 循环{((AudioStreamOggVorbis)node.Stream).Loop} 前进{node.GetPlaybackPosition() - before[i]:0.0} 音量{node.VolumeDb:0.0}dB 总线{node.Bus} {AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(node.Bus)):0.0}dB").ToArray()
        });
    }

    private static void Tell(Creature creature)
    {
        foreach (PowerModel power in creature.Powers.ToList())
        {
            if (Told.Add(power.Id.Entry))
            {
                string text;
                try
                {
                    text = string.Join(" / ", power.HoverTips.OfType<HoverTip>().Take(1).Select(tip => tip.Title + "｜" + tip.Description));
                }
                catch (Exception exception)
                {
                    text = "!! " + exception.Message;
                }

                Write(new { kind = "power", id = power.Id.Entry, amount = power.Amount, text });
            }
        }
    }

    private static string Describe(Creature enemy)
    {
        Tell(enemy);
        string powers = string.Join(",", enemy.Powers.Select(p => $"{p.Id.Entry.Replace("CRIMSON_SOLITAIRE_POWER_", "").Replace("_POWER", "")}:{p.DisplayAmount}"));
        return $"{enemy.Monster!.Id.Entry.Replace("CRIMSON_SOLITAIRE_MONSTER_", "")} {enemy.CurrentHp}/{enemy.MaxHp}b{enemy.Block} {enemy.Monster.NextMove.Id} [{powers}]";
    }

    private static int Incoming(CombatState state, Creature me) =>
        state.Enemies.Where(e => e.IsAlive).Sum(e => Threat(e, me));

    private static int Threat(Creature enemy, Creature me) =>
        enemy.Monster!.NextMove.Intents.OfType<AttackIntent>().Sum(intent => intent.GetTotalDamage([me], enemy));

    // 会算账的普通玩家：先开能力，能斩杀就斩杀，否则在挡住伤害和输出之间比价。
    private static async Task PlayTurn(Player player, int round)
    {
        HashSet<CardModel> refused = [];
        for (int played = 0; played < 40; played++)
        {
            if (!CombatManager.Instance.IsInProgress || player.PlayerCombatState?.Phase != PlayerTurnPhase.Play || player.PlayerCombatState.TurnNumber != round)
            {
                return;
            }

            CombatState state = CombatManager.Instance.DebugOnlyGetState()!;
            Creature me = player.Creature;
            Tell(me);
            int need = Math.Max(0, Incoming(state, me) - me.Block);
            (CardModel Card, Creature? Target, double Score)? best = null;
            foreach (CardModel card in PileType.Hand.GetPile(player).Cards.Where(card => !refused.Contains(card) && card.CanPlay()).ToList())
            {
                IEnumerable<Creature?> targets = card.TargetType == TargetType.AnyEnemy ? state.HittableEnemies : [null];
                foreach (Creature? target in targets)
                {
                    double score = Score(card, target, state, me, need);
                    if (score > 0 && (best == null || score > best.Value.Score))
                    {
                        best = (card, target, score);
                    }
                }
            }

            if (best == null)
            {
                return;
            }

            if (!best.Value.Card.TryManualPlay(best.Value.Target))
            {
                refused.Add(best.Value.Card);
                continue;
            }

            refused.Add(best.Value.Card);
            CardModel chosen = best.Value.Card;
            await Frames(2);
            await Until(() => !CombatManager.Instance.IsInProgress || (!RunManager.Instance.ActionExecutor.IsRunning && !PileType.Hand.GetPile(player).Cards.Contains(chosen)), 8);
            if (!_config.Fast)
            {
                await Wait(0.25);
            }
        }
    }

    // 按游戏自己的预览算：力量、虚弱、易伤、减伤、免疫都算在里面。
    private static double Shown(CardModel card, string name, Creature? target)
    {
        if (!card.DynamicVars.TryGetValue(name, out var value))
        {
            return 0;
        }

        card.UpdateDynamicVarPreview(CardPreviewMode.Normal, target, card.DynamicVars);
        return (double)value.PreviewValue;
    }

    private static double Value(CardModel card, string name) => card.DynamicVars.TryGetValue(name, out var value) ? (double)value.BaseValue : 0;

    private static double Score(CardModel card, Creature? target, CombatState state, Creature me, int need)
    {
        double cost = Math.Max(0.5, card.EnergyCost.GetWithModifiers(CostModifiers.All));
        // 有破冰的敌人在场时，敲碎冻结等于少挨一截打。
        if (card.Id.Entry.EndsWith("CARD_FROZEN"))
        {
            double boost = state.Enemies.Where(e => e.IsAlive).SelectMany(e => e.Powers).Where(p => p.Id.Entry.EndsWith("ICEBREAK_POWER")).Select(p => (double)p.Amount).DefaultIfEmpty(0).Max() / 100;
            return boost > 0 ? 2 + Incoming(state, me) * boost / (1 + boost) : 0;
        }

        double block = Math.Min(need, Shown(card, "Block", null));
        block += Value(card, "Summon") * 0.8;
        double hits = card.Id.Entry == "TWIN_STRIKE" ? 2 : Math.Max(1, Value(card, "Repeat"));
        string harm = new[] { "Damage", "OstyDamage", "CalculatedDamage" }.FirstOrDefault(card.DynamicVars.ContainsKey, "Damage");
        double total = 0;
        if (card.DynamicVars.ContainsKey(harm))
        {
            foreach (Creature enemy in target != null ? [target] : state.HittableEnemies.ToArray())
            {
                double dealt = Shown(card, harm, enemy) * hits;
                double pool = enemy.CurrentHp + enemy.Block;
                double worth = Math.Min(dealt, pool);

                // 能打断蓄力时，把省下的那半下也算进去。
                PowerModel? charge = enemy.Powers.FirstOrDefault(p => p.Id.Entry.EndsWith("CHARGE_POWER"));
                if (charge != null)
                {
                    worth *= 1.4;
                }

                total += worth * 0.7 + (dealt > 0 ? (1 - Math.Min(1, pool / 200)) * 0.5 : 0);
                if (dealt >= pool && dealt > 0)
                {
                    total += Math.Min(need, Threat(enemy, me)) + 4;
                }
            }
        }

        double score = block * 1.05 + total + Value(card, "Cards") * 1.5 + Value(card, "Energy") * 4;
        if (card.Type == CardType.Power)
        {
            score += state.Enemies.Sum(e => e.CurrentHp) > 40 ? 14 : 1;
        }

        if (target != null && Value(card, "VulnerablePower") > 0 && !target.Powers.Any(p => p.Id.Entry == "VULNERABLE_POWER"))
        {
            score += 5;
        }

        // 中毒、充能球、小刀这些没有直接数值的牌，也要舍得打。
        if (score <= 0 && _config.Character != "IRONCLAD" && (card.Type == CardType.Skill || card.Type == CardType.Attack))
        {
            score = 6;
        }

        return score / cost;
    }

    private static async Task Wait(double seconds) => await Tree.ToSignal(Tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static async Task Shot(string name)
    {
        CaptureResult result = await ViewportCapture.GrabAsync();
        if (result.Image != null)
        {
            result.Image.SaveJpg(Path.Combine(_config.Out, name + ".jpg"), 0.85f);
        }
    }
}
