using MegaCrit.Sts2.Core.Models;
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

    public override int MinInitialHp => Tough(ByAct(76, 76, 114), ByAct(72, 72, 106));

    public override int MaxInitialHp => Tough(ByAct(80, 80, 118), ByAct(76, 76, 110));

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Armor;

    private int CleaveDamage => Deadly(ByAct(11, 11, 17), ByAct(10, 10, 16));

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
        PlayCast();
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

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature != Creature || wasRemovalPrevented || CombatState == null)
        {
            return;
        }

        foreach (Creature ally in CombatState.GetTeammatesOf(Creature))
        {
            if (ally.IsAlive && ally.Monster is SarkazCaster caster)
            {
                caster.NoteWarriorDown();
            }
        }
    }
}

public sealed class SarkazCaster : SolitaireMonster
{
    public override string SceneName => "reunion_guerrilla_sarkaz_caster";

    protected override string SceneDirectory => "res://CrimsonSolitaire/chernobog/scenes/creature_visuals/";

    public override int MinInitialHp => Tough(ByAct(70, 70, 90), ByAct(66, 66, 84));

    public override int MaxInitialHp => Tough(ByAct(74, 74, 94), ByAct(70, 70, 88));

    public override DamageSfxType TakeDamageSfxType => DamageSfxType.Magic;

    private int ChannelBlock => Tough(ByAct(10, 10, 14), ByAct(8, 8, 12));

    private int SacrificeDamage => Deadly(ByAct(13, 13, 24), ByAct(12, 12, 22));

    private int EmpowerDamage => Deadly(ByAct(6, 6, 8), ByAct(5, 5, 7));

    private bool _empowered;

    private MoveState? _channel;

    private MoveState? _sacrifice;

    private MoveState? _empower;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<CasterArmorPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState channel = new("CHANNEL_MOVE", Channel, new DefendIntent());
        MoveState sacrifice = new("SACRIFICE_MOVE", Sacrifice, new SingleAttackIntent(SacrificeDamage))
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState empower = new("SACRIFICE_EMPOWER_MOVE", Sacrifice, new SingleAttackIntent(SacrificeDamage), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        channel.FollowUpState = sacrifice;
        sacrifice.FollowUpState = channel;
        empower.FollowUpState = channel;
        _channel = channel;
        _sacrifice = sacrifice;
        _empower = empower;
        return Chain(channel, sacrifice, empower);
    }

    private bool HasWarrior => OtherAllies().Any(ally => ally.Monster is SarkazWarrior);

    private void PointSacrifice()
    {
        if (_channel == null || _sacrifice == null || _empower == null)
        {
            return;
        }

        _channel.FollowUpState = HasWarrior ? _empower : _sacrifice;
    }

    internal void NoteWarriorDown()
    {
        if (IsPerformingMove || _sacrifice == null || NextMove.Id != "SACRIFICE_EMPOWER_MOVE")
        {
            return;
        }

        SetMoveImmediate(_sacrifice, true);
    }

    private async Task Channel(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        _empowered = true;
        SolitaireFx.PlayOn(Creature, "sotiwz_attack_02_start");
        await CreatureCmd.TriggerAnim(Creature, "Empower", 0.4f);
        await GainBlock(ChannelBlock);
        PointSacrifice();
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
            await RefreshAllyIntents();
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
