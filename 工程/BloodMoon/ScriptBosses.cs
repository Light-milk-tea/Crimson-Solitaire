using MegaCrit.Sts2.Core.Entities.Powers;
using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.BloodMoon.Monsters;

// 剧团喉舌：有助手替它念台词时很难打动。打倒助手会反噬它自己，还能换来一两个回合的空当。
public sealed class Mouthpiece : SolitaireMonster
{
    private const int Backlash = 25;

    private const int MaxAssistants = 2;

    private MoveState? _callSummon;

    private MoveState? _callHold;

    private MoveState? _recite;

    private MoveState? _cut;

    private MoveState? _lash;

    private MoveState? _tear;

    private bool _torn;

    public override string SceneName => "mouthpiece";

    public override int MinInitialHp => Tough(480, 450) + Dread(40);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(41, 32);

    private int LashDamage => Deadly(35, 28);

    private int ReciteDamage => Deadly(16, 13);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ScriptWardPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState call = new("CALL_MOVE", Call, new SummonIntent(), new DefendIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState hold = new("CALL_HOLD_MOVE", Call, new DefendIntent(), new BuffIntent());
        MoveState cut = new("CUT_MOVE", _ => Strike(CutDamage, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m"), new SingleAttackIntent(CutDamage));
        MoveState lash = new("LASH_MOVE", Lash, new SingleAttackIntent(LashDamage), new DebuffIntent(false));
        MoveState recite = new("RECITE_MOVE", Recite, new MultiAttackIntent(ReciteDamage, 3));
        call.FollowUpState = cut;
        hold.FollowUpState = cut;
        cut.FollowUpState = lash;
        lash.FollowUpState = recite;
        recite.FollowUpState = hold;
        // 半血后撕掉剧本：助手退场，减伤没了，他自己上，不再停下来报幕。
        MoveState tear = new("TEAR_MOVE", Tear, new DefendIntent(), new BuffIntent());
        tear.FollowUpState = cut;
        _cut = cut;
        _lash = lash;
        _tear = tear;
        _callSummon = call;
        _callHold = hold;
        _recite = recite;
        return Chain(cut, lash, recite, call, hold, tear);
    }

    private async Task Tear(IReadOnlyList<Creature> targets)
    {
        _torn = true;
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Skill", 0.4f);
        foreach (Creature assistant in OtherAllies().Where(creature => creature.Monster is Announcer))
        {
            await CreatureCmd.Kill(assistant);
        }

        if (Creature.GetPower<ScriptWardPower>() is { } script)
        {
            await PowerCmd.Remove(script);
        }

        await GainBlock(20);
        await ApplyStrength(2);
    }

    private int LivingAssistants =>
        CombatState?.GetTeammatesOf(Creature).Count(creature => creature.IsAlive && creature.Monster is Announcer) ?? 0;

    private async Task Lash(IReadOnlyList<Creature> targets)
    {
        await Strike(LashDamage, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }

        if (_lash != null)
        {
            _lash.FollowUpState = Wounded && !_torn ? _tear : _recite;
        }
    }

    private async Task Recite(IReadOnlyList<Creature> targets)
    {
        await Strike(ReciteDamage, 3, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        if (_recite != null)
        {
            _recite.FollowUpState = _torn ? _cut
                : Wounded ? _tear
                : LivingAssistants < MaxAssistants ? _callSummon : _callHold;
        }
    }

    // 缺助手就补一名；人齐就鼓劲。
    private async Task Call(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Skill", 0.4f);
        await GainBlock(14);
        if (!CanSummon || LivingAssistants >= MaxAssistants)
        {
            await ApplyStrength(2);
            return;
        }

        MonsterModel monster = ModelDb.Monster<Announcer>().ToMutable();
        if (monster is Announcer announcer)
        {
            announcer.OpeningOffset = LivingAssistants;
        }

        Creature summoned = CombatState.CreateCreature(monster, CombatSide.Enemy, null);
        await CreatureCmd.Add(summoned);
        summoned.PrepareForNextTurn(CombatState.Players.Select(player => player.Creature), true);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (wasRemovalPrevented || creature.Monster is not Announcer || Creature.IsDead || _torn)
        {
            return;
        }

        // 来源已经死亡的伤害会被游戏吞掉，所以不写来源；Unpowered 让剧本也挡不住。
        await CreatureCmd.Damage(choiceContext, Creature, Backlash, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        if (Creature.IsAlive && !IsPerformingMove && _callSummon != null && NextMove.Id == "CALL_HOLD_MOVE")
        {
            SetMoveImmediate(_callSummon, true);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        CreatureAnimator animator = Clips(controller, "Idle", "Attack", "Die");
        AddClip(animator, new AnimState("Idle", true), "Skill", "Skill");
        return animator;
    }
}

public sealed class Announcer : SolitaireMonster
{
    public override string SceneName => "announcer";

    public override int MinInitialHp => Tough(36, 32);

    public override int MaxInitialHp => MinInitialHp;

    private int ProdDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<SpotlightPower>(Creature, 3);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState prod = new("PROD_MOVE", _ => Strike(ProdDamage, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m"), new SingleAttackIntent(ProdDamage));
        MoveState hush = new("HUSH_MOVE", Hush, new DefendIntent(), new DebuffIntent(false));
        prod.FollowUpState = hush;
        hush.FollowUpState = prod;
        return Chain(prod, hush);
    }

    private async Task Hush(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(6);
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<FrailPower>(foe, 1);
        }
    }

    // 它本来是舞台装置，骨骼里没有攻击动作，催场时就是重新启动一遍。
    public override CreatureAnimator GenerateAnimator(MegaSprite controller) => Clips(controller, "Idle", "Start", "Die");
}

// 剧作家：你在他的剧本里。台词限死你每回合出几张牌，删稿逼你先打哪几张，墨迹扣你的抽牌。
// 半血后另起一章，台词更短，不再停笔。
public sealed class Playwright : SolitaireMonster
{
    private const int LinesFirst = 6;

    private const int LinesLater = 5;

    private bool _rewritten;

    private MoveState[] _acts = [];

    private MoveState? _chapter;

    public override string SceneName => "playwright";

    public override int MinInitialHp => Tough(740, 680) + Dread(50);

    public override int MaxInitialHp => MinInitialHp;

    private int LineDamage => Deadly(27, 24);

    private int PageDamage => Deadly(11, 10);

    private int ClimaxDamage => Deadly(48, 42);

    private int QuillDamage => Deadly(11, 10);

    private int ReviseDamage => Deadly(32, 28);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await SetLines(LinesFirst);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState line = new("LINE_MOVE", Line, new SingleAttackIntent(LineDamage), new DebuffIntent(false));
        MoveState margin = new("MARGIN_MOVE", Margin, new DefendIntent(), new DebuffIntent(true), new StatusIntent(1));
        MoveState page = new("PAGE_MOVE", Page, new MultiAttackIntent(PageDamage, 3), new DebuffIntent(false));
        MoveState climax = new("CLIMAX_MOVE", Climax, new SingleAttackIntent(ClimaxDamage));
        MoveState chapter = new("NEW_CHAPTER_MOVE", NewChapter, new DefendIntent(), new BuffIntent(), new StatusIntent(2))
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState quill = new("QUILL_MOVE", Quill, new MultiAttackIntent(QuillDamage, 4));
        MoveState revise = new("REVISE_MOVE", Revise, new SingleAttackIntent(ReviseDamage), new DebuffIntent(true), new StatusIntent(1));
        MoveState finale = new("FINALE_MOVE", Climax, new SingleAttackIntent(ClimaxDamage));
        line.FollowUpState = margin;
        margin.FollowUpState = page;
        page.FollowUpState = climax;
        climax.FollowUpState = line;
        chapter.FollowUpState = quill;
        quill.FollowUpState = revise;
        revise.FollowUpState = finale;
        finale.FollowUpState = quill;
        _acts = [line, margin, page, climax];
        _chapter = chapter;
        return Chain(line, margin, page, climax, chapter, quill, revise, finale);
    }

    private void TurnPageIfWounded()
    {
        if (_rewritten || !Wounded || _chapter == null)
        {
            return;
        }

        foreach (MoveState act in _acts)
        {
            act.FollowUpState = _chapter;
        }
    }

    private async Task SetLines(int count)
    {
        foreach (Creature reader in Readers())
        {
            SetLinesPower? lines = reader.GetPower<SetLinesPower>();
            if (lines == null)
            {
                await ApplyPower<SetLinesPower>(reader, count);
            }
            else if (lines.Amount != count)
            {
                await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), lines, count - lines.Amount, Creature, null, false);
            }
        }
    }

    private List<Creature> Readers() => CombatState.PlayerCreatures.Where(creature => creature.IsAlive && creature.IsPlayer).ToList();

    private async Task Redline(int count)
    {
        foreach (Creature reader in Readers())
        {
            await ApplyPower<RedlinePower>(reader, count);
        }
    }

    private async Task Line(IReadOnlyList<Creature> targets)
    {
        await Splash(targets, LineDamage, 1, "Skill1", 1);
        TurnPageIfWounded();
    }

    private async Task Margin(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(20);
        await ApplyStrength(1);
        await Redline(2);
        await Scrap(targets, 1);
        TurnPageIfWounded();
    }

    private async Task Page(IReadOnlyList<Creature> targets)
    {
        await Splash(targets, PageDamage, 3, "Attack", 2);
        TurnPageIfWounded();
    }

    private async Task Climax(IReadOnlyList<Creature> targets)
    {
        await Strike(ClimaxDamage, animation: "Skill2", sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        TurnPageIfWounded();
    }

    // 另起一章：停一拍不打人，身上的负面效果一笔勾销。
    private async Task NewChapter(IReadOnlyList<Creature> targets)
    {
        _rewritten = true;
        PlayCast();
        foreach (PowerModel power in Creature.Powers.Where(power => power.Type == PowerType.Debuff).ToList())
        {
            await PowerCmd.Remove(power);
        }

        await GainBlock(35);
        await ApplyStrength(3);
        await SetLines(LinesLater);
        await Scrap(targets, 2);
    }

    // 挡住了就溅不上墨。
    private async Task Splash(IReadOnlyList<Creature> targets, int damage, int hits, string animation, int ink)
    {
        Dictionary<Creature, int> before = targets.ToDictionary(foe => foe, foe => foe.CurrentHp);
        await Strike(damage, hits, animation, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(foe => foe.IsAlive && foe.CurrentHp < before[foe]))
        {
            await ApplyPower<InkPower>(foe, ink);
        }
    }

    // 写坏的稿子扔给你：占手牌，也能拿来擦墨。
    private async Task Scrap(IReadOnlyList<Creature> targets, int count)
    {
        List<Creature> readers = targets.Where(foe => foe.IsAlive).ToList();
        if (!CanSummon || readers.Count == 0)
        {
            return;
        }

        await CardPileCmd.AddToCombatAndPreview<ScrappedDraft>(readers, PileType.Draw, count, null, CardPilePosition.Random);
    }

    private async Task Quill(IReadOnlyList<Creature> targets)
    {
        await Strike(QuillDamage, 4, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
    }

    private async Task Revise(IReadOnlyList<Creature> targets)
    {
        await Splash(targets, ReviseDamage, 1, "Skill1", 2);
        await Redline(2);
        await Scrap(targets, 1);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AddClip(animator, idle, "Skill1", "Skill1");
        AddClip(animator, idle, "Skill2", "Skill2");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
