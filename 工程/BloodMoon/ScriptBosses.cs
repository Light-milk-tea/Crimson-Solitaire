using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.BloodMoon.Monsters;

public sealed class Mouthpiece : SolitaireMonster
{
    private const int AssistantChip = 30;

    private MoveState? _callSummon;

    private MoveState? _callHold;

    private MoveState? _lash;

    public override string SceneName => "mouthpiece";

    public override int MinInitialHp => Tough(230, 210);

    public override int MaxInitialHp => MinInitialHp;

    private int CutDamage => Deadly(10, 9);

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
        MoveState hold = new("CALL_HOLD_MOVE", Call, new DefendIntent());
        MoveState cut = new("CUT_MOVE", _ => Strike(CutDamage, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m"), new SingleAttackIntent(CutDamage));
        MoveState lash = new("LASH_MOVE", Lash, new SingleAttackIntent(CutDamage + 3), new DebuffIntent(false));
        call.FollowUpState = cut;
        hold.FollowUpState = cut;
        cut.FollowUpState = lash;
        lash.FollowUpState = hold;
        _callSummon = call;
        _callHold = hold;
        _lash = lash;
        return Chain(cut, lash, call, hold);
    }

    private int LivingAssistants =>
        CombatState?.GetTeammatesOf(Creature).Count(creature => creature.IsAlive && creature.Monster is Announcer) ?? 0;

    private void PointNextCall()
    {
        if (_lash == null || _callSummon == null || _callHold == null)
        {
            return;
        }

        _lash.FollowUpState = LivingAssistants < 2 ? _callSummon : _callHold;
    }

    private async Task Lash(IReadOnlyList<Creature> targets)
    {
        await Strike(CutDamage + 3, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }

        PointNextCall();
    }

    private async Task Call(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Skill", 0.4f);
        await GainBlock(12);
        await TopUpAssistants();
    }

    private async Task TopUpAssistants()
    {
        if (CombatState == null)
        {
            return;
        }

        int living = CombatState.GetTeammatesOf(Creature).Count(creature => creature.IsAlive && creature.Monster is Announcer);
        for (int i = living; i < 2; i++)
        {
            MonsterModel monster = ModelDb.Monster<Announcer>().ToMutable();
            if (monster is Announcer announcer)
            {
                announcer.OpeningOffset = i;
            }

            Creature summoned = CombatState.CreateCreature(monster, CombatSide.Enemy, null);
            await CreatureCmd.Add(summoned);
            summoned.PrepareForNextTurn(CombatState.Players.Select(player => player.Creature), true);
        }
    }

    internal async Task ChipFromAssistant(Creature assistant)
    {
        if (!IsMutable || Creature.IsDead)
        {
            return;
        }

        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), [Creature], AssistantChip, ValueProp.Move | ValueProp.Unblockable, assistant);
        if (!IsPerformingMove && _callSummon != null && NextMove.Id == "CALL_HOLD_MOVE")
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
        await ApplyPower<SpotlightPower>(Creature, 1);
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
        await GainBlock(8);
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented && CombatState != null)
        {
            Creature? host = CombatState.GetTeammatesOf(Creature).FirstOrDefault(ally => ally.IsAlive && ally.Monster is Mouthpiece);
            if (host?.Monster is Mouthpiece mouthpiece)
            {
                await mouthpiece.ChipFromAssistant(Creature);
            }
        }

        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
    }
}

public sealed class Playwright : SolitaireMonster
{
    private bool _enraged;

    private MoveState? _line;

    private MoveState? _page;

    private MoveState? _margin;

    private MoveState? _quill;

    public override string SceneName => "playwright";

    public override int MinInitialHp => Tough(252, 230);

    public override int MaxInitialHp => MinInitialHp;

    private int LineDamage => Deadly(12, 10);

    private int PageDamage => Deadly(15, 13);

    private int QuillDamage => Deadly(7, 6);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState line = new("LINE_MOVE", Line, new SingleAttackIntent(LineDamage), new DebuffIntent(false));
        MoveState page = new("PAGE_MOVE", Page, new SingleAttackIntent(PageDamage), new DebuffIntent(false));
        MoveState margin = new("MARGIN_MOVE", Margin, new DefendIntent());
        MoveState quill = new("QUILL_MOVE", Quill, new MultiAttackIntent(QuillDamage, 3));
        MoveState revise = new("REVISE_MOVE", Revise, new SingleAttackIntent(PageDamage), new DebuffIntent(false));
        line.FollowUpState = page;
        page.FollowUpState = margin;
        margin.FollowUpState = line;
        quill.FollowUpState = revise;
        revise.FollowUpState = quill;
        _line = line;
        _page = page;
        _margin = margin;
        _quill = quill;
        return Chain(line, page, margin, quill, revise);
    }

    private async Task EnrageIfNeeded()
    {
        if (_enraged || Creature.CurrentHp * 2 > Creature.MaxHp || _quill == null)
        {
            return;
        }

        _enraged = true;
        PlayCast();
        if (_line != null)
        {
            _line.FollowUpState = _quill;
        }

        if (_page != null)
        {
            _page.FollowUpState = _quill;
        }

        if (_margin != null)
        {
            _margin.FollowUpState = _quill;
        }

        await ApplyStrength(2);
    }

    private async Task Line(IReadOnlyList<Creature> targets)
    {
        await Strike(LineDamage, animation: "Skill1", sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<InkPower>(foe, 1);
        }

        await EnrageIfNeeded();
    }

    private async Task Page(IReadOnlyList<Creature> targets)
    {
        await Strike(PageDamage, animation: "Skill2", sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<InkPower>(foe, 2);
        }

        await EnrageIfNeeded();
    }

    private async Task Margin(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(14);
        await EnrageIfNeeded();
    }

    private async Task Quill(IReadOnlyList<Creature> targets)
    {
        await Strike(QuillDamage, 3, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
    }

    private async Task Revise(IReadOnlyList<Creature> targets)
    {
        await Strike(PageDamage, animation: "Skill1", sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<InkPower>(foe, 2);
        }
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
