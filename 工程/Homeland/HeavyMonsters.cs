using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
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

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class RatKing : SolitaireMonster
{
    public override string SceneName => "rat_king";

    public override int MinInitialHp => Tough(ByAct(162, 162, 216), ByAct(150, 150, 200));

    public override int MaxInitialHp => MinInitialHp;

    private int SingDamage => Deadly(BelowHalf ? 24 : 19, BelowHalf ? 22 : 17);

    private int PrisonDamage => Deadly(13, 12);

    private bool _crossedHalf;

    private MoveState? _prison;

    private MoveState? _veil;

    private MoveState? _veilFull;

    private MoveState? _veilLow;

    private MoveState? _veilFullLow;

    private bool BelowHalf => IsMutable && Creature.CurrentHp * 2 <= Creature.MaxHp;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<SandBarrierPower>(Creature, 1);
        await GainBlock(22);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
        if (_crossedHalf || target != Creature || !Creature.IsAlive || !BelowHalf)
        {
            return;
        }

        _crossedHalf = true;
        if (!IsPerformingMove && _veilLow != null && NextMove.Id == "VEIL_MOVE")
        {
            SetMoveImmediate(_veilLow, true);
            return;
        }

        if (!IsPerformingMove && _veilFullLow != null && NextMove.Id == "VEIL_FULL_MOVE")
        {
            SetMoveImmediate(_veilFullLow, true);
            return;
        }

        await RefreshIntent();
    }

    internal void NoteSlugDown()
    {
        if (IsPerformingMove)
        {
            return;
        }

        if (NextMove.Id == "VEIL_FULL_MOVE" && _veil != null)
        {
            SetMoveImmediate(_veil, true);
        }
        else if (NextMove.Id == "VEIL_FULL_LOW_MOVE" && _veilLow != null)
        {
            SetMoveImmediate(_veilLow, true);
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState sing = new("SING_MOVE", Sing, new SingleAttackIntent(() => SingDamage));
        MoveState prison = new("PRISON_MOVE", Prison, new SingleAttackIntent(PrisonDamage), new DebuffIntent(false));
        MoveState veil = VeilState("VEIL_MOVE", new SummonIntent(), new DefendIntent());
        MoveState veilFull = VeilState("VEIL_FULL_MOVE", new DefendIntent());
        MoveState veilLow = VeilState("VEIL_LOW_MOVE", new SummonIntent(), new DefendIntent(), new BuffIntent());
        MoveState veilFullLow = VeilState("VEIL_FULL_LOW_MOVE", new DefendIntent(), new BuffIntent());
        sing.FollowUpState = prison;
        prison.FollowUpState = veil;
        veil.FollowUpState = sing;
        veilFull.FollowUpState = sing;
        veilLow.FollowUpState = sing;
        veilFullLow.FollowUpState = sing;
        _prison = prison;
        _veil = veil;
        _veilFull = veilFull;
        _veilLow = veilLow;
        _veilFullLow = veilFullLow;
        return Chain(sing, prison, veil, veilFull, veilLow, veilFullLow);
    }

    private MoveState VeilState(string id, params AbstractIntent[] intents)
    {
        return new MoveState(id, Veil, intents)
        {
            MustPerformOnceBeforeTransitioning = true
        };
    }

    private Task Sing(IReadOnlyList<Creature> targets) =>
        Strike(SingDamage, animation: "Skill1", sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");

    private async Task Prison(IReadOnlyList<Creature> targets)
    {
        await Strike(PrisonDamage, animation: "Skill2", sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 2);
            await ApplyPower<VulnerablePower>(foe, 1);
        }

        PointVeil();
    }

    private void PointVeil()
    {
        if (_prison == null || _veil == null || _veilFull == null || _veilLow == null || _veilFullLow == null || CombatState == null)
        {
            return;
        }

        int living = CombatState.GetTeammatesOf(Creature).Count(creature => creature.IsAlive && creature.Monster is Bombtail);
        bool full = living >= 2;
        _prison.FollowUpState = BelowHalf
            ? (full ? _veilFullLow : _veilLow)
            : (full ? _veilFull : _veil);
    }

    private async Task Veil(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(BelowHalf ? 10 : 16);
        if (BelowHalf)
        {
            await ApplyStrength(2);
        }

        await SummonSand();
    }

    private async Task SummonSand()
    {
        if (!CanSummon)
        {
            return;
        }

        int living = CombatState.GetTeammatesOf(Creature).Count(creature => creature.IsAlive && creature.Monster is Bombtail);
        if (living >= 2)
        {
            return;
        }

        MonsterModel monster = ModelDb.Monster<Bombtail>().ToMutable();
        Creature summoned = CombatState.CreateCreature(monster, CombatSide.Enemy, null);
        await CreatureCmd.Add(summoned);
        summoned.PrepareForNextTurn(CombatState.Players.Select(player => player.Creature), true);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AddClip(animator, idle, "Skill1", "Skill_1");
        AddClip(animator, idle, "Skill2", "Skill_2");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class Jesselton : SolitaireMonster
{
    private bool _killer;

    private MoveState? _boltMove;

    private MoveState? _coatMove;

    private MoveState? _cutMove;

    private MoveState? _lungeMove;

    public override string SceneName => "jesselton";

    public override int MinInitialHp => Tough(265, 245);

    public override int MaxInitialHp => MinInitialHp;

    private int BoltDamage => Deadly(25, 23);

    private int LungeDamage => Deadly(24, 22);

    private int FlurryDamage => Deadly(10, 9);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<WardenCoatPower>(Creature, 1);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
        if (target == Creature && Creature.IsAlive && Creature.CurrentHp > 0)
        {
            await EnsureForm();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bolt = new("BOLT_MOVE", Bolt, new SingleAttackIntent(BoltDamage), new DebuffIntent(false));
        MoveState coat = new("COAT_MOVE", Coat, new DefendIntent());
        MoveState cut = new("CUT_MOVE", Cut, new SingleAttackIntent(BoltDamage));
        // 杀手形态：突进挡不住，连刺可以挡，然后收刀喘口气。
        MoveState lunge = new("LUNGE_MOVE", targets => Pierce(targets, LungeDamage, animation: "Lunge", sfx: "e_imp_sword_h"), new SingleAttackIntent(LungeDamage))
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState flurry = new("FLURRY_MOVE", _ => Strike(FlurryDamage, 3, "Kill", sfx: "e_imp_sword_h", effect: "common_hit_01"), new MultiAttackIntent(FlurryDamage, 3));
        MoveState sheathe = new("SHEATHE_MOVE", Sheathe, new DefendIntent(), new BuffIntent());
        lunge.FollowUpState = flurry;
        flurry.FollowUpState = sheathe;
        sheathe.FollowUpState = lunge;
        _lungeMove = lunge;
        bolt.FollowUpState = coat;
        coat.FollowUpState = cut;
        cut.FollowUpState = bolt;
        _boltMove = bolt;
        _coatMove = coat;
        _cutMove = cut;
        return Chain(bolt, coat, cut, lunge, flurry, sheathe);
    }

    private async Task EnsureForm()
    {
        if (_killer || Creature.CurrentHp * 2 > Creature.MaxHp)
        {
            return;
        }

        _killer = true;
        PlayCast();
        WardenCoatPower? coat = Creature.GetPower<WardenCoatPower>();
        if (coat != null)
        {
            await PowerCmd.Remove(coat);
        }

        await CreatureCmd.Heal(Creature, 30, true);
        await ApplyStrength(3);
        await ApplyPower<KillerEdgePower>(Creature, 1);
        if (_boltMove != null && _coatMove != null && _cutMove != null && _lungeMove != null)
        {
            _boltMove.FollowUpState = _lungeMove;
            _coatMove.FollowUpState = _lungeMove;
            _cutMove.FollowUpState = _lungeMove;
            if (!IsPerformingMove)
            {
                SetMoveImmediate(_lungeMove, true);
            }
        }

        foreach (Creature ally in OtherAllies().Where(creature => creature.Monster is ShackledPrisoner or ArcherPrisoner))
        {
            ShackledPower? shackles = ally.GetPower<ShackledPower>();
            if (shackles != null)
            {
                await PowerCmd.Remove(shackles);
            }

            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, 2, Creature, null, false);
        }

        await CreatureCmd.TriggerAnim(Creature, "Phase", 0.4f);
    }

    private async Task Bolt(IReadOnlyList<Creature> targets)
    {
        await Strike(BoltDamage, sfx: "e_imp_magic_m", flightEffect: "common_magic_trail_01_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 2);
        }
    }

    private async Task Coat(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await CreatureCmd.TriggerAnim(Creature, "Ready", 0.5f);
        await GainBlock(12);
    }

    private Task Cut(IReadOnlyList<Creature> targets) =>
        Strike(BoltDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");

    private async Task Sheathe(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(14);
        await ApplyStrength(2);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("C1_Idle", true);
        AnimState killer = new("C2_Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", killer, () => _killer);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("C1_Attack", false) { NextState = idle });
        AddClip(animator, idle, "Ready", "C1_Skill");
        AddClip(animator, killer, "Phase", "C1_Die");
        AddClip(animator, killer, "Kill", "C2_Attack");
        AddClip(animator, killer, "Lunge", "C2_Skill");
        animator.AddAnyState("Dead", new AnimState("C2_Die", false));
        return animator;
    }
}
