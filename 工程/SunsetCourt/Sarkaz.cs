using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using Godot;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class SarkazWarrior : SolitaireMonster
{
    private bool _empowered;

    public override string SceneName => "reunion_guerrilla_sarkaz_warrior";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    protected override float AttackHitDelay => _empowered ? 0.95f : 0.55f;

    public override int MinInitialHp => Tough(76, 72);

    public override int MaxInitialHp => Tough(80, 76);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int CleaveDamage => Deadly(11, 10);

    private int GuardBlock => Tough(12, 10);

    internal bool IsEmpowered => _empowered;

    internal async Task ShowEmpowered()
    {
        _empowered = true;
        SolitaireFx.PlayOn(Creature, "sotidm_skill_01_start");
        await CreatureCmd.TriggerAnim(Creature, "Empower", 0.4f);
    }

    internal void ShowNormal() => _empowered = false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cleave = new("CLEAVE_MOVE", Cleave, new SingleAttackIntent(CleaveDamage));
        MoveState cleaveAgain = new("CLEAVE_MOVE_2", Cleave, new SingleAttackIntent(CleaveDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new BuffIntent(), new DefendIntent());
        cleave.FollowUpState = cleaveAgain;
        cleaveAgain.FollowUpState = guard;
        guard.FollowUpState = cleave;
        return Chain(cleave, cleave, cleaveAgain, guard);
    }

    private Task Cleave(IReadOnlyList<Creature> targets)
    {
        if (_empowered)
        {
            return Strike(CleaveDamage, hitDelay: 0.95f, sfx: "e_imp_katar_n", effect: "sotidm_attack_01_hit", startEffect: "sotidm_skill_01_start");
        }

        return Strike(CleaveDamage, hitDelay: 0.55f, sfx: "e_imp_katar_n", effect: "sotidm_attack_01_hit");
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(2);
        await GainBlock(GuardBlock);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        AnimState empoweredIdle = new("Idle_2", true);
        AnimState attack = new("Attack", false) { NextState = idle };
        AnimState empoweredAttack = new("Attack_2", false) { NextState = idle };
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", empoweredIdle, () => _empowered);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Empower", empoweredIdle);
        animator.AddAnyState("Attack", empoweredAttack, () => _empowered);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Dead", new AnimState("Die_2", false), () => _empowered);
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}

public sealed class SarkazCaster : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_sarkaz_caster";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(70, 66);

    public override int MaxInitialHp => Tough(74, 70);

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

    private int ChannelBlock => Tough(10, 8);

    private int SacrificeDamage => Deadly(13, 12);

    private int EmpowerDamage => Deadly(6, 5);

    private bool _empowered;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState channel = new("CHANNEL_MOVE", Channel, new DefendIntent());
        MoveState sacrifice = new("SACRIFICE_MOVE", Sacrifice, new SingleAttackIntent(SacrificeDamage), new BuffIntent());
        channel.FollowUpState = sacrifice;
        sacrifice.FollowUpState = channel;
        return Chain(channel, channel, sacrifice);
    }

    private async Task Channel(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        _empowered = true;
        SolitaireFx.PlayOn(Creature, "sotiwz_attack_02_start");
        await CreatureCmd.TriggerAnim(Creature, "Empower", 0.4f);
        await GainBlock(ChannelBlock);
    }

    private async Task Sacrifice(IReadOnlyList<Creature> targets)
    {
        string flash = _empowered ? "sotiwz_attack_02_start" : "sotiwz_attack_01_start";
        SolitaireFx.PlayOn(Creature, flash);
        AttackCommand attack = DamageCmd.Attack(SacrificeDamage)
            .FromMonster(this)
            .WithNoAttackerAnim()
            .WithWaitBeforeHit(0.3f, 0.5f)
            .WithHitFx(null, null, null)
            .WithHitVfxNode(target =>
            {
                SolitaireFx.PlayOn(target, "common_magic_hit_01_m");
                return new Node2D();
            })
            .BeforeDamage(() =>
            {
                SolitaireSfx.Play("e_imp_magic_m");
                return Task.CompletedTask;
            });
        await attack.Execute(null);
        _empowered = false;
        await CreatureCmd.TriggerAnim(Creature, "Idle", 0f);
        if (Creature.IsDead)
        {
            return;
        }

        List<Creature> warriors = OtherAllies().Where(ally => ally.Monster is SarkazWarrior).ToList();
        if (warriors.Count > 0)
        {
            await ApplyPower<SarkazEmpowerPower>(warriors, EmpowerDamage);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        AnimState empoweredIdle = new("Idle_2", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", empoweredIdle, () => _empowered);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Empower", empoweredIdle);
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
