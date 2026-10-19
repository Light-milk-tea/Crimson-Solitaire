using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class OriginiumSlug : SolitaireMonster
{
    public override string SceneName => "originium_slug";

    public override int MinInitialHp => Tough(14, 13);

    public override int MaxInitialHp => Tough(16, 15);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Slime;

    private int BiteDamage => Deadly(5, 4);

    private int CorrodeDamage => Deadly(3, 2);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        MoveState corrode = new("CORRODE_MOVE", Corrode, new SingleAttackIntent(CorrodeDamage), new DebuffIntent(false));
        MoveState squirm = new("SQUIRM_MOVE", Squirm, new DefendIntent());
        return RandomCycle("SLUG_RANDOM", bite, corrode, squirm);
    }

    private async Task Corrode(IReadOnlyList<Creature> targets)
    {
        await Strike(CorrodeDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01");
        foreach (Creature target in targets.Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        }
    }

    private async Task Squirm(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(4);
    }
}

public sealed class OriginiumSlugAlpha : SolitaireMonster
{
    public override string SceneName => "originium_slug_alpha";

    public override int MinInitialHp => Tough(22, 20);

    public override int MaxInitialHp => Tough(26, 23);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Slime;

    private int BiteDamage => Deadly(7, 6);

    private int CorrodeDamage => Deadly(4, 3);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        MoveState corrode = new("CORRODE_MOVE", Corrode, new SingleAttackIntent(CorrodeDamage), new DebuffIntent(false));
        MoveState squirm = new("SQUIRM_MOVE", Squirm, new DefendIntent());
        return RandomCycle("SLUG_RANDOM", bite, corrode, squirm);
    }

    private async Task Corrode(IReadOnlyList<Creature> targets)
    {
        await Strike(CorrodeDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01");
        foreach (Creature target in targets.Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        }
    }

    private async Task Squirm(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(6);
    }
}

public sealed class Soldier : SolitaireMonster
{
    public override string SceneName => "reunion_soldier";

    public override int MinInitialHp => Tough(24, 22);

    public override int MaxInitialHp => Tough(27, 25);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int SlashDamage => Deadly(8, 7);

    private int GuardDamage => Deadly(4, 3);

    private int ChargeDamage => Deadly(6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new SingleAttackIntent(GuardDamage), new DefendIntent());
        MoveState charge = new("CHARGE_MOVE", Charge, new SingleAttackIntent(ChargeDamage), new DebuffIntent(false));
        slash.FollowUpState = guard;
        guard.FollowUpState = charge;
        charge.FollowUpState = slash;
        return Chain(slash, slash, guard, charge);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        await Strike(GuardDamage, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01");
        await GainBlock(5);
    }

    private async Task Charge(IReadOnlyList<Creature> targets)
    {
        await Strike(ChargeDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        foreach (Creature target in targets.Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        }
    }
}

public sealed class CocktailThrower : SolitaireMonster
{
    public override string SceneName => "cocktail_thrower";

    public override int MinInitialHp => Tough(26, 24);

    public override int MaxInitialHp => Tough(29, 27);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int ThrowDamage => Deadly(6, 5);

    private int FallBackDamage => Deadly(4, 3);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState toss = new("THROW_MOVE", Throw, new SingleAttackIntent(ThrowDamage), new StatusIntent(1));
        MoveState tossAgain = new("THROW_MOVE_2", Throw, new SingleAttackIntent(ThrowDamage), new StatusIntent(1));
        MoveState fallBack = new("FALL_BACK_MOVE", FallBack, new SingleAttackIntent(FallBackDamage), new DefendIntent());
        toss.FollowUpState = tossAgain;
        tossAgain.FollowUpState = fallBack;
        fallBack.FollowUpState = toss;
        return Chain(toss, toss, tossAgain, fallBack);
    }

