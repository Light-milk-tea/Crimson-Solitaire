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

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class SnowDoe : SolitaireMonster
{
    public override string SceneName => "snow_doe";

    public override int MinInitialHp => Tough(184, 172) + Dread(16);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(8, 7);

    private bool Mourning => Creature.GetPower<SolitudePower>() != null;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            await PassSolitude();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Slash, new RepeatingAttackIntent(() => (decimal)SlashDamage, () => Mourning ? 2 : 1), new DebuffIntent(false));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent(), new DebuffIntent(false));
        MoveState flurry = new("FLURRY_MOVE", Flurry, new RepeatingAttackIntent(() => (decimal)SlashDamage, () => Mourning ? 3 : 2), new DebuffIntent(false));
        slash.FollowUpState = guard;
        guard.FollowUpState = flurry;
        flurry.FollowUpState = slash;
        return Chain(slash, guard, flurry);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(12);
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ColdPower.Inflict(foe, Creature, 1);
        }
    }

    private async Task Slash(IReadOnlyList<Creature> targets)
    {
        await Hit(SlashDamage, Mourning ? 2 : 1, "Attack");
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        await Hit(SlashDamage, Mourning ? 3 : 2, "Attack");
    }

    private async Task Hit(int damage, int hits, string animation)
    {
        await Strike(damage, hits, animation, Mourning ? 0.4f : 0.73f, "e_imp_sword_h", "icebrk_attack_01_hit", "icebrk_attack_01_start");
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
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
        // 收弓拔剑，只在同伴倒下时播一次。
        AddClip(animator, mourningIdle, "Mourn", "Skill");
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
            if (ally.Monster is FrostStag stag)
            {
                await stag.EnterMourningMoves();
            }
        }
    }
}

public sealed class FrostStag : SolitaireMonster
{
    private MoveState? _guard;

    private MoveState? _flurry;

    private MoveState? _mourningFlurry;

    public override string SceneName => "frost_stag";

    public override int MinInitialHp => Tough(176, 164) + Dread(16);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(8, 7);

    private int HornDamage => Deadly(7, 6);

    private bool Mourning => Creature.GetPower<SolitudePower>() != null;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<BreakthroughPower>(Creature, 1);
        await ApplyPower<IcebreakPower>(Creature, 100);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            await PassSolitude();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState guard = new("GUARD_MOVE", Guard, new SingleAttackIntent(() => HornDamage), new DefendIntent());
        MoveState flurry = new("FLURRY_MOVE", Flurry, new RepeatingAttackIntent(() => (decimal)SlashDamage, () => Mourning ? 3 : 2));
        MoveState mourningFlurry = new("MOURNING_FLURRY_MOVE", Flurry, new RepeatingAttackIntent(() => (decimal)SlashDamage, () => 3), new DebuffIntent(false))
        {
            MustPerformOnceBeforeTransitioning = true
        };
        guard.FollowUpState = flurry;
        flurry.FollowUpState = guard;
        mourningFlurry.FollowUpState = guard;
        _guard = guard;
        _flurry = flurry;
        _mourningFlurry = mourningFlurry;
        return Chain(guard, flurry, mourningFlurry);
    }

    internal async Task EnterMourningMoves()
    {
        if (_guard != null && _mourningFlurry != null)
        {
            _guard.FollowUpState = _mourningFlurry;
        }

        if (_mourningFlurry != null && _flurry != null && NextMove.Id == _flurry.Id)
        {
            SetMoveImmediate(_mourningFlurry, true);
            return;
        }

        await RefreshIntent();
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        await Strike(HornDamage, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit", startEffect: "icebrk_attack_01_start");
        PlayCast();
        await GainBlock(8);
    }

    private Task Flurry(IReadOnlyList<Creature> targets) => Hit(targets, Mourning ? 3 : 2);

    private async Task Hit(IReadOnlyList<Creature> targets, int hits)
    {
        if (BlockBelow(targets, BreakthroughPower.Threshold))
        {
            await Pierce(targets, SlashDamage, hits, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit");
        }
        else
        {
            await Strike(SlashDamage, hits, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit", startEffect: "icebrk_attack_01_start");
        }
        if (!Mourning)
        {
            return;
        }

        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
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
            await CreatureCmd.TriggerAnim(ally, "Mourn", 0f);
            if (ally.Monster is SolitaireMonster monster)
            {
                await monster.RefreshIntent();
            }
        }
    }
}
