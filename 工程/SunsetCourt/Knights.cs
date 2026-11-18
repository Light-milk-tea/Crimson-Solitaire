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

public sealed class NamelessKnight : SolitaireMonster
{
    public bool FallenBand { get; set; }

    public override string SceneName => "nameless_knight";

    public override int MinInitialHp => FallenBand ? Tough(52, 46) : Tough(34, 30);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => FallenBand ? Deadly(8, 7) : Deadly(6, 5);

    private int BashDamage => FallenBand ? Deadly(5, 4) : Deadly(4, 3);

    private int GuardBlock => FallenBand ? 12 : 8;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new SingleAttackIntent(BashDamage), new DefendIntent());
        slash.FollowUpState = guard;
        guard.FollowUpState = slash;
        return Chain(slash, guard);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        await Strike(BashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        PlayCast();
        await GainBlock(GuardBlock);
        await GiveBlock(OtherAllies(), FallenBand ? 8 : 5);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            HowlingApprentice.NoteAllies(Creature);
        }
    }
}

public sealed class TrainingPincerbeast : SolitaireMonster
{
    public bool FallenBand { get; set; }

    public override string SceneName => "training_pincerbeast";

    public override int MinInitialHp => FallenBand ? Tough(44, 38) : Tough(28, 24);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => FallenBand ? Deadly(9, 8) : Deadly(7, 6);

    private int PounceDamage => FallenBand ? Deadly(7, 6) : Deadly(5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        MoveState curl = new("CURL_MOVE", Curl, new DefendIntent(), new DebuffIntent(false));
        MoveState pounce = new("POUNCE_MOVE", _ => Strike(PounceDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(PounceDamage));
        bite.FollowUpState = curl;
        curl.FollowUpState = pounce;
        pounce.FollowUpState = bite;
        return Chain(bite, curl, pounce);
    }

    private async Task Curl(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(FallenBand ? 8 : 5);
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
        if (creature == Creature && !wasRemovalPrevented)
        {
            HowlingApprentice.NoteAllies(Creature);
        }
    }
}

public sealed class HowlingApprentice : SolitaireMonster
{
    public override string SceneName => "howling_apprentice";

    public override int MinInitialHp => Tough(90, 80);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(10, 9);

    private int ArmorTurns => 3;

    private MoveState? _bash;

    private MoveState? _guard;

    private MoveState? _guardLone;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<HowlingArmorPower>(Creature, ArmorTurns);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState guardLone = new("GUARD_LONE_MOVE", Guard, new DefendIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState bash = new("BASH_MOVE", Bash, new SingleAttackIntent(SlashDamage + 3));
        bash.FollowUpState = guard;
        guard.FollowUpState = bash;
        guardLone.FollowUpState = bash;
        _bash = bash;
        _guard = guard;
        _guardLone = guardLone;
        return Chain(bash, guard, guardLone);
    }

    private async Task Bash(IReadOnlyList<Creature> targets)
    {
        await Strike(SlashDamage + 3, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (_bash != null && _guard != null && _guardLone != null)
        {
            _bash.FollowUpState = OtherAllies().Any() ? _guard : _guardLone;
        }
    }

    internal static void NoteAllies(Creature fallen)
    {
        if (fallen.CombatState == null)
        {
            return;
        }

        foreach (Creature ally in fallen.CombatState.GetTeammatesOf(fallen))
        {
            if (ally.IsAlive && ally.Monster is HowlingApprentice howling)
            {
                howling.NoteAllyDown();
            }
        }
    }

    internal void NoteAllyDown()
    {
        if (IsPerformingMove || OtherAllies().Any() || _guardLone == null || NextMove.Id != "GUARD_MOVE")
        {
            return;
        }

        SetMoveImmediate(_guardLone, true);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
        foreach (Creature ally in OtherAllies())
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), ally, 1, Creature, null, false);
        }

        await RefreshAllyIntents();
    }
}

public sealed class BloodboilApprentice : SolitaireMonster
{
    public override string SceneName => "bloodboil_apprentice";

    public override int MinInitialHp => Tough(38, 34);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(6, 5);

    private bool Boiling => IsMutable && (Creature.GetPower<BloodboilPower>()?.Amount ?? 0) >= 5;

    private MoveState? _slash;

    private MoveState? _twin;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Slash, new SingleAttackIntent(SlashDamage));
        MoveState twin = new("TWIN_MOVE", Twin, new MultiAttackIntent(SlashDamage, 2));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        slash.FollowUpState = guard;
        twin.FollowUpState = guard;
        guard.FollowUpState = slash;
        _slash = slash;
        _twin = twin;
        return Chain(slash, guard, twin);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
        Promote();
    }

    private async Task Slash(IReadOnlyList<Creature> targets)
    {
        await Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        await Heat();
    }

    private async Task Twin(IReadOnlyList<Creature> targets)
    {
        await Strike(SlashDamage, 2, sfx: "e_imp_sword_n", effect: "common_hit_01");
        await Heat();
    }

    private async Task Heat()
    {
        BloodboilPower? boil = Creature.GetPower<BloodboilPower>();
        if (boil == null)
        {
            await ApplyPower<BloodboilPower>(Creature, 1);
            await ApplyStrength(1);
            Promote();
            return;
        }

        if (boil.Amount >= BloodboilPower.MaxStacks)
        {
            Promote();
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), boil, 1, Creature, null, false);
        await ApplyStrength(1);
        Promote();
    }

    private void Promote()
    {
        if (!Boiling || _slash == null || _twin == null)
        {
            return;
        }

        if (_twin.FollowUpState is MoveState guard)
        {
            guard.FollowUpState = _twin;
        }
    }
}

public sealed class BloodboilElite : SolitaireMonster
{
    public override string SceneName => "bloodboil_elite";

    public override int MinInitialHp => Tough(86, 78);

    public override int MaxInitialHp => Tough(92, 84);

    private int SlashDamage => Deadly(9, 8);

    private bool Boiling => IsMutable && (Creature.GetPower<BloodboilPower>()?.Amount ?? 0) >= 5;

    private MoveState? _guard;

    private MoveState? _frenzy;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Hit, new SingleAttackIntent(SlashDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState frenzy = new("FRENZY_MOVE", Frenzy, new MultiAttackIntent(SlashDamage, 2));
        slash.FollowUpState = guard;
        frenzy.FollowUpState = guard;
        guard.FollowUpState = slash;
        _guard = guard;
        _frenzy = frenzy;
        return Chain(slash, guard, frenzy);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(14);
        Promote();
    }

    private async Task Hit(IReadOnlyList<Creature> targets)
    {
        await Strike(SlashDamage, sfx: "e_imp_sword_h", effect: "common_hit_01");
        await Heat();
    }

    private async Task Frenzy(IReadOnlyList<Creature> targets)
    {
        await Strike(SlashDamage, 2, sfx: "e_imp_sword_h", effect: "common_hit_01");
        await Heat();
    }

    private async Task Heat()
    {
        BloodboilPower? boil = Creature.GetPower<BloodboilPower>();
        if (boil == null)
        {
            await ApplyPower<BloodboilPower>(Creature, 1);
            await ApplyStrength(2);
            Promote();
            return;
        }

        if (boil.Amount >= BloodboilPower.MaxStacks)
        {
            Promote();
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), boil, 1, Creature, null, false);
        await ApplyStrength(2);
        Promote();
    }

    private void Promote()
    {
        if (!Boiling || _guard == null || _frenzy == null)
        {
            return;
        }

        _guard.FollowUpState = _frenzy;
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
}