    private async Task Throw(IReadOnlyList<Creature> targets)
    {
        await Strike(ThrowDamage, hitDelay: 0.45f, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit", startEffect: "mocock_attack_01_start", flightEffect: "mocock_attack_01_trail");
        if (!Creature.IsAlive)
        {
            return;
        }

        await CardPileCmd.AddToCombatAndPreview<Burn>(targets.Where(creature => creature.IsAlive), PileType.Discard, 1, null, CardPilePosition.Bottom);
    }

    private async Task FallBack(IReadOnlyList<Creature> targets)
    {
        await Strike(FallBackDamage, hitDelay: 0.45f, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit", flightEffect: "mocock_attack_01_trail");
        await GainBlock(5);
    }
}

public sealed class MobileShieldSoldier : SolitaireMonster
{
    public override string SceneName => "shielded_soldier";

    public override int MinInitialHp => Tough(47, 44);

    public override int MaxInitialHp => Tough(51, 48);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int BashDamage => Deadly(10, 8);

    private int AdvanceDamage => Deadly(8, 6);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RiotGearPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bash = new("SHIELD_BASH_MOVE", _ => Strike(BashDamage, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01"), new SingleAttackIntent(BashDamage));
        MoveState raise = new("RAISE_SHIELD_MOVE", Raise, new DefendIntent(), new BuffIntent());
        MoveState advance = new("ADVANCE_MOVE", Advance, new SingleAttackIntent(AdvanceDamage), new DefendIntent());
        bash.FollowUpState = raise;
        raise.FollowUpState = advance;
        advance.FollowUpState = bash;
        return Chain(bash, bash, raise, advance);
    }

    private async Task Raise(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(10);
        await ApplyPower<RiotGearPower>(Creature, 1);
    }

    private async Task Advance(IReadOnlyList<Creature> targets)
    {
        await Strike(AdvanceDamage, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01");
        await GainBlock(5);
    }
}

public sealed class GuerrillaFighter : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_fighter";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(42, 40);

    public override int MaxInitialHp => Tough(46, 44);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int SlashDamage => Deadly(8, 7);

    private int ChargeDamage => Deadly(6, 5);

    private int SuppressDamage => Deadly(6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_enemy_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState charge = new("CHARGE_MOVE", Charge, new SingleAttackIntent(ChargeDamage), new BuffIntent());
        MoveState suppress = new("SUPPRESS_MOVE", Suppress, new SingleAttackIntent(SuppressDamage), new DebuffIntent(false));
        slash.FollowUpState = charge;
        charge.FollowUpState = suppress;
        suppress.FollowUpState = slash;
        return Chain(slash, slash, charge, suppress);
    }

    private async Task Charge(IReadOnlyList<Creature> targets)
    {
        await Strike(ChargeDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await ApplyStrength(2);
    }

    private async Task Suppress(IReadOnlyList<Creature> targets)
    {
        await Strike(SuppressDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        foreach (Creature target in targets.Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        }
    }
}

public sealed class Crownslayer : SolitaireMonster
{
    public override string SceneName => "crownslayer";

    public override int MinInitialHp => Tough(118, 112);

    public override int MaxInitialHp => Tough(124, 118);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int BackstabDamage => Deadly(7, 6);

    private int AmbushDamage => Deadly(17, 15);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState backstab = new("BACKSTAB_MOVE", _ => Strike(BackstabDamage, 2, sfx: "e_imp_sword_n"), new MultiAttackIntent(BackstabDamage, 2));
        MoveState vanish = new("VANISH_MOVE", Vanish, new BuffIntent());
        MoveState ambush = new("AMBUSH_MOVE", Ambush, new SingleAttackIntent(AmbushDamage));
        backstab.FollowUpState = vanish;
        vanish.FollowUpState = ambush;
        ambush.FollowUpState = backstab;
        return Chain(backstab, backstab, vanish, ambush);
    }

    private async Task Vanish(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Vanish", 0.5f);
        await ApplyPower<VanishPower>(Creature, 1);
        await ApplyStrength(3);
    }

    private async Task Ambush(IReadOnlyList<Creature> targets)
    {
        VanishPower? vanish = Creature.GetPower<VanishPower>();
        if (vanish != null)
        {
            await PowerCmd.Remove(vanish);
        }

        await Strike(AmbushDamage, animation: "Ambush", hitDelay: 0.97f, sfx: "e_imp_sword_n", effect: "crowns_attack_01_hit");
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Vanish", new AnimState("Disappear", false) { NextState = idle });
        animator.AddAnyState("Ambush", new AnimState("Appear", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class BigBob : SolitaireMonster
{
    private int _plateCap;

    public override string SceneName => "big_bob";

    protected override float AttackHitDelay => 0.17f;

    public override int MinInitialHp => Tough(250, 240);

    public override int MaxInitialHp => MinInitialHp;

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.ArmorBig;

    private int CleaveDamage => Deadly(7, 6);

    private int GrindDamage => Deadly(5, 4);

    private int PlateCap => Tough(4, 3);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<RiotGearPower>(Creature, PlateCap);
        _plateCap = Creature.GetPower<RiotGearPower>()?.Amount ?? PlateCap;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cleave = new("CLEAVE_MOVE", _ => Strike(CleaveDamage, 2, "Cleave", 0.73f, "e_imp_saw_n", "bigbo_attack_01_hit", "bigbo_attack_01_start"), new MultiAttackIntent(CleaveDamage, 2));
        MoveState grind = new("GRIND_MOVE", Grind, new MultiAttackIntent(GrindDamage, 3), new BuffIntent());
        MoveState refit = new("REFIT_MOVE", Refit, new BuffIntent());
        cleave.FollowUpState = grind;
        grind.FollowUpState = refit;
        refit.FollowUpState = cleave;
        return Chain(cleave, cleave, grind, refit);
    }

    private async Task Grind(IReadOnlyList<Creature> targets)
    {
        await Strike(GrindDamage, 3, sfx: "e_atk_saw_n_1", effect: "bigbo_attack_01_hit", startEffect: "bigbo_attack_01_start");
        await ApplyStrength(1);
    }

    private async Task Refit(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        RiotGearPower? plates = Creature.GetPower<RiotGearPower>();
        int cap = _plateCap > 0 ? _plateCap : PlateCap;
        if (plates == null)
        {
            await ApplyPower<RiotGearPower>(Creature, cap);
            return;
        }

        if (plates.Amount < cap)
        {
            await PowerCmd.ModifyAmount(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), plates, cap - plates.Amount, Creature, null, false);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Cleave", new AnimState("Attack2", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class WMercenary : SolitaireMonster
{
    public override string SceneName => "w_mercenary";

    public override int MinInitialHp => Tough(220, 210);

    public override int MaxInitialHp => MinInitialHp;

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int PlantDamage => Deadly(5, 4);

    private int SpreadDamage => Deadly(4, 3);

    private int MineBombs => Tough(3, 2);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<SecondReloadPower>(Creature, 3);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState plant = new("PLANT_MOVE", Plant, new SingleAttackIntent(PlantDamage), new StatusIntent(2));
        MoveState spread = new("SPREAD_SHOT_MOVE", _ => Strike(SpreadDamage, 3, hitDelay: 0.45f, sfx: "e_imp_grenade_n", effect: "enemy_cqbw_attack_01_hit", flightEffect: "enemy_cqbw_attack_01_trail"), new MultiAttackIntent(SpreadDamage, 3));
        MoveState mine = new("MINE_MOVE", Mine, new StatusIntent(MineBombs), new DefendIntent());
        plant.FollowUpState = spread;
        spread.FollowUpState = mine;
        mine.FollowUpState = plant;
        return Chain(plant, plant, spread, mine);
    }

    private async Task Plant(IReadOnlyList<Creature> targets)
    {
        await Strike(PlantDamage, animation: "Plant", hitDelay: 1.4f, sfx: "e_skill_wcountdown", effect: "enemy_cqbw_attack_01_hit", flightEffect: "enemy_cqbw_attack_01_trail");
        await CardPileCmd.AddToCombatAndPreview<C4>(targets.Where(creature => creature.IsAlive), PileType.Hand, 2, null, CardPilePosition.Bottom);
    }

    private async Task Mine(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_wcountdown");
        await CardPileCmd.AddToCombatAndPreview<C4>(targets.Where(creature => creature.IsAlive), PileType.Draw, MineBombs, null, CardPilePosition.Random);
        await GainBlock(8);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Plant", new AnimState("Skill", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
