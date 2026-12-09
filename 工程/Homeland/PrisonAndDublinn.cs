using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Homeland.Monsters;

// 第二幕的囚犯和深池部队。都是傀影原作第三、四层出现过的敌人，机制照原作的描述改写。

public sealed class DublinnHound : SolitaireMonster
{
    public override string SceneName => "dublinn_hound";

    public override int MinInitialHp => Tough(43, 40);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => Deadly(11, 10);

    private int PounceDamage => Deadly(6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        MoveState prowl = new("PROWL_MOVE", Prowl, new DefendIntent(), new BuffIntent());
        MoveState pounce = new("POUNCE_MOVE", _ => Strike(PounceDamage, 2, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new MultiAttackIntent(PounceDamage, 2));
        bite.FollowUpState = prowl;
        prowl.FollowUpState = pounce;
        pounce.FollowUpState = bite;
        return Chain(bite, prowl, pounce);
    }

    private async Task Prowl(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(5);
        await ApplyStrength(1);
    }
}

public sealed class BoxerPrisoner : ShackledMonster
{
    public override string SceneName => "boxer_prisoner";

    public override int MinInitialHp => Tough(86, 80);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Deadly(13, 12);

    private int HaymakerDamage => Deadly(15, 14);

    private int FlurryDamage => Deadly(8, 7);

    protected override (string Idle, string Attack, string Die)[] Looks =>
        [("Idle_grey", "Attack_grey", "Die_grey"), ("Idle_orange", "Attack_orange", "Die_orange"), ("Idle_red", "Attack_red", "Die_red")];

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState punch = new("PUNCH_MOVE", Punch, new SingleAttackIntent(PunchDamage));
        MoveState punchAgain = new("PUNCH_AGAIN_MOVE", Punch, new SingleAttackIntent(PunchDamage));
        MoveState free = new("BREAK_MOVE", BreakFree, new BuffIntent());
        MoveState haymaker = new("HAYMAKER_MOVE", Haymaker, new SingleAttackIntent(HaymakerDamage), new DebuffIntent(false));
        MoveState flurry = new("FLURRY_MOVE", _ => Strike(FlurryDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new MultiAttackIntent(FlurryDamage, 2));
        punch.FollowUpState = punchAgain;
        punchAgain.FollowUpState = free;
        free.FollowUpState = haymaker;
        haymaker.FollowUpState = flurry;
        flurry.FollowUpState = haymaker;
        return Chain(punch, punchAgain, free, haymaker, flurry);
    }

