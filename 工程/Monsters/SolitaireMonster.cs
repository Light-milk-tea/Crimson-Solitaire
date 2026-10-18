using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Vfx;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Monsters;

public abstract class SolitaireMonster : ModMonsterTemplate
{
    public int OpeningOffset { get; set; }

    public abstract string SceneName { get; }

    protected virtual string SceneDirectory => "res://CrimsonSolitaire/dark_age/scenes/creature_visuals/";

    protected virtual string DeathClip => "b_enemy_dead_n";

    protected virtual float AttackHitDelay => 0.35f;

    public override MonsterAssetProfile AssetProfile => new(SceneDirectory + SceneName + ".tscn");

    public override bool HasDeathSfx => false;

    protected static int Tough(int ascension, int normal) =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, ascension, normal);

    protected static int Deadly(int ascension, int normal) =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ascension, normal);

    protected int ActIndex
    {
        get
        {
            RunState? run = RunManager.Instance.DebugOnlyGetState();
            return run?.CurrentActIndex ?? 2;
        }
    }

    protected int ByAct(int act1, int act2, int act3) => ActIndex switch
    {
        0 => act1,
        1 => act2,
        _ => act3
    };

    protected Task Strike(int damage, int hits = 1, string animation = "Attack", float? hitDelay = null, string? sfx = null, string effect = "common_enemy_hit_01", string? startEffect = null, string? flightEffect = null)
    {
        if (startEffect != null)
        {
            SolitaireFx.PlayOn(Creature, startEffect);
        }

        float travelTime = hitDelay ?? AttackHitDelay;
        if (flightEffect != null)
        {
            Creature? victim = CombatState?.GetOpponentsOf(Creature).FirstOrDefault(creature => creature.IsAlive);
            if (victim != null)
            {
                SolitaireFx.Fly(Creature, victim, flightEffect, travelTime);
            }
        }

        AttackCommand attack = DamageCmd.Attack(damage);
        if (hits > 1)
        {
            attack = attack.WithHitCount(hits).OnlyPlayAnimOnce();
        }

        string? clip = sfx;
        string effectName = effect;
        attack = attack
            .FromMonster(this)
            .WithAttackerAnim(animation, hitDelay ?? AttackHitDelay, null)
            .WithHitFx(null, null, null)
            .WithHitVfxNode(target =>
            {
                SolitaireFx.PlayOn(target, effectName);
                return new Node2D();
            });
        if (clip != null)
        {
            attack = attack.BeforeDamage(() =>
            {
                SolitaireSfx.Play(clip);
                return Task.CompletedTask;
            });
        }

        return attack.Execute(null);
    }

    protected Task GainBlock(int amount) =>
        CreatureCmd.GainBlock(Creature, amount, ValueProp.Move, null, false);

    protected Task ApplyPower<TPower>(Creature target, int amount) where TPower : PowerModel =>
        PowerCmd.Apply<TPower>(new ThrowingPlayerChoiceContext(), target, amount, Creature, null, false);

    protected Task ApplyPower<TPower>(IEnumerable<Creature> targets, int amount) where TPower : PowerModel =>
        PowerCmd.Apply<TPower>(new ThrowingPlayerChoiceContext(), targets, amount, Creature, null, false);

    protected Task ApplyStrength(int amount) =>
        PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, amount, Creature, null, false);

    internal IReadOnlyList<Creature> OtherAllies()
    {
        if (!IsMutable)
        {
            return [];
        }

        return CombatState.GetTeammatesOf(Creature).Where(creature => creature.IsAlive && creature != Creature).ToList();
    }

    protected async Task GiveBlock(IEnumerable<Creature> creatures, int amount)
    {
        foreach (Creature creature in creatures)
        {
            if (creature.IsAlive)
            {
                await CreatureCmd.GainBlock(creature, amount, ValueProp.Move, null, false);
            }
        }
    }

    protected bool IsStrengthened =>
        IsMutable && (Creature.GetPower<StrengthPower>()?.Amount ?? 0) > 0;

    protected bool AnyOpponent(Func<Creature, bool> test) =>
        IsMutable && CombatState != null && CombatState.GetOpponentsOf(Creature).Any(test);

    protected MonsterMoveStateMachine Chain(MonsterState start, params MonsterState[] states)
    {
        List<MonsterState> all = [start];
        foreach (MonsterState state in states)
        {
            if (!all.Contains(state))
            {
                all.Add(state);
            }
        }

        MonsterState cursor = start;
        for (int i = 0; i < OpeningOffset; i++)
        {
            if (cursor is not MoveState move || move.FollowUpState == null)
            {
                break;
            }

            cursor = move.FollowUpState;
        }

        return new MonsterMoveStateMachine(all, cursor);
    }

    protected MonsterMoveStateMachine RandomCycle(string branchId, params MoveState[] moves)
    {
        RandomBranchState branch = new(branchId);
        foreach (MoveState move in moves)
        {
            branch.AddBranch(move, MoveRepeatType.CannotRepeat, 1f);
            move.FollowUpState = branch;
        }

        MoveState opening = moves[OpeningOffset % moves.Length];
        List<MonsterState> states = [.. moves, branch];
        return new MonsterMoveStateMachine(states, opening);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented)
        {
            SolitaireSfx.Play(DeathClip);
        }

        return base.AfterDeath(choiceContext, creature, wasRemovalPrevented, deathAnimLength);
    }
}
