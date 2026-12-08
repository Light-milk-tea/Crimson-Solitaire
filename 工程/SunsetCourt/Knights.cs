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

    public override int MinInitialHp => FallenBand ? Tough(34, 31) : Tough(ByAct(48, 34, 86), ByAct(44, 30, 80));

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => FallenBand ? Deadly(8, 7) : Deadly(ByAct(9, 6, 15), ByAct(8, 5, 14));

    private int BashDamage => FallenBand ? Deadly(6, 5) : Deadly(ByAct(6, 4, 9), ByAct(5, 3, 8));

    private int HeavyDamage => SlashDamage + (FallenBand ? 5 : 4);

    private int GuardBlock => FallenBand ? 7 : ByAct(6, 8, 8);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new SingleAttackIntent(BashDamage), new DefendIntent());
        MoveState heavy = new("HEAVY_MOVE", _ => Strike(HeavyDamage, sfx: "e_imp_sword_h", effect: "common_hit_01"), new SingleAttackIntent(HeavyDamage));
        slash.FollowUpState = guard;
        guard.FollowUpState = heavy;
        heavy.FollowUpState = slash;
        return Chain(slash, guard, heavy);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        await Strike(BashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        PlayCast();
        await GainBlock(GuardBlock);
        await GiveBlock(OtherAllies(), 5);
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

    public override int MinInitialHp => FallenBand ? Tough(27, 24) : Tough(19, 17);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => FallenBand ? Deadly(7, 6) : Deadly(6, 5);

    private int PounceDamage => FallenBand ? Deadly(5, 4) : Deadly(4, 3);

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
        await GainBlock(5);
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
    private const int HowlHits = 3;

    public override string SceneName => "howling_apprentice";

    public override int MinInitialHp => Tough(68, 62);

    public override int MaxInitialHp => MinInitialHp;

    private int BashDamage => Deadly(11, 10);

    private int HowlDamage => Deadly(4, 3);

    private int ArmorTurns => 3;

    private MoveState? _bash;

    private MoveState? _guard;

    private MoveState? _guardLone;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<HowlingArmorPower>(Creature, ArmorTurns);
    }

    // 有同伴时给他们鼓劲，只剩自己就把力气留给自己。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState guardLone = new("GUARD_LONE_MOVE", Guard, new DefendIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        MoveState bash = new("BASH_MOVE", Bash, new SingleAttackIntent(BashDamage));
        MoveState howl = new("HOWL_MOVE", _ => Strike(HowlDamage, HowlHits, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new MultiAttackIntent(HowlDamage, HowlHits));
        bash.FollowUpState = guard;
        guard.FollowUpState = howl;
        guardLone.FollowUpState = howl;
        howl.FollowUpState = bash;
        _bash = bash;
        _guard = guard;
        _guardLone = guardLone;
        return Chain(bash, guard, guardLone, howl);
    }

    private async Task Bash(IReadOnlyList<Creature> targets)
    {
        await Strike(BashDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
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
        await GainBlock(8);
        IReadOnlyList<Creature> allies = OtherAllies();
        if (allies.Count == 0)
        {
            await ApplyStrength(2);
            return;
        }

        await ApplyPower<StrengthPower>(allies, 2);
        await RefreshAllyIntents();
    }
}

// 学徒和精锐共用的沸血打法：每次出手叠一层，满五层后换成两连斩。
public abstract class BloodboilFighter : SolitaireMonster
{
    protected bool Boiling => IsMutable && (Creature.GetPower<BloodboilPower>()?.Amount ?? 0) >= BloodboilPower.MaxStacks;

    protected MoveState? GuardState { get; set; }

    protected MoveState? FrenzyState { get; set; }

    protected async Task Heat()
    {
        BloodboilPower? boil = Creature.GetPower<BloodboilPower>();
        if (boil == null)
        {
            await ApplyPower<BloodboilPower>(Creature, 1);
            await ApplyStrength(1);
        }
        else if (boil.Amount < BloodboilPower.MaxStacks)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), boil, 1, Creature, null, false);
            await ApplyStrength(1);
        }

        Promote();
    }

    protected void Promote()
    {
        if (Boiling && GuardState != null && FrenzyState != null)
        {
            GuardState.FollowUpState = FrenzyState;
        }
    }
}

public sealed class BloodboilApprentice : BloodboilFighter
{
    public override string SceneName => "bloodboil_apprentice";

    public override int MinInitialHp => Tough(68, 62);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(12, 11);

    private int RendDamage => Deadly(9, 8);

    private int TwinDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Hit(SlashDamage, 1), new SingleAttackIntent(SlashDamage));
        MoveState rend = new("REND_MOVE", _ => Hit(RendDamage, 1), new SingleAttackIntent(RendDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState twin = new("TWIN_MOVE", _ => Hit(TwinDamage, 2), new MultiAttackIntent(TwinDamage, 2));
        slash.FollowUpState = rend;
        rend.FollowUpState = guard;
        guard.FollowUpState = slash;
        twin.FollowUpState = rend;
        GuardState = guard;
        FrenzyState = twin;
        return Chain(slash, rend, guard, twin);
    }

    private async Task Hit(int damage, int hits)
    {
        await Strike(damage, hits, sfx: "e_imp_sword_n", effect: "common_hit_01");
        await Heat();
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
        Promote();
    }
}

public sealed class BloodboilElite : BloodboilFighter
{
    public override string SceneName => "bloodboil_elite";

    public override int MinInitialHp => Tough(114, 106);

    public override int MaxInitialHp => Tough(120, 112);

    private int SlashDamage => Deadly(15, 14);

    private int RendDamage => Deadly(11, 10);

    private int FrenzyDamage => Deadly(10, 9);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Hit(SlashDamage), new SingleAttackIntent(SlashDamage));
        MoveState rend = new("REND_MOVE", _ => Hit(RendDamage), new SingleAttackIntent(RendDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState frenzy = new("FRENZY_MOVE", Frenzy, new MultiAttackIntent(FrenzyDamage, 2));
        slash.FollowUpState = rend;
        rend.FollowUpState = guard;
        guard.FollowUpState = slash;
        frenzy.FollowUpState = rend;
        GuardState = guard;
        FrenzyState = frenzy;
        return Chain(slash, rend, guard, frenzy);
    }

    private async Task Hit(int damage)
    {
        await Strike(damage, sfx: "e_imp_sword_h", effect: "common_hit_01");
        await Heat();
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(14);
        Promote();
    }

    private async Task Frenzy(IReadOnlyList<Creature> targets)
    {
        await Strike(FrenzyDamage, 2, "Frenzy", sfx: "e_imp_sword_h", effect: "common_hit_01");
        await Heat();
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Attack", false) { NextState = idle });
        AddClip(animator, idle, "Frenzy", "Skill");
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }
}