    private async Task Punch(IReadOnlyList<Creature> targets)
    {
        await Loosen();
        await Strike(PunchDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task BreakFree(IReadOnlyList<Creature> targets)
    {
        await BreakChains();
        await ApplyStrength(2);
    }

    private async Task Haymaker(IReadOnlyList<Creature> targets)
    {
        await Strike(HaymakerDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<FrailPower>(foe, 1);
        }
    }
}

public sealed class StrongPrisoner : ShackledMonster
{
    private const int Regeneration = 4;

    public override string SceneName => "strong_prisoner";

    public override int MinInitialHp => Tough(138, 128);

    public override int MaxInitialHp => MinInitialHp;

    private int SwingDamage => Deadly(16, 14);

    private int SmashDamage => Deadly(21, 19);

    private int PoundDamage => Deadly(10, 9);

    protected override (string Idle, string Attack, string Die)[] Looks =>
        [("Idle", "Attack", "Die"), ("Idle2", "Attack2", "Die2"), ("Idle3", "Attack3", "Die3")];

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState swing = new("SWING_MOVE", SwingShackled, new SingleAttackIntent(SwingDamage));
        MoveState swingAgain = new("SWING_AGAIN_MOVE", SwingShackled, new SingleAttackIntent(SwingDamage));
        MoveState free = new("BREAK_MOVE", BreakFree, new DefendIntent(), new BuffIntent());
        MoveState smash = new("SMASH_MOVE", _ => Strike(SmashDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(SmashDamage));
        MoveState pound = new("POUND_MOVE", _ => Strike(PoundDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new MultiAttackIntent(PoundDamage, 2));
        swing.FollowUpState = swingAgain;
        swingAgain.FollowUpState = free;
        free.FollowUpState = smash;
        smash.FollowUpState = pound;
        pound.FollowUpState = smash;
        return Chain(swing, swingAgain, free, smash, pound);
    }

    private async Task SwingShackled(IReadOnlyList<Creature> targets)
    {
        await Loosen();
        await Strike(SwingDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task BreakFree(IReadOnlyList<Creature> targets)
    {
        await BreakChains();
        await GainBlock(8);
        await ApplyStrength(2);
        await ApplyPower<UnchainedPower>(Creature, Regeneration);
    }
}

public sealed class WizardPrisoner : ShackledMonster
{
    public override string SceneName => "wizard_prisoner";

    public override int MinInitialHp => Tough(52, 48);

    public override int MaxInitialHp => MinInitialHp;

    protected override int Shackles => 1;

    private int BoltDamage => Deadly(7, 6);

    private int CurseDamage => Deadly(9, 8);

    // 三种颜色共用一套出手动作。
    protected override (string Idle, string Attack, string Die)[] Looks =>
        [("Idle", "Attack", "Die"), ("Idle2", "Attack", "Die2"), ("Idle3", "Attack", "Die3")];

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState chant = new("CHANT_MOVE", Chant, new DefendIntent(), new BuffIntent());
        MoveState bolt = new("BOLT_MOVE", _ => Strike(BoltDamage, 2, sfx: "e_imp_magic_m", flightEffect: "common_magic_trail_01", effect: "common_magic_hit_01_m"), new MultiAttackIntent(BoltDamage, 2));
        MoveState curse = new("CURSE_MOVE", Curse, new SingleAttackIntent(CurseDamage), new DebuffIntent(false));
        chant.FollowUpState = bolt;
        bolt.FollowUpState = curse;
        curse.FollowUpState = bolt;
        return Chain(chant, bolt, curse);
    }

    private async Task Chant(IReadOnlyList<Creature> targets)
    {
        await BreakChains();
        await GainBlock(8);
        foreach (Creature ally in OtherAllies())
        {
            await ApplyPower<StrengthPower>(ally, 2);
        }

        await RefreshAllyIntents();
    }

    private async Task Curse(IReadOnlyList<Creature> targets)
    {
        await Strike(CurseDamage, sfx: "e_imp_magic_m", flightEffect: "common_magic_trail_01", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }
}

public sealed class DublinnGuard : SolitaireMonster
{
    public override string SceneName => "dublinn_guard";

    public override int MinInitialHp => Tough(88, 82);

    public override int MaxInitialHp => MinInitialHp;

    private int BashDamage => Deadly(12, 11);

    private int HeavyDamage => Deadly(15, 14);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RefractionPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bash = new("BASH_MOVE", _ => Strike(BashDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(BashDamage));
        MoveState fortify = new("FORTIFY_MOVE", Fortify, new DefendIntent());
        MoveState heavy = new("HEAVY_MOVE", _ => Strike(HeavyDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(HeavyDamage));
        bash.FollowUpState = fortify;
        fortify.FollowUpState = heavy;
        heavy.FollowUpState = bash;
        return Chain(bash, fortify, heavy);
    }

    private async Task Fortify(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
        await GiveBlock(OtherAllies(), 8);
    }
}

public sealed class DublinnEvocator : SolitaireMonster
{
    public override string SceneName => "dublinn_evocator";

    public override int MinInitialHp => Tough(54, 50);

    public override int MaxInitialHp => MinInitialHp;

    private int FireballDamage => Deadly(16, 14);

    private int SparkDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState ignite = new("IGNITE_MOVE", Ignite, new DefendIntent());
        MoveState fireball = new("FIREBALL_MOVE", Fireball, new SingleAttackIntent(FireballDamage), new StatusIntent(1));
        MoveState spark = new("SPARK_MOVE", _ => Strike(SparkDamage, sfx: "e_atk_magic_n", flightEffect: "mocock_attack_01_trail", effect: "common_magic_hit_01_m"), new SingleAttackIntent(SparkDamage));
        ignite.FollowUpState = fireball;
        fireball.FollowUpState = spark;
        spark.FollowUpState = ignite;
        return Chain(ignite, fireball, spark);
    }

    private async Task Ignite(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(6);
    }

    private async Task Fireball(IReadOnlyList<Creature> targets)
    {
        await Strike(FireballDamage, sfx: "e_imp_grenade_n", flightEffect: "mocock_attack_01_trail", effect: "mocock_attack_01_hit");
        if (!Creature.IsAlive)
        {
            return;
        }

        await CardPileCmd.AddToCombatAndPreview<Burn>(targets.Where(creature => creature.IsAlive), PileType.Discard, 1, null, CardPilePosition.Bottom);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        Clips(controller, "Idle", "Skill", "Die");
}

// 开场踩着喷气板浮在半空。被攻击牌打掉三次生命就会摔下来，拔剑在地上打一阵，再飞起来。
public sealed class DublinnFlyer : SolitaireMonster
{
    private const int HoverStacks = 3;

    private bool _grounded;

    private MoveState? _dazed;

    public override string SceneName => "dublinn_flyer";

    public override int MinInitialHp => Tough(80, 74);

    public override int MaxInitialHp => MinInitialHp;

    private int StrafeDamage => Deadly(8, 7);

    private int DiveDamage => Deadly(17, 15);

    private int SlashDamage => Deadly(13, 12);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<JetHoverPower>(Creature, HoverStacks);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState strafe = new("STRAFE_MOVE", _ => Strike(StrafeDamage, 2, sfx: "e_imp_arrow_n", effect: "sotisp_attack_01_hit"), new MultiAttackIntent(StrafeDamage, 2));
        MoveState dive = new("DIVE_MOVE", _ => Strike(DiveDamage, sfx: "e_imp_arrow_n", effect: "sotisp_attack_01_hit"), new SingleAttackIntent(DiveDamage));
        MoveState dazed = new("DAZED_MOVE", _ => Task.CompletedTask, new StunIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState relaunch = new("RELAUNCH_MOVE", Relaunch, new DefendIntent(), new BuffIntent());
        strafe.FollowUpState = dive;
        dive.FollowUpState = strafe;
        dazed.FollowUpState = slash;
        slash.FollowUpState = relaunch;
        relaunch.FollowUpState = strafe;
        _dazed = dazed;
        return Chain(strafe, dive, dazed, slash, relaunch);
    }

    internal async Task Fall()
    {
        if (_grounded || Creature.IsDead)
        {
            return;
        }

        _grounded = true;
        SolitaireSfx.Play("e_imp_blunt_n");
        await CreatureCmd.TriggerAnim(Creature, "Fall", 0.4f);
        if (_dazed != null)
        {
            SetMoveImmediate(_dazed, true);
        }
    }

    private async Task Relaunch(IReadOnlyList<Creature> targets)
    {
        _grounded = false;
        SolitaireSfx.Play("e_char_paratrooper");
        await CreatureCmd.TriggerAnim(Creature, "Idle", 0.2f);
        BodyMotion.Cast(Creature);
        await GainBlock(8);
        await ApplyPower<JetHoverPower>(Creature, HoverStacks);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState air = new("Idle01", true);
        AnimState ground = new("Idle02", true);
        CreatureAnimator animator = new(air, controller);
        animator.AddAnyState("Idle", ground, () => _grounded);
        animator.AddAnyState("Idle", air);
        animator.AddAnyState("Attack", new AnimState("Attack02", false) { NextState = ground }, () => _grounded);
        animator.AddAnyState("Attack", new AnimState("Attack01", false) { NextState = air });
        AddClip(animator, ground, "Fall", "Change");
        animator.AddAnyState("Dead", new AnimState("Die02", false), () => _grounded);
        animator.AddAnyState("Dead", new AnimState("Die01", false));
        return animator;
    }
}

public sealed class UnchainedPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/unchained_power.png",
        "res://CrimsonSolitaire/images/powers/unchained_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Owner.IsDead || Owner.CurrentHp >= Owner.MaxHp)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner, Amount, true);
    }
}

public sealed class RefractionPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/refraction_power.png",
        "res://CrimsonSolitaire/images/powers/refraction_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || cardSource?.Type == CardType.Attack)
        {
            return 1m;
        }

        return 0.5m;
    }
}

public sealed class JetHoverPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/jet_hover_power.png",
        "res://CrimsonSolitaire/images/powers/jet_hover_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || cardSource?.Type != CardType.Attack)
        {
            return 1m;
        }

        return 0.5m;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || result.UnblockedDamage <= 0 || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        Flash();
        if (Amount > 1)
        {
            await PowerCmd.Decrement(this);
            return;
        }

        DublinnFlyer? flyer = Owner.Monster as DublinnFlyer;
        await PowerCmd.Remove(this);
        if (flyer != null)
        {
            await flyer.Fall();
        }
    }
}
