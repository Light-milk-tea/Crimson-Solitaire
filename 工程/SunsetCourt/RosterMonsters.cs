using MegaCrit.Sts2.Core.Models;
using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class WinterHound : SolitaireMonster
{
    public override string SceneName => "winter_hound";

    public override int MinInitialHp => Tough(18, 16);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => Deadly(4, 3);

    private int PounceDamage => Deadly(5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        MoveState prowl = new("PROWL_MOVE", Prowl, new DefendIntent(), new BuffIntent());
        MoveState pounce = new("POUNCE_MOVE", Pounce, new SingleAttackIntent(PounceDamage));
        bite.FollowUpState = prowl;
        prowl.FollowUpState = pounce;
        pounce.FollowUpState = bite;
        return Chain(bite, prowl, pounce);
    }

    private async Task Prowl(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(4);
        await ApplyStrength(2);
    }

    private async Task Pounce(IReadOnlyList<Creature> targets)
    {
        await Strike(PounceDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01");
        StrengthPower? strength = Creature.GetPower<StrengthPower>();
        if (strength == null || strength.Amount <= 0)
        {
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), strength, -Math.Min(2, strength.Amount), Creature, null, false);
    }
}

public sealed class MortarGunner : SolitaireMonster
{
    private bool _loaded;

    public override string SceneName => "mortar_gunner";

    public override int MinInitialHp => Tough(42, 36);

    public override int MaxInitialHp => MinInitialHp;

    private int ShellDamage => Deadly(_loaded ? 16 : 9, _loaded ? 14 : 8);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState load = new("LOAD_MOVE", Load, new DefendIntent());
        MoveState shell = new("SHELL_MOVE", Shell, new SingleAttackIntent(() => ShellDamage), new DebuffIntent(false));
        load.FollowUpState = shell;
        shell.FollowUpState = load;
        return Chain(load, shell);
    }

    private async Task Load(IReadOnlyList<Creature> targets)
    {
        _loaded = true;
        SolitaireSfx.Play("e_atk_mortar_n");
        await GainBlock(6);
    }

    private async Task Shell(IReadOnlyList<Creature> targets)
    {
        int damage = ShellDamage;
        _loaded = false;
        await Strike(damage, sfx: "e_imp_mortar_n", effect: "mortar_attack_01_hit", startEffect: "mortar_attack_01_start", flightEffect: "mortar_attack_01_trail");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        Clips(controller, "Idle_1", "Attack", "Die");
}

public sealed class GhostLeader : SolitaireMonster
{
    public override string SceneName => "ghost_leader";

    public override int MinInitialHp => Tough(ByAct(54, 70, 84), ByAct(48, 62, 74));

    public override int MaxInitialHp => MinInitialHp;

    private int SlipDamage => Deadly(ByAct(6, 8, 10), ByAct(5, 7, 9));

    private MoveState? _slip;

    private MoveState? _fade;

