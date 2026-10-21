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

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class SnowDoe : SolitaireMonster
{
    public override string SceneName => "snow_doe";

    public override int MinInitialHp => Tough(120, 110);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(8, 7);

    private bool Mourning => Creature.GetPower<SolitudePower>() != null;

    private int ShownSlash
    {
        get
        {
            int damage = SlashDamage;
            if (Mourning && AnyOpponent(ColdPower.IsFrozen))
            {
                damage *= 2;
            }

            return damage;
        }
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            await PassSolitude();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Slash, new RepeatingAttackIntent(() => (decimal)ShownSlash, () => Mourning ? 2 : 1), new DebuffIntent(false));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState flurry = new("FLURRY_MOVE", Flurry, new RepeatingAttackIntent(() => (decimal)ShownSlash, () => Mourning ? 3 : 2), new DebuffIntent(false));
        slash.FollowUpState = guard;
        guard.FollowUpState = flurry;
        flurry.FollowUpState = slash;
        return Chain(slash, guard, flurry);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(12);
    }

    private async Task Slash(IReadOnlyList<Creature> targets)
    {
        await Hit(ShownSlash, Mourning ? 2 : 1, "Attack");
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        await Hit(ShownSlash, Mourning ? 3 : 2, "Attack");
    }

    private async Task Hit(int damage, int hits, string animation)
    {
        await Strike(damage, hits, animation, 0.4f, "e_imp_sword_h", "icebrk_attack_01_hit", "icebrk_attack_01_start");
        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await ColdPower.Inflict(foe, Creature, 1);
        }
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle01", true);
        AnimState mourningIdle = new("Idle02", true);
        AnimState attack = new("Attack01", false) { NextState = idle };
        AnimState mourningAttack = new("Attack02", false) { NextState = mourningIdle };
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", mourningIdle, () => Mourning);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", mourningAttack, () => Mourning);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Dead", new AnimState("Die02", false), () => Mourning);
        animator.AddAnyState("Dead", new AnimState("Die01", false));
        return animator;
    }

    private async Task PassSolitude()
    {
        foreach (Creature ally in OtherAllies())
        {
            if (ally.Monster is not FrostStag || ally.GetPower<SolitudePower>() != null)
            {
                continue;
            }

            await ApplyPower<SolitudePower>(ally, 1);
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, 4, Creature, null, false);
        }
    }
}

public sealed class FrostStag : SolitaireMonster
{
    public override string SceneName => "frost_stag";

    public override int MinInitialHp => Tough(112, 104);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(8, 7);

    private bool Mourning => Creature.GetPower<SolitudePower>() != null;

    private int ShownSlash => AnyOpponent(ColdPower.IsFrozen) ? SlashDamage * 2 : SlashDamage;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            await PassSolitude();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState brace = new("BRACE_MOVE", Guard, new DefendIntent());
        MoveState flurry = new("FLURRY_MOVE", Flurry, new RepeatingAttackIntent(() => (decimal)ShownSlash, () => Mourning ? 3 : 2));
        guard.FollowUpState = brace;
        brace.FollowUpState = flurry;
        flurry.FollowUpState = guard;
        return Chain(guard, brace, flurry);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(12);
    }

    private Task Flurry(IReadOnlyList<Creature> targets) => Hit(Mourning ? 3 : 2);

    private async Task Hit(int hits)
    {
        await Strike(ShownSlash, hits, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit", startEffect: "icebrk_attack_01_start");
        if (!Mourning)
        {
            return;
        }

        foreach (Creature foe in CombatState.GetOpponentsOf(Creature).Where(creature => creature.IsAlive))
        {
            await ColdPower.Inflict(foe, Creature, 1);
        }
    }

    private async Task PassSolitude()
    {
        foreach (Creature ally in OtherAllies())
        {
            if (ally.Monster is not SnowDoe || ally.GetPower<SolitudePower>() != null)
            {
                continue;
            }

            await ApplyPower<SolitudePower>(ally, 1);
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, 4, Creature, null, false);
            await CreatureCmd.TriggerAnim(ally, "Idle", 0f);
        }
    }
}
