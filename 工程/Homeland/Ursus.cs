using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class UrsusCrossbowman : SolitaireMonster
{
    private MoveState? _bolt;
    private MoveState? _volley;
    private MoveState? _bash;
    private MoveState? _flurry;

    public override string SceneName => "ursus_crossbowman";

    protected override string SceneDirectory => "res://CrimsonSolitaire/roaring_flare/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.55f;

    public override int MinInitialHp => Tough(84, 80);

    public override int MaxInitialHp => Tough(88, 84);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int BoltDamage => Deadly(14, 12);

    private int VolleyDamage => Deadly(5, 4);

    private int BashDamage => BoltDamage - 4;

    private int FlurryDamage => VolleyDamage - 2;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<EngagePower>(Creature, 20);
    }

    internal bool TryEngage()
    {
        if (_bolt != null && _bash != null && NextMove.Id == _bolt.Id)
        {
            SetMoveImmediate(_bash, true);
            return true;
        }

        if (_volley != null && _flurry != null && NextMove.Id == _volley.Id)
        {
            SetMoveImmediate(_flurry, true);
            return true;
        }

        return false;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState wind = new("WIND_MOVE", Wind, new BuffIntent(), new DefendIntent());
        MoveState bolt = new("BOLT_MOVE", _ => Strike(BoltDamage, hitDelay: 0.55f, sfx: "e_imp_arrow_n", effect: "sotisp_attack_01_hit", flightEffect: "sotisp_attack_01_trail"), new SingleAttackIntent(BoltDamage));
        MoveState volley = new("VOLLEY_MOVE", _ => Strike(VolleyDamage, 3, hitDelay: 0.55f, sfx: "e_imp_arrow_n", effect: "sotisp_attack_01_hit", flightEffect: "sotisp_attack_01_trail"), new MultiAttackIntent(VolleyDamage, 3));
        MoveState bash = new("BASH_MOVE", _ => Strike(BashDamage, animation: "Melee", hitDelay: 0.5f, sfx: "e_imp_general_n", effect: "common_hit_01"), new SingleAttackIntent(BashDamage));
        MoveState flurry = new("FLURRY_MOVE", _ => Strike(FlurryDamage, 3, "Melee", 0.5f, "e_imp_general_n", "common_hit_01"), new MultiAttackIntent(FlurryDamage, 3));
        wind.FollowUpState = bolt;
        bolt.FollowUpState = volley;
        volley.FollowUpState = wind;
        bash.FollowUpState = volley;
        flurry.FollowUpState = wind;
        _bolt = bolt;
        _volley = volley;
        _bash = bash;
        _flurry = flurry;
        return Chain(wind, wind, bolt, volley, bash, flurry);
    }

    private async Task Wind(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(Deadly(4, 3));
        await GainBlock(6);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Melee", new AnimState("Combat", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class UrsusArmoredCaster : SolitaireMonster
{
    public override string SceneName => "ursus_armored_caster";

    protected override string SceneDirectory => "res://CrimsonSolitaire/roaring_flare/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.63f;

    public override int MinInitialHp => Tough(92, 88);

    public override int MaxInitialHp => Tough(96, 92);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

    private int BoltDamage => Deadly(13, 12);

    private int ComboDamage => Deadly(8, 7);

    private int ArmorBlock => Tough(12, 10);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<PlatingPower>(Creature, Tough(10, 8));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bolt = new("ARTS_BOLT_MOVE", Bolt, new SingleAttackIntent(BoltDamage), new DebuffIntent(false), new StatusIntent(1));
        MoveState combo = new("ARTS_COMBO_MOVE", Combo, new MultiAttackIntent(ComboDamage, 2), new StatusIntent(1));
        MoveState armor = new("ARMOR_UP_MOVE", ArmorUp, new BuffIntent(), new DefendIntent());
        bolt.FollowUpState = combo;
        combo.FollowUpState = armor;
        armor.FollowUpState = bolt;
        return Chain(bolt, bolt, combo, armor);
    }

    private async Task Bolt(IReadOnlyList<Creature> targets)
    {
        await Strike(BoltDamage, hitDelay: 0.63f, sfx: "e_atk_magic_n", effect: "snmage_attack_01_hit", startEffect: "snmage_attack_01_start", flightEffect: "snmage_attack_01_trail");
        await ApplyPower<WeakPower>(targets.Where(creature => creature.IsAlive), 1);
        await OriginiumCrystal.AddAfterArts(Creature);
    }

    private async Task Combo(IReadOnlyList<Creature> targets)
    {
        await Strike(ComboDamage, 2, hitDelay: 0.63f, sfx: "e_atk_magic_n", effect: "snmage_attack_01_hit", startEffect: "snmage_attack_01_start", flightEffect: "snmage_attack_01_trail");
        await OriginiumCrystal.AddAfterArts(Creature);
    }

    private async Task ArmorUp(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(1);
        await GainBlock(ArmorBlock);
    }
}

public sealed class UrsusCommando : SolitaireMonster
{
    public override string SceneName => "ursus_commando";

    protected override string SceneDirectory => "res://CrimsonSolitaire/roaring_flare/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(126, 120);

    public override int MaxInitialHp => Tough(132, 126);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.ArmorBig;

    private int ChargeDamage => Deadly(17, 15);

    private int CleaveDamage => Deadly(9, 8);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState charge = new("CHARGE_MOVE", _ => Strike(ChargeDamage, sfx: "e_imp_sword_h", effect: "common_hit_01"), new SingleAttackIntent(ChargeDamage));
        MoveState cleave = new("CLEAVE_MOVE", _ => Strike(CleaveDamage, 2, sfx: "e_imp_sword_h", effect: "common_hit_01"), new MultiAttackIntent(CleaveDamage, 2));
        MoveState hold = new("HOLD_LINE_MOVE", HoldLine, new BuffIntent(), new DefendIntent());
        charge.FollowUpState = cleave;
        cleave.FollowUpState = hold;
        hold.FollowUpState = charge;
        return Chain(charge, charge, cleave, hold);
    }

    private async Task HoldLine(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(Deadly(4, 3));
        await GainBlock(10);
        await GiveBlock(OtherAllies(), 6);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idile", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
