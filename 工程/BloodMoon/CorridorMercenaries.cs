using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.BloodMoon.Monsters;

// 血月长廊的雇佣兵。都是傀影原作第五层出现过的敌人，机制照原作的描述改写。

public sealed class SarkazGreatsword : SolitaireMonster
{
    public override string SceneName => "sarkaz_greatsword";

    public override int MinInitialHp => Tough(204, 190);

    public override int MaxInitialHp => MinInitialHp;

    private int SweepDamage => Deadly(13, 12);

    private int CleaveDamage => Deadly(31, 28);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<UnyieldingPower>(Creature, Tough(28, 25));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState sweep = new("SWEEP_MOVE", _ => Strike(SweepDamage, 2, "FollowUp", 0.5f, "e_imp_sword_h", "common_hit_01"), new MultiAttackIntent(SweepDamage, 2));
        MoveState heft = new("HEFT_MOVE", Heft, new DefendIntent(), new BuffIntent());
        MoveState cleave = new("CLEAVE_MOVE", _ => Strike(CleaveDamage, 1, "Attack", 0.9f, "e_imp_sword_h", "common_hit_01"), new SingleAttackIntent(CleaveDamage));
        sweep.FollowUpState = heft;
        heft.FollowUpState = cleave;
        cleave.FollowUpState = sweep;
        return Chain(sweep, heft, cleave);
    }

    private async Task Heft(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(14);
        await ApplyStrength(2);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AddClip(animator, idle, "FollowUp", "Attack_NoPre");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

// 开场待命。失去生命，或者等满回合，才会进入临战。
public abstract class DormantSarkaz : SolitaireMonster
{
    private const int Patience = 3;

    private const int GrudgePerTurn = 2;

    private MoveState? _wait;

    private MoveState? _first;

    protected bool Awake { get; private set; }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<DormantPower>(Creature, Patience);
    }

    protected MonsterMoveStateMachine WaitThen(MoveState first, params MonsterState[] rest)
    {
        MoveState wait = new("WAIT_MOVE", Wait, new SleepIntent(), new BuffIntent());
        wait.FollowUpState = wait;
        _wait = wait;
        _first = first;
        return Chain(wait, [first, .. rest]);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
        if (Awake || target != Creature || !Creature.IsAlive || result.UnblockedDamage <= 0)
        {
            return;
        }

        await WakeUp();
        if (!IsPerformingMove && _first != null && NextMove.Id == "WAIT_MOVE")
        {
            SetMoveImmediate(_first, true);
        }
    }

    private async Task Wait(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyStrength(GrudgePerTurn);
        DormantPower? dormant = Creature.GetPower<DormantPower>();
        if (dormant != null && dormant.Amount > 1)
        {
            await PowerCmd.Decrement(dormant);
            return;
        }

        await WakeUp();
    }

    private async Task WakeUp()
    {
        if (Awake)
        {
            return;
        }

        Awake = true;
        if (_wait != null && _first != null)
        {
            _wait.FollowUpState = _first;
        }

        DormantPower? dormant = Creature.GetPower<DormantPower>();
        if (dormant != null)
        {
            await PowerCmd.Remove(dormant);
        }

        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Wake", 0.3f);
    }
}

public sealed class SarkazGrudge : DormantSarkaz
{
    public override string SceneName => "sarkaz_grudge";

    public override int MinInitialHp => Tough(98, 92);

    public override int MaxInitialHp => MinInitialHp;

    private int BoltDamage => Deadly(9, 8);