    private MoveState? _step;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<SlipThroughPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slip = new("SLIP_MOVE", Slip, new SingleAttackIntent(SlipDamage));
        MoveState fade = new("FADE_MOVE", Fade, new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState step = new("STEP_MOVE", Step, new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        slip.FollowUpState = fade;
        fade.FollowUpState = slip;
        step.FollowUpState = slip;
        _slip = slip;
        _fade = fade;
        _step = step;
        return Chain(slip, fade, step);
    }

    private async Task Slip(IReadOnlyList<Creature> targets)
    {
        await ClearVanish();
        await CreatureCmd.TriggerAnim(Creature, "Attack", AttackHitDelay);
        SolitaireSfx.Play("e_imp_sword_n");
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), targets, SlipDamage, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move | MegaCrit.Sts2.Core.ValueProps.ValueProp.Unblockable, Creature);
        if (_slip != null && _fade != null && _step != null)
        {
            _slip.FollowUpState = OtherAllies().Any() ? _fade : _step;
        }
    }

    internal void NoteAllyDown()
    {
        if (IsPerformingMove || OtherAllies().Any() || _step == null || NextMove.Id != "FADE_MOVE")
        {
            return;
        }

        SetMoveImmediate(_step, true);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            Ghost.NoteGhostDown(Creature);
        }
    }

    private async Task Fade(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        if (OtherAllies().Any())
        {
            await ApplyPower<VanishPower>(Creature, 1);
        }
        else
        {
            await ApplyPower<BladeDancePower>(Creature, 1);
        }

        foreach (Creature ally in OtherAllies())
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, 2, Creature, null, false);
        }

        await RefreshAllyIntents();
    }

    private async Task Step(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyPower<BladeDancePower>(Creature, 1);
    }

    private async Task Hush(IReadOnlyList<Creature> targets)
    {
        await ClearVanish();
        PlayCast();
        await GainBlock(8);
    }

    private async Task ClearVanish()
    {
        VanishPower? vanish = Creature.GetPower<VanishPower>();
        if (vanish != null)
        {
            await PowerCmd.Remove(vanish);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        Clips(controller, "Idle", "Move", "Die");
}

public sealed class Fistblade : SolitaireMonster
{
    public override string SceneName => "fistblade";

    public override int MinInitialHp => Tough(40, 34);

    public override int MaxInitialHp => MinInitialHp;

    private int FlurryDamage => Deadly(5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState flurry = new("FLURRY_MOVE", _ => Strike(FlurryDamage, 2, sfx: "e_imp_katar_n", effect: "common_hit_01"), new MultiAttackIntent(FlurryDamage, 2));
        MoveState press = new("PRESS_MOVE", _ => Strike(FlurryDamage + 2, 2, sfx: "e_imp_katar_n", effect: "common_hit_01"), new MultiAttackIntent(FlurryDamage + 2, 2));
        MoveState brace = new("BRACE_MOVE", Brace, new BuffIntent());
        flurry.FollowUpState = press;
        press.FollowUpState = brace;
        brace.FollowUpState = flurry;
        return Chain(flurry, press, brace);
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyPower<BladeDancePower>(Creature, 1);
    }
}

public sealed class ShackledPrisoner : SolitaireMonster
{
    private bool _free;

    public override string SceneName => "prisoner";

    public override int MinInitialHp => Tough(38, 34);

    public override int MaxInitialHp => MinInitialHp;

    private int JabDamage => Deadly(7, 6);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ShackledPower>(Creature, 2);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState jab = new("JAB_MOVE", _ => Jab(false), new SingleAttackIntent(JabDamage));
        MoveState shove = new("SHOVE_MOVE", _ => Jab(false), new SingleAttackIntent(JabDamage));
        MoveState free = new("BREAK_MOVE", BreakFree, new BuffIntent());
        MoveState riot = new("RIOT_MOVE", _ => Jab(true), new SingleAttackIntent(JabDamage + 4));
        jab.FollowUpState = shove;
        shove.FollowUpState = free;
        free.FollowUpState = riot;
        riot.FollowUpState = riot;
        return Chain(jab, shove, free, riot);
    }

    private async Task Jab(bool freed)
    {
        int damage = freed || _free ? JabDamage + 4 : JabDamage;
        string anim = _free ? "FreeHit" : "Attack";
        await Strike(damage, animation: anim, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (_free)
        {
            return;
        }

        ShackledPower? shackles = Creature.GetPower<ShackledPower>();
        if (shackles == null)
        {
            return;
        }

        await PowerCmd.Decrement(shackles);
        if (shackles.Amount <= 0)
        {
            await PowerCmd.Remove(shackles);
        }
    }

    private async Task BreakFree(IReadOnlyList<Creature> targets)
    {
        if (_free)
        {
            await GainBlock(6);
            return;
        }

        _free = true;
        PlayCast();
        ShackledPower? shackles = Creature.GetPower<ShackledPower>();
        if (shackles != null)
        {
            await PowerCmd.Remove(shackles);
        }

        await ApplyStrength(3);
        await CreatureCmd.TriggerAnim(Creature, "Free", 0.3f);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AnimState freed = AddClip(animator, null, "Free", "Idle2", loop: true);
        AddClip(animator, freed, "FreeHit", "Attack2");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class ArcherPrisoner : SolitaireMonster
{
    private bool _free;

    private MoveState? _aim;

    private MoveState? _freeShot;

    public override string SceneName => "archer_prisoner";

    public override int MinInitialHp => Tough(32, 28);

    public override int MaxInitialHp => MinInitialHp;

    private int ShotDamage => Deadly(_free ? 10 : 6, _free ? 9 : 5);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ShackledPower>(Creature, 2);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState aim = new("AIM_MOVE", Aim, new DefendIntent());
        MoveState shot = new("SHOT_MOVE", Shot, new SingleAttackIntent(() => ShotDamage));
        MoveState freeShot = new("FREE_SHOT_MOVE", Shot, new SingleAttackIntent(() => ShotDamage), new DebuffIntent(false));
        aim.FollowUpState = shot;
        shot.FollowUpState = aim;
        freeShot.FollowUpState = aim;
        _aim = aim;
        _freeShot = freeShot;
        return Chain(aim, shot, freeShot);
    }

    private async Task Aim(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_atk_arrow_n");
        await GainBlock(5);
    }

    private async Task Shot(IReadOnlyList<Creature> targets)
    {
        string anim = _free ? "FreeHit" : "Attack";
        await Strike(ShotDamage, animation: anim, sfx: "e_imp_arrow_n", effect: "common_hit_01");
        if (_free)
        {
            foreach (Creature foe in targets.Where(creature => creature.IsAlive))
            {
                await ApplyPower<WeakPower>(foe, 1);
            }

            return;
        }

        ShackledPower? shackles = Creature.GetPower<ShackledPower>();
        if (shackles == null)
        {
            return;
        }

        await PowerCmd.Decrement(shackles);
        if (shackles.Amount > 0)
        {
            return;
        }

        _free = true;
        await PowerCmd.Remove(shackles);
        await ApplyStrength(2);
        if (_aim != null && _freeShot != null)
        {
            _aim.FollowUpState = _freeShot;
        }

        await CreatureCmd.TriggerAnim(Creature, "Free", 0.3f);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AnimState freed = AddClip(animator, null, "Free", "Idle2", loop: true);
        AddClip(animator, freed, "FreeHit", "Attack2");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class PhalanxSoldier : SolitaireMonster
{
    public override string SceneName => "phalanx";

    public override int MinInitialHp => Tough(78, 70);

    public override int MaxInitialHp => MinInitialHp;

    private int ThrustDamage => Deadly(12, 11);

    private int ShownThrust()
    {
        int allies = IsMutable ? OtherAllies().Count(creature => creature.Monster is PhalanxSoldier) : 0;
        return ThrustDamage + allies * 3;
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<PhalanxLinkPower>(Creature, 1);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            await RefreshAllyIntents();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState thrust = new("THRUST_MOVE", _ => Strike(ShownThrust(), sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(() => ShownThrust()));
        MoveState lockstep = new("LOCKSTEP_MOVE", Lockstep, new DefendIntent());
        thrust.FollowUpState = lockstep;
        lockstep.FollowUpState = thrust;
        return Chain(thrust, lockstep);
    }

    private async Task Lockstep(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        int extra = OtherAllies().Count(creature => creature.Monster is PhalanxSoldier);
        await GainBlock(16 + (extra * 8));
    }
}

public sealed class Gravestone : SolitaireMonster
{
    private const int SecondLife = 64;

    private bool _air;

    private MoveState? _rise;

    public override string SceneName => "gravestone";

    public override int MinInitialHp => Tough(84, 74);

    public override int MaxInitialHp => MinInitialHp;

    private int SmashDamage => Deadly(_air ? 14 : 10, _air ? 12 : 9);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<StoneShellPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState smash = new("SMASH_MOVE", Smash, new SingleAttackIntent(() => SmashDamage));
        MoveState petrify = new("PETRIFY_MOVE", Petrify, new DefendIntent());
        MoveState rise = new("RISE_MOVE", Rise, new DefendIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState airSmash = new("AIR_SMASH_MOVE", AirSmash, new SingleAttackIntent(() => SmashDamage));
        MoveState airGuard = new("AIR_GUARD_MOVE", AirGuard, new DefendIntent());
        smash.FollowUpState = petrify;
        petrify.FollowUpState = smash;
        rise.FollowUpState = airSmash;
        airSmash.FollowUpState = airGuard;
        airGuard.FollowUpState = airSmash;
        _rise = rise;
        return Chain(smash, petrify, rise, airSmash, airGuard);
    }

    internal async Task Crack()
    {
        await CreatureCmd.SetMaxHp(Creature, SecondLife);
        await CreatureCmd.SetCurrentHp(Creature, SecondLife);
        if (_rise != null)
        {
            SetMoveImmediate(_rise, true);
        }
    }

    private Task Smash(IReadOnlyList<Creature> targets) =>
        Strike(SmashDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");

    private async Task Petrify(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(14);
    }

    private async Task Rise(IReadOnlyList<Creature> targets)
    {
        _air = true;
        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Rise", 0.45f);
        await GainBlock(8);
    }

    private Task AirSmash(IReadOnlyList<Creature> targets) =>
        Strike(SmashDamage, animation: "RiseHit", sfx: "e_imp_blunt_n", effect: "common_hit_01");

    private async Task AirGuard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AnimState risen = AddClip(animator, null, "Rise", "Idle_2", loop: true);
        AddClip(animator, risen, "RiseHit", "Attack_2");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class LostColossus : SolitaireMonster
{
    public override string SceneName => "colossus";

    public override int MinInitialHp => Tough(210, 190);

    public override int MaxInitialHp => MinInitialHp;

    private int SlamDamage => Deadly(16, 14);

    private int StoneDamage => Deadly(13, 12);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slam = new("SLAM_MOVE", _ => Strike(SlamDamage, animation: "Attack", sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(SlamDamage));
        MoveState stone = new("STONE_MOVE", Stone, new SingleAttackIntent(StoneDamage), new DebuffIntent(false));
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent());
        slam.FollowUpState = stone;
        stone.FollowUpState = brace;
        brace.FollowUpState = slam;
        return Chain(slam, stone, brace);
    }

    private async Task Stone(IReadOnlyList<Creature> targets)
    {
        await Strike(StoneDamage, animation: "Skill", sfx: "e_imp_blunt_n", effect: "common_hit_01");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<StoneStunPower>(foe, 1);
        }
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(18);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        CreatureAnimator animator = Clips(controller, "Idle", "Attack", "Die");
        AddClip(animator, new AnimState("Idle", true), "Skill", "Skill");
        return animator;
    }
}

public sealed class JetMan : SolitaireMonster
{
    public override string SceneName => "jet";

    public override int MinInitialHp => Tough(168, 152);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(10, 9);

    private int BombDamage => Deadly(6, 5);

    private int DiveDamage => Deadly(18, 16);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState lift = new("LIFT_MOVE", Lift, new MultiAttackIntent(BombDamage, 2), new BuffIntent());
        MoveState dive = new("DIVE_MOVE", Dive, new SingleAttackIntent(DiveDamage));
        slash.FollowUpState = lift;
        lift.FollowUpState = dive;
        dive.FollowUpState = slash;
        return Chain(slash, lift, dive);
    }

    private async Task Lift(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_char_paratrooper");
        await CreatureCmd.TriggerAnim(Creature, "Lift", 0.35f);
        await ApplyPower<FlyPower>(Creature, 1);
        await Strike(BombDamage, 2, animation: "Lift", sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task Dive(IReadOnlyList<Creature> targets)
    {
        FlyPower? fly = Creature.GetPower<FlyPower>();
        if (fly != null)
        {
            await PowerCmd.Remove(fly);
        }

        await Strike(DiveDamage, animation: "Land", sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState ground = new("Idle", true);
        AnimState air = new("Move_01", true);
        CreatureAnimator animator = new(ground, controller);
        animator.AddAnyState("Idle", ground);
        animator.AddAnyState("Attack", new AnimState("Move_02", false) { NextState = ground });
        animator.AddAnyState("Lift", new AnimState("Start", false) { NextState = air });
        animator.AddAnyState("Land", new AnimState("Idle", false) { NextState = ground });
        animator.AddAnyState("Dead", new AnimState("Die_01", false));
        return animator;
    }
}
