using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class GuerrillaHound : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_hound";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(44, 42);

    public override int MaxInitialHp => Tough(48, 46);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Fur;

    private int RushDamage => Deadly(5, 4);

    private int BiteDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<VengeancePower>(Creature, Deadly(3, 2));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState rush = new("RUSH_MOVE", _ => Strike(RushDamage, 2, sfx: "e_atk_gopro_1"), new MultiAttackIntent(RushDamage, 2));
        MoveState bite = new("BITE_MOVE", Bite, new SingleAttackIntent(BiteDamage), new DebuffIntent(false));
        MoveState prowl = new("PROWL_MOVE", Prowl, new BuffIntent(), new DefendIntent());
        return RandomCycle("HOUND_RANDOM", rush, bite, prowl);
    }

    private async Task Bite(IReadOnlyList<Creature> targets)
    {
        await Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01");
        foreach (Creature target in targets.Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        }
    }

    private async Task Prowl(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(5);
        await ApplyStrength(2);
    }
}

public sealed class GuerrillaSniper : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_sniper";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => 0.7f;

    public override int MinInitialHp => Tough(40, 38);

    public override int MaxInitialHp => Tough(44, 42);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int ShotDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState shot = new("AIMED_SHOT_MOVE", AimedShot, new SingleAttackIntent(ShotDamage));
        MoveState shotAgain = new("AIMED_SHOT_MOVE_2", AimedShot, new SingleAttackIntent(ShotDamage));
        MoveState aim = new("TAKE_AIM_MOVE", TakeAim, new BuffIntent(), new DefendIntent());
        shot.FollowUpState = shotAgain;
        shotAgain.FollowUpState = aim;
        aim.FollowUpState = shot;
        return Chain(shot, shot, shotAgain, aim);
    }

    private Task AimedShot(IReadOnlyList<Creature> targets) =>
        Strike(ShotDamage, sfx: "e_imp_arrow_n", effect: "sotisp_attack_01_hit", flightEffect: "sotisp_attack_01_trail");

    private async Task TakeAim(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_atk_arrow_n");
        await ApplyStrength(Deadly(3, 2));
        await GainBlock(6);
    }
}

public sealed class GuerrillaHerald : SolitaireMonster
{
    private int OrderStrength => Deadly(3, 2);

    public override string SceneName => "reunion_guerrilla_herald";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(62, 60);

    public override int MaxInitialHp => Tough(66, 64);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int StrikeDamage => Deadly(7, 6);

    private int RallyBlock => Tough(7, 6);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<LeadershipPower>(Creature, OrderStrength);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState strike = new("STRIKE_MOVE", _ => Strike(StrikeDamage, sfx: "e_imp_general_n", effect: "common_hit_01"), new SingleAttackIntent(StrikeDamage));
        MoveState rally = new("RALLY_MOVE", Rally, new DefendIntent());
        strike.FollowUpState = rally;
        rally.FollowUpState = strike;
        return Chain(strike, strike, rally);
    }

    private async Task Rally(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GiveBlock(OtherAllies().Append(Creature), RallyBlock);
    }
}

public sealed class GuerrillaMortar : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_mortar_gunner";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(60, 58);

    public override int MaxInitialHp => Tough(64, 62);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int ShellDamage => Deadly(14, 12);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState reload = new("RELOAD_MOVE", Reload, new StatusIntent(2));
        MoveState bombard = new("BOMBARD_MOVE", Bombard, new BuffIntent());
        MoveState barrage = new("BARRAGE_MOVE", Barrage, new SingleAttackIntent(ShellDamage));
        reload.FollowUpState = bombard;
        bombard.FollowUpState = barrage;
        barrage.FollowUpState = reload;
        return Chain(reload, reload, bombard, barrage);
    }

    private Task Reload(IReadOnlyList<Creature> targets) =>
        CardPileCmd.AddToCombatAndPreview<Burn>(
            targets.Where(creature => creature.IsAlive),
            PileType.Hand,
            2,
            null,
            CardPilePosition.Bottom);

    private async Task Bombard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Reload", 0.4f);
        await ApplyStrength(Deadly(4, 3));
    }

    private Task Barrage(IReadOnlyList<Creature> targets) =>
        Strike(ShellDamage, hitDelay: 0.6f, sfx: "e_imp_mortar_n", effect: "mortar_attack_01_hit", startEffect: "mortar_attack_01_start", flightEffect: "mortar_attack_01_trail");

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle_1", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Reload", new AnimState("Idle_2", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class GuerrillaShieldGuard : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_shield_guard";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(72, 68);

    public override int MaxInitialHp => Tough(76, 72);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.ArmorBig;

    private int BashDamage => Deadly(13, 12);

    private int PressDamage => Deadly(10, 9);

    private int WallBlock => Tough(10, 8);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<PlatingPower>(Creature, Tough(10, 8));
        await ApplyPower<CoverPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState press = new("PRESS_FORWARD_MOVE", Press, new SingleAttackIntent(PressDamage), new DefendIntent());
        MoveState bash = new("SHIELD_BASH_MOVE", Bash, new SingleAttackIntent(BashDamage), new DebuffIntent(false));
        MoveState wall = new("SHIELD_WALL_MOVE", Wall, new DefendIntent());
        press.FollowUpState = bash;
        bash.FollowUpState = wall;
        wall.FollowUpState = press;
        return Chain(press, press, bash, wall);
    }

    private async Task Press(IReadOnlyList<Creature> targets)
    {
        await Strike(PressDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await GainBlock(8);
    }

    private async Task Bash(IReadOnlyList<Creature> targets)
    {
        await Strike(BashDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        foreach (Creature target in targets.Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        }
    }

    private async Task Wall(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(WallBlock);
    }
}

public sealed class GuerrillaAssaulter : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_assaulter";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(78, 74);

    public override int MaxInitialHp => Tough(82, 78);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int DiveDamage => Deadly(16, 14);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        SolitaireSfx.Play("e_char_paratrooper");
        await ApplyPower<SoarPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState dive = new("DIVE_ASSAULT_MOVE", Dive, new SingleAttackIntent(DiveDamage));
        MoveState takeOff = new("TAKE_OFF_MOVE", TakeOff, new BuffIntent(), new DefendIntent());
        dive.FollowUpState = takeOff;
        takeOff.FollowUpState = dive;
        return Chain(dive, dive, takeOff);
    }

    private async Task Dive(IReadOnlyList<Creature> targets)
    {
        SoarPower? flying = Creature.GetPower<SoarPower>();
        if (flying != null)
        {
            await PowerCmd.Remove(flying);
        }

        SolitaireSfx.Play("e_char_paratrooper");
        await Strike(DiveDamage, animation: "Land", sfx: "e_imp_sword_n", effect: "sotiab_birth_02_start");
    }

    private async Task TakeOff(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_char_paratrooper");
        await CreatureCmd.TriggerAnim(Creature, "TakeOff", 0.45f);
        await ApplyPower<SoarPower>(Creature, 1);
        await ApplyStrength(Deadly(3, 2));
        await GainBlock(6);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Land", new AnimState("Start", false) { NextState = idle });
        animator.AddAnyState("TakeOff", new AnimState("Start", false) { NextState = idle });
        animator.AddAnyState("Attack", new AnimState("Start", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