    private int CurseDamage => Deadly(11, 10);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bolt = new("BOLT_MOVE", _ => Strike(BoltDamage, 2, "Attack", 0.83f, "e_imp_magic_m", "common_magic_hit_01_m", "dbskar_attack_01_start"), new MultiAttackIntent(BoltDamage, 2));
        MoveState curse = new("CURSE_MOVE", Curse, new SingleAttackIntent(CurseDamage), new DebuffIntent(false));
        bolt.FollowUpState = curse;
        curse.FollowUpState = bolt;
        return WaitThen(bolt, curse);
    }

    private async Task Curse(IReadOnlyList<Creature> targets)
    {
        await Strike(CurseDamage, 1, "Attack", 0.83f, "e_imp_magic_m", "common_magic_hit_01_m", "dbskar_attack_01_start");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<FrailPower>(foe, 2);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        AnimState ready = new("Skill_Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", ready, () => Awake);
        animator.AddAnyState("Idle", idle);
        AddClip(animator, ready, "Wake", "Skill_Begin");
        AddClip(animator, ready, "Attack", "Skill_Attack");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class SarkazHexblade : DormantSarkaz
{
    public override string SceneName => "sarkaz_hexblade";

    public override int MinInitialHp => Tough(104, 96);

    public override int MaxInitialHp => MinInitialHp;

    protected override float AttackHitDelay => 0.63f;

    private int SlashDamage => Deadly(16, 15);

    private int RuneDamage => Deadly(10, 9);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_h", effect: "common_magic_hit_01_m"), new SingleAttackIntent(SlashDamage));
        MoveState ward = new("WARD_MOVE", Ward, new DefendIntent());
        MoveState rune = new("RUNE_MOVE", Rune, new SingleAttackIntent(RuneDamage), new DebuffIntent(false));
        slash.FollowUpState = ward;
        ward.FollowUpState = rune;
        rune.FollowUpState = slash;
        return WaitThen(slash, ward, rune);
    }

    private async Task Ward(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(12);
        await GiveBlock(OtherAllies(), 6);
    }

    private async Task Rune(IReadOnlyList<Creature> targets)
    {
        await Strike(RuneDamage, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        CreatureAnimator animator = Clips(controller, "Idle", "Attack", "Die");
        return animator;
    }
}

public sealed class SarkazLancer : SolitaireMonster
{
    private const int SprintGain = 12;

    public override string SceneName => "sarkaz_lancer";

    public override int MinInitialHp => Tough(190, 176);

    public override int MaxInitialHp => MinInitialHp;

    protected override float AttackHitDelay => 0.15f;

    private int ImpaleDamage => Deadly(18, 16);

    private int ThrustDamage => Deadly(11, 10);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState thrust = new("THRUST_MOVE", _ => Strike(ThrustDamage, 2, sfx: "e_imp_sword_n", effect: "common_hit_01"), new MultiAttackIntent(ThrustDamage, 2));
        MoveState sprint = new("SPRINT_MOVE", Sprint, new DefendIntent(), new BuffIntent());
        MoveState impale = new("IMPALE_MOVE", Impale, new SingleAttackIntent(ImpaleDamage));
        thrust.FollowUpState = sprint;
        sprint.FollowUpState = impale;
        impale.FollowUpState = thrust;
        return Chain(thrust, sprint, impale);
    }

    private async Task Sprint(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
        await ApplyPower<MomentumPower>(Creature, SprintGain);
    }

    private async Task Impale(IReadOnlyList<Creature> targets)
    {
        await Strike(ImpaleDamage, sfx: "e_imp_sword_h", effect: "common_hit_01");
        MomentumPower? momentum = Creature.GetPower<MomentumPower>();
        if (momentum != null)
        {
            await PowerCmd.Remove(momentum);
        }
    }
}

public sealed class Avenger : SolitaireMonster
{
    private bool _crossedHalf;

    public override string SceneName => "avenger";

    public override int MinInitialHp => Tough(94, 88);

    public override int MaxInitialHp => MinInitialHp;

    protected override float AttackHitDelay => 0.67f;

    private int SlashDamage => Deadly(15, 14);

    private int TwinDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RevengePower>(Creature, 1);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
        if (_crossedHalf || target != Creature || !Creature.IsAlive || !RevengePower.Burning(Creature))
        {
            return;
        }

        _crossedHalf = true;
        await RefreshIntent();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_katar_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState stance = new("STANCE_MOVE", Stance, new DefendIntent());
        MoveState twin = new("TWIN_MOVE", _ => Strike(TwinDamage, 2, sfx: "e_imp_katar_n", effect: "common_hit_01"), new MultiAttackIntent(TwinDamage, 2));
        slash.FollowUpState = stance;
        stance.FollowUpState = twin;
        twin.FollowUpState = slash;
        return Chain(slash, stance, twin);
    }

    private async Task Stance(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(9);
    }
}

public sealed class SarkazCenturion : SolitaireMonster
{
    public override string SceneName => "sarkaz_centurion";

    public override int MinInitialHp => Tough(110, 102);

    public override int MaxInitialHp => MinInitialHp;

    private int CleaveDamage => Deadly(9, 8);

