using MegaCrit.Sts2.Core.Models;
using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class WinterHound : SolitaireMonster
{
    public override string SceneName => "winter_hound";

    public override int MinInitialHp => Tough(23, 21);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => Deadly(7, 6);

    private int PounceDamage => Deadly(7, 6);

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

// 装填时把意图亮出来：这回合打掉他足够的血，炮弹就只剩一半威力。
public sealed class MortarGunner : SolitaireMonster
{
    private const int Steady = 12;

    public override string SceneName => "mortar_gunner";

    public override int MinInitialHp => Tough(68, 62);

    public override int MaxInitialHp => MinInitialHp;

    private int ShellDamage => ChargePower.Scale(this, Deadly(20, 18));

    private int PistolDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState load = new("LOAD_MOVE", Load, new BuffIntent());
        MoveState shell = new("SHELL_MOVE", Shell, new SingleAttackIntent(() => ShellDamage), new DebuffIntent(false));
        MoveState pistol = new("PISTOL_MOVE", _ => Strike(PistolDamage, sfx: "e_imp_mortar_n", effect: "mortar_attack_01_hit"), new SingleAttackIntent(PistolDamage));
        load.FollowUpState = shell;
        shell.FollowUpState = pistol;
        pistol.FollowUpState = load;
        return Chain(load, shell, pistol);
    }

    private async Task Load(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_atk_mortar_n");
        BodyMotion.Cast(Creature);
        await ApplyPower<ChargePower>(Creature, Steady);
    }

    private async Task Shell(IReadOnlyList<Creature> targets)
    {
        await Strike(ShellDamage, sfx: "e_imp_mortar_n", effect: "mortar_attack_01_hit", startEffect: "mortar_attack_01_start", flightEffect: "mortar_attack_01_trail");
        await ChargePower.Spend(Creature);
        await ApplyPower<WeakPower>(targets.Where(creature => creature.IsAlive).ToList(), 1);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        Clips(controller, "Idle_1", "Attack", "Die");
}

public sealed class GhostLeader : SolitaireMonster
{
    public override string SceneName => "ghost_leader";

    public override int MinInitialHp => Tough(ByAct(56, 70, 140), ByAct(50, 62, 130));

    public override int MaxInitialHp => MinInitialHp;

    private int SlipDamage => Deadly(ByAct(8, 8, 16), ByAct(7, 7, 15));

    private int LungeDamage => SlipDamage + ByAct(3, 4, 6);

    private MoveState? _lunge;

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
        MoveState lunge = new("LUNGE_MOVE", Lunge, new SingleAttackIntent(LungeDamage));
        MoveState fade = new("FADE_MOVE", Fade, new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState step = new("STEP_MOVE", Step, new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        slip.FollowUpState = lunge;
        lunge.FollowUpState = fade;
        fade.FollowUpState = slip;
        step.FollowUpState = slip;
        _lunge = lunge;
        _fade = fade;
        _step = step;
        return Chain(slip, lunge, fade, step);
    }

    private async Task Slip(IReadOnlyList<Creature> targets)
    {
        await ClearVanish();
        await CreatureCmd.TriggerAnim(Creature, "Attack", AttackHitDelay);
        SolitaireSfx.Play("e_imp_sword_n");
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), targets, SlipDamage, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move | MegaCrit.Sts2.Core.ValueProps.ValueProp.Unblockable, Creature);
    }

    private async Task Lunge(IReadOnlyList<Creature> targets)
    {
        await Strike(LungeDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        if (_lunge != null && _fade != null && _step != null)
        {
            _lunge.FollowUpState = OtherAllies().Any() ? _fade : _step;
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
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, ByAct(1, 2, 2), Creature, null, false);
        }

        await RefreshAllyIntents();
    }

    private async Task Step(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyPower<BladeDancePower>(Creature, 1);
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

    public override int MinInitialHp => Tough(88, 82);

    public override int MaxInitialHp => MinInitialHp;

    private int FlurryDamage => Deadly(9, 8);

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

// 囚犯的束带颜色就是禁锢的进度：灰色锁着，橙色松了一环，红色完全挣脱。
public abstract class ShackledMonster : SolitaireMonster
{
    private int _stage;

    protected bool Free => _stage >= 2;

    protected virtual int Shackles => 2;

    // 依次是灰、橙、红三种颜色的动作名。
    protected abstract (string Idle, string Attack, string Die)[] Looks { get; }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ShackledPower>(Creature, Shackles);
    }

    // 每次出手挣松一环，返回锁链是不是已经断了。
    protected async Task<bool> Loosen()
    {
        ShackledPower? shackles = Creature.GetPower<ShackledPower>();
        if (Free || shackles == null)
        {
            return true;
        }

        _stage = 1;
        if (shackles.Amount > 1)
        {
            await PowerCmd.Decrement(shackles);
            return false;
        }

        await PowerCmd.Remove(shackles);
        return true;
    }

    protected async Task BreakChains()
    {
        if (Free)
        {
            return;
        }

        _stage = 2;
        ShackledPower? shackles = Creature.GetPower<ShackledPower>();
        if (shackles != null)
        {
            await PowerCmd.Remove(shackles);
        }

        SolitaireSfx.Play("e_skill_buff");
        await CreatureCmd.TriggerAnim(Creature, "Free", 0.3f);
        BodyMotion.Cast(Creature);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        (string Idle, string Attack, string Die)[] looks = Looks;
        AnimState[] idles = looks.Select(look => new AnimState(look.Idle, true)).ToArray();
        CreatureAnimator animator = new(idles[0], controller);
        for (int i = looks.Length - 1; i >= 0; i--)
        {
            int stage = i;
            animator.AddAnyState("Idle", idles[i], () => _stage >= stage);
            animator.AddAnyState("Attack", new AnimState(looks[i].Attack, false) { NextState = idles[i] }, () => _stage >= stage);
            animator.AddAnyState("Dead", new AnimState(looks[i].Die, false), () => _stage >= stage);
        }

        animator.AddAnyState("Free", idles[^1]);
        return animator;
    }
}

public sealed class ShackledPrisoner : ShackledMonster
{
    // 单独站场时血量和拳头都更重。
    public bool Alone { get; set; }

    public override string SceneName => "prisoner";

    public override int MinInitialHp => Alone ? Tough(112, 106) : Tough(48, 44);

    public override int MaxInitialHp => MinInitialHp;

    private int JabDamage => Alone ? Deadly(18, 17) : Deadly(10, 9);

    private int ShoveDamage => Alone ? Deadly(14, 13) : Deadly(8, 7);

    private int RiotDamage => Alone ? Deadly(12, 11) : Deadly(7, 6);

    // 这具骨骼的颜色顺序和别的囚犯相反，不带数字的那套是红色。
    protected override (string Idle, string Attack, string Die)[] Looks =>
        [("Idle3", "Attack3", "Die3"), ("Idle2", "Attack2", "Die2"), ("Idle", "Attack", "Die")];

    // 前两下是在挣锁链，挣脱以后就停不下来了。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState jab = new("JAB_MOVE", Jab, new SingleAttackIntent(JabDamage));
        MoveState shove = new("SHOVE_MOVE", Shove, new SingleAttackIntent(ShoveDamage), new DebuffIntent(false));
        MoveState free = new("BREAK_MOVE", BreakFree, new BuffIntent());
        MoveState riot = new("RIOT_MOVE", _ => Strike(RiotDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new MultiAttackIntent(RiotDamage, 2));
        jab.FollowUpState = shove;
        shove.FollowUpState = free;
        free.FollowUpState = riot;
        riot.FollowUpState = riot;
        return Chain(jab, shove, free, riot);
    }

    private async Task Jab(IReadOnlyList<Creature> targets)
    {
        await Loosen();
        await Strike(JabDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
    }

    private async Task Shove(IReadOnlyList<Creature> targets)
    {
        await Loosen();
        await Strike(ShoveDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await ApplyPower<FrailPower>(targets.Where(creature => creature.IsAlive).ToList(), 2);
    }

    private async Task BreakFree(IReadOnlyList<Creature> targets)
    {
        await BreakChains();
        await ApplyStrength(3);
    }
}

public sealed class ArcherPrisoner : ShackledMonster
{
    // 单独站场时血更厚，箭更重。
    public bool Alone { get; set; }

    public override string SceneName => "archer_prisoner";

    public override int MinInitialHp => Alone ? Tough(118, 110) : Tough(90, 82);

    public override int MaxInitialHp => MinInitialHp;

    private int ShotDamage => Alone ? Deadly(18, 16) : Deadly(13, 12);

    private int FreeShotDamage => Alone ? Deadly(21, 19) : Deadly(16, 14);

    private int VolleyDamage => Alone ? Deadly(7, 6) : Deadly(6, 5);

    protected override (string Idle, string Attack, string Die)[] Looks =>
        [("Idle", "Attack", "Die"), ("Idle2", "Attack2", "Die2"), ("Idle3", "Attack3", "Die3")];

    // 锁着的时候一箭一箭地射，挣脱以后重箭和连射轮着来。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState shot = new("SHOT_MOVE", Shot, new SingleAttackIntent(ShotDamage));
        MoveState shotAgain = new("SHOT_AGAIN_MOVE", Shot, new SingleAttackIntent(ShotDamage));
        MoveState aim = new("AIM_MOVE", Aim, new DefendIntent(), new BuffIntent());
        MoveState freeShot = new("FREE_SHOT_MOVE", FreeShot, new SingleAttackIntent(FreeShotDamage), new DebuffIntent(false));
        MoveState volley = new("VOLLEY_MOVE", _ => Strike(VolleyDamage, 3, sfx: "e_imp_arrow_n", effect: "common_hit_01"), new MultiAttackIntent(VolleyDamage, 3));
        shot.FollowUpState = shotAgain;
        shotAgain.FollowUpState = aim;
        aim.FollowUpState = freeShot;
        freeShot.FollowUpState = volley;
        volley.FollowUpState = freeShot;
        return Chain(shot, shotAgain, aim, freeShot, volley);
    }

    private async Task Shot(IReadOnlyList<Creature> targets)
    {
        await Loosen();
        await Strike(ShotDamage, sfx: "e_imp_arrow_n", effect: "common_hit_01");
    }

    private async Task Aim(IReadOnlyList<Creature> targets)
    {
        await BreakChains();
        SolitaireSfx.Play("e_atk_arrow_n");
        await GainBlock(8);
        await ApplyStrength(2);
    }

    private async Task FreeShot(IReadOnlyList<Creature> targets)
    {
        await Strike(FreeShotDamage, sfx: "e_imp_arrow_n", effect: "common_hit_01");
        await ApplyPower<WeakPower>(targets.Where(creature => creature.IsAlive).ToList(), 1);
    }
}

public sealed class PhalanxSoldier : SolitaireMonster
{
    // 单独站场时没有同伴分担，血量和突刺都更高。
    public bool Alone { get; set; }

    public override string SceneName => "phalanx";

    public override int MinInitialHp => Alone ? Tough(96, 88) : Tough(60, 54);

    public override int MaxInitialHp => MinInitialHp;

    private int ThrustDamage => Alone ? Deadly(18, 17) : Deadly(13, 12);

    private int AdvanceDamage => Alone ? Deadly(10, 9) : Deadly(6, 5);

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
        MoveState advance = new("ADVANCE_MOVE", _ => Strike(AdvanceDamage, 2, sfx: "e_imp_sword_n", effect: "common_hit_01"), new MultiAttackIntent(AdvanceDamage, 2));
        lockstep.FollowUpState = advance;
        advance.FollowUpState = thrust;
        return Chain(thrust, lockstep, advance);
    }

    private async Task Lockstep(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        int extra = OtherAllies().Count(creature => creature.Monster is PhalanxSoldier);
        await GainBlock((Alone ? 14 : 8) + (extra * 3));
    }
}

public sealed class Gravestone : SolitaireMonster
{
    // 第一幕事件里的石像年头久了，风化得厉害。
    public bool Weathered { get; set; }

    private int SecondLife => Weathered ? 30 : 72;

    private bool _air;

    private MoveState? _rise;

    public override string SceneName => "gravestone";

    public override int MinInitialHp => Weathered ? Tough(56, 52) : Tough(100, 92);

    public override int MaxInitialHp => MinInitialHp;

    private int SmashDamage => Weathered ? Deadly(_air ? 18 : 14, _air ? 16 : 13) : Deadly(_air ? 28 : 23, _air ? 26 : 21);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<StoneShellPower>(Creature, 1);
    }

    private int RubbleDamage => Weathered ? Deadly(8, 7) : Deadly(13, 12);

    private int QuakeDamage => Weathered ? Deadly(5, 4) : Deadly(9, 8);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState smash = new("SMASH_MOVE", Smash, new SingleAttackIntent(() => SmashDamage));
        MoveState rubble = new("RUBBLE_MOVE", Rubble, new SingleAttackIntent(RubbleDamage), new StatusIntent(2));
        MoveState petrify = new("PETRIFY_MOVE", Petrify, new DefendIntent());
        MoveState rise = new("RISE_MOVE", Rise, new DefendIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState airSmash = new("AIR_SMASH_MOVE", AirSmash, new SingleAttackIntent(() => SmashDamage));
        MoveState quake = new("QUAKE_MOVE", _ => Strike(QuakeDamage, 3, animation: "RiseHit", sfx: "e_imp_blunt_n", effect: "common_hit_01"), new MultiAttackIntent(QuakeDamage, 3));
        MoveState airGuard = new("AIR_GUARD_MOVE", AirGuard, new DefendIntent(), new BuffIntent());
        smash.FollowUpState = rubble;
        rubble.FollowUpState = petrify;
        petrify.FollowUpState = smash;
        rise.FollowUpState = airSmash;
        airSmash.FollowUpState = quake;
        quake.FollowUpState = airGuard;
        airGuard.FollowUpState = airSmash;
        _rise = rise;
        return Chain(smash, rubble, petrify, rise, airSmash, quake, airGuard);
    }

    private async Task Rubble(IReadOnlyList<Creature> targets)
    {
        await Strike(RubbleDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (Creature.IsAlive)
        {
            await CardPileCmd.AddToCombatAndPreview<Debris>(targets.Where(creature => creature.IsAlive), PileType.Discard, 2, null, CardPilePosition.Bottom);
        }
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
        await GainBlock(Weathered ? 7 : 14);
    }

    private async Task Rise(IReadOnlyList<Creature> targets)
    {
        _air = true;
        SolitaireSfx.Play("e_skill_buff");
        BodyMotion.Hover(Creature, 0f, 140f, 0.8f);
        await CreatureCmd.TriggerAnim(Creature, "Rise", 0.45f);
        await GainBlock(8);
    }

    private Task AirSmash(IReadOnlyList<Creature> targets) =>
        Strike(SmashDamage, animation: "RiseHit", sfx: "e_imp_blunt_n", effect: "common_hit_01");

    private async Task AirGuard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(Weathered ? 6 : 10);
        await ApplyStrength(Weathered ? 1 : 2);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AnimState risen = AddClip(animator, null, "Rise", "Idle_2", loop: true);
        AddClip(animator, risen, "RiseHit", "Attack_2");
        animator.AddAnyState("Dead", new AnimState("Die_2", false), () => _air);
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class LostColossus : SolitaireMonster
{
    private const int Footing = 24;

    public override string SceneName => "colossus";

    public override int MinInitialHp => Tough(235, 220) + Dread(20);

    public override int MaxInitialHp => MinInitialHp;

    private int SlamDamage => Deadly(18, 16);

    private int StoneDamage => Deadly(14, 13);

    private int CrushDamage => ChargePower.Scale(this, Deadly(34, 30));

    private MoveState? _slam;

    private MoveState? _stone;

    private MoveState? _boulder;

    // 四拍一轮：踏、投石（限出牌）、蓄力、碾压。蓄力那回合打够血就能把碾压砍半。
    // 半血后投石和蓄力并成一拍：要砍半碾压，就得只用三张牌打够血。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slam = new("SLAM_MOVE", Slam, new SingleAttackIntent(SlamDamage));
        MoveState stone = new("STONE_MOVE", Stone, new SingleAttackIntent(StoneDamage), new DebuffIntent(true));
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent(), new BuffIntent());
        MoveState crush = new("CRUSH_MOVE", Crush, new SingleAttackIntent(() => CrushDamage));
        MoveState boulder = new("BOULDER_MOVE", Boulder, new SingleAttackIntent(StoneDamage), new DebuffIntent(true), new BuffIntent());
        slam.FollowUpState = stone;
        stone.FollowUpState = brace;
        brace.FollowUpState = crush;
        boulder.FollowUpState = crush;
        crush.FollowUpState = slam;
        _slam = slam;
        _stone = stone;
        _boulder = boulder;
        return Chain(slam, stone, brace, crush, boulder);
    }

    private async Task Slam(IReadOnlyList<Creature> targets)
    {
        await Strike(SlamDamage, animation: "Attack", sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (_slam != null)
        {
            _slam.FollowUpState = Wounded ? _boulder : _stone;
        }
    }

    private async Task Boulder(IReadOnlyList<Creature> targets)
    {
        await Stone(targets);
        await ApplyPower<ChargePower>(Creature, Footing);
    }

    private async Task Stone(IReadOnlyList<Creature> targets)
    {
        await Strike(StoneDamage, animation: "Skill", sfx: "e_imp_blunt_n", flightEffect: "rockman_skill_01_trail", effect: "rockman_skill_01_hit");
        await ApplyPower<StoneStunPower>(targets.Where(creature => creature.IsAlive).ToList(), 3);
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(12);
        await ApplyPower<ChargePower>(Creature, Footing);
    }

    private async Task Crush(IReadOnlyList<Creature> targets)
    {
        await Strike(CrushDamage, animation: "Attack", sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await ChargePower.Spend(Creature);
        await ApplyStrength(2);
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

    public override int MinInitialHp => Tough(200, 185) + Dread(20);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(14, 12);

    private int BombDamage => Deadly(7, 6);

    private int StrafeDamage => Deadly(8, 7);

    private bool _aloft;

    private int DiveDamage => Deadly(26, 23);

    private MoveState? _dive;

    private MoveState? _crash;

    private MoveState? _strafe;

    private MoveState? _slash;

    private MoveState? _lift;

    // 四拍一轮：划砍、升空、俯冲、扫射。半血后不再落地，升空和俯冲来回换，完全挡住俯冲才能把它打下来。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState lift = new("LIFT_MOVE", Lift, new MultiAttackIntent(BombDamage, 2), new BuffIntent());
        MoveState dive = new("DIVE_MOVE", Dive, new SingleAttackIntent(DiveDamage));
        MoveState crash = new("CRASH_MOVE", _ => Task.CompletedTask, new StunIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState strafe = new("STRAFE_MOVE", Strafe, new MultiAttackIntent(StrafeDamage, 2), new DebuffIntent(false));
        slash.FollowUpState = lift;
        lift.FollowUpState = dive;
        dive.FollowUpState = strafe;
        crash.FollowUpState = strafe;
        strafe.FollowUpState = slash;
        _dive = dive;
        _crash = crash;
        _strafe = strafe;
        _slash = slash;
        _lift = lift;
        return Chain(slash, lift, dive, crash, strafe);
    }

    private async Task Strafe(IReadOnlyList<Creature> targets)
    {
        await Strike(StrafeDamage, 2, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit");
        await ApplyPower<VulnerablePower>(targets.Where(creature => creature.IsAlive).ToList(), 1);
        await ApplyStrength(1);
        if (_strafe != null)
        {
            _strafe.FollowUpState = Wounded ? _lift : _slash;
        }
    }

    private async Task Lift(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_char_paratrooper");
        _aloft = true;
        BodyMotion.Hover(Creature, 245f, 140f, 1.2f);
        await CreatureCmd.TriggerAnim(Creature, "Lift", 1.1f);
        await ApplyPower<FlyPower>(Creature, 1);
        // 没有叫 Bomb 的动作，投弹时保持悬停，不会被拉回地面姿势。
        await Strike(BombDamage, 2, animation: "Bomb", hitDelay: 0.25f, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit");
    }

    private async Task Dive(IReadOnlyList<Creature> targets)
    {
        FlyPower? fly = Creature.GetPower<FlyPower>();
        if (fly != null)
        {
            await PowerCmd.Remove(fly);
        }

        _aloft = false;
        BodyMotion.Hover(Creature, 0f, 0f, 0.7f);
        int before = targets.Sum(creature => creature.CurrentHp);
        await Strike(DiveDamage, animation: "Land", sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (_dive != null && _crash != null && _strafe != null)
        {
            _dive.FollowUpState = targets.Sum(creature => creature.CurrentHp) >= before ? _crash : Wounded ? _lift : _strafe;
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState ground = new("Idle", true);
        AnimState air = new("Move_02", true);
        CreatureAnimator animator = new(ground, controller);
        animator.AddAnyState("Idle", ground);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = ground });
        animator.AddAnyState("Lift", new AnimState("Take off", false) { NextState = air });
        animator.AddAnyState("Land", new AnimState("Land", false) { NextState = ground });
        animator.AddAnyState("Dead", new AnimState("Die_02", false), () => _aloft);
        animator.AddAnyState("Dead", new AnimState("Die_01", false));
        return animator;
    }
}