    private int ChopDamage => Deadly(15, 14);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState order = new("ORDER_MOVE", Order, new DefendIntent(), new BuffIntent());
        MoveState cleave = new("CLEAVE_MOVE", _ => Strike(CleaveDamage, 2, "Attack", 1.13f, "e_imp_sword_h", "common_hit_01"), new MultiAttackIntent(CleaveDamage, 2));
        MoveState chop = new("CHOP_MOVE", _ => Strike(ChopDamage, 1, "Attack", 1.13f, "e_imp_sword_h", "common_hit_01"), new SingleAttackIntent(ChopDamage));
        order.FollowUpState = cleave;
        cleave.FollowUpState = chop;
        chop.FollowUpState = order;
        return Chain(order, cleave, chop);
    }

    private async Task Order(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
        await ApplyStrength(2);
        foreach (Creature ally in OtherAllies())
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, 2, Creature, null, false);
        }

        await RefreshAllyIntents();
    }
}

public sealed class UnyieldingPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/unyielding_power.png",
        "res://CrimsonSolitaire/images/powers/unyielding_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || Owner.CurrentHp * 2 > Owner.MaxHp)
        {
            return;
        }

        Flash();
        int block = Amount;
        Creature owner = Owner;
        await PowerCmd.Remove(this);
        await CreatureCmd.GainBlock(owner, block, ValueProp.Move, null);
    }
}

public sealed class DormantPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/dormant_power.png",
        "res://CrimsonSolitaire/images/powers/dormant_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class MomentumPower : ModPowerTemplate
{
    private const int LostPerHit = 2;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/momentum_power.png",
        "res://CrimsonSolitaire/images/powers/momentum_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack())
        {
            return 0m;
        }

        return Amount;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || result.UnblockedDamage <= 0 || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        Flash();
        SolitaireMonster? runner = Owner.Monster as SolitaireMonster;
        if (Amount <= LostPerHit)
        {
            await PowerCmd.Remove(this);
        }
        else
        {
            await PowerCmd.ModifyAmount(choiceContext, this, -LostPerHit, Owner, null, false);
        }

        if (runner != null)
        {
            await runner.RefreshIntent();
        }
    }
}

public sealed class RevengePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/revenge_power.png",
        "res://CrimsonSolitaire/images/powers/revenge_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    internal static bool Burning(Creature creature) => creature.CurrentHp * 2 <= creature.MaxHp;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack() || !Burning(Owner))
        {
            return 1m;
        }

        return 1.5m;
    }
}

// 萨卡兹哨兵：第一次挨打就拉警报，全场一起变强。一口气打倒它，警报就响不起来。
public sealed class SarkazSentry : SolitaireMonster
{
    private bool Alerted => IsMutable && Creature.GetPower<AlarmPower>() == null;

    public override string SceneName => "sarkaz_sentry";

    public override int MinInitialHp => Tough(58, 54);

    public override int MaxInitialHp => MinInitialHp;

    protected override float AttackHitDelay => 0.4f;

    private int StabDamage => Deadly(12, 11);

    private int FlurryDamage => Deadly(6, 5);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<AlarmPower>(Creature, 2);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState stab = new("STAB_MOVE", _ => Strike(StabDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(StabDamage));
        MoveState patrol = new("PATROL_MOVE", Patrol, new DefendIntent());
        MoveState flurry = new("FLURRY_MOVE", _ => Strike(FlurryDamage, 2, sfx: "e_imp_sword_n", effect: "common_hit_01"), new MultiAttackIntent(FlurryDamage, 2));
        stab.FollowUpState = patrol;
        patrol.FollowUpState = flurry;
        flurry.FollowUpState = stab;
        return Chain(stab, patrol, flurry);
    }

    private async Task Patrol(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
        await GiveBlock(OtherAllies(), 8);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState calm = new("Idle", true);
        AnimState ready = new("Skill_Idle", true);
        AnimState attack = new("Skill_Begin", false) { NextState = calm };
        attack.AddNextState(ready, () => Alerted);
        CreatureAnimator animator = new(calm, controller);
        animator.AddAnyState("Idle", ready, () => Alerted);
        animator.AddAnyState("Idle", calm);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class AlarmPower : ModPowerTemplate
{
    private const int Cover = 6;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/alarm_power.png",
        "res://CrimsonSolitaire/images/powers/alarm_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || result.UnblockedDamage <= 0)
        {
            return;
        }

        int strength = Amount;
        Flash();
        await PowerCmd.Remove(this);
        await CreatureCmd.TriggerAnim(target, "Idle", 0f);
        foreach (Creature ally in target.CombatState!.GetTeammatesOf(target).Where(creature => creature.IsAlive).ToList())
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, ally, strength, target, null, false);
            await CreatureCmd.GainBlock(ally, Cover, ValueProp.Unpowered, null);
        }
    }
}
