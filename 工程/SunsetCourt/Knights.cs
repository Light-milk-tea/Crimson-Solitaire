using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class NamelessKnight : SolitaireMonster
{
    public override string SceneName => "nameless_knight";

    public override int MinInitialHp => Tough(34, 30);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(6, 5);

    private int GuardBlock => 8;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState guard = new("GUARD_MOVE", _ => Guard(), new DefendIntent());
        MoveState brace = new("BRACE_MOVE", _ => Guard(), new DefendIntent());
        guard.FollowUpState = brace;
        brace.FollowUpState = slash;
        slash.FollowUpState = guard;
        return Chain(guard, brace, slash);
    }

    private async Task Guard()
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(GuardBlock);
        await GiveBlock(OtherAllies(), 5);
    }
}

public sealed class TrainingPincerbeast : SolitaireMonster
{
    public override string SceneName => "training_pincerbeast";

    public override int MinInitialHp => Tough(28, 24);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => Deadly(7, 6);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState curl = new("CURL_MOVE", Curl, new DefendIntent());
        MoveState stalk = new("STALK_MOVE", Curl, new DefendIntent());
        MoveState bite = new("BITE_MOVE", _ => Strike(BiteDamage, sfx: "e_imp_general_w", effect: "common_enemy_hit_01"), new SingleAttackIntent(BiteDamage));
        curl.FollowUpState = stalk;
        stalk.FollowUpState = bite;
        bite.FollowUpState = curl;
        return Chain(curl, stalk, bite);
    }

    private async Task Curl(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(6);
    }
}

public sealed class HowlingApprentice : SolitaireMonster
{
    public override string SceneName => "howling_apprentice";

    public override int MinInitialHp => Tough(64, 58);

    public override int MaxInitialHp => Tough(70, 64);

    private int SlashDamage => Deadly(8, 7);

    private int ArmorTurns => 3;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<HowlingArmorPower>(Creature, ArmorTurns);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState brace = new("BRACE_MOVE", Guard, new DefendIntent());
        MoveState bash = new("BASH_MOVE", _ => Strike(SlashDamage + 3, sfx: "e_imp_blunt_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage + 3));
        guard.FollowUpState = brace;
        brace.FollowUpState = bash;
        bash.FollowUpState = guard;
        return Chain(guard, brace, bash);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(10);
    }
}

public sealed class BloodboilApprentice : SolitaireMonster
{
    public override string SceneName => "bloodboil_apprentice";

    public override int MinInitialHp => Tough(38, 34);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(6, 5);

    private int SlashHits => IsMutable && (Creature.GetPower<BloodboilPower>()?.Amount ?? 0) >= 5 ? 2 : 1;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<BloodboilPower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Slash, new RepeatingAttackIntent(() => SlashDamage, () => SlashHits));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState brace = new("BRACE_MOVE", Guard, new DefendIntent());
        guard.FollowUpState = brace;
        brace.FollowUpState = slash;
        slash.FollowUpState = guard;
        return Chain(guard, brace, slash);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(8);
    }

    private Task Slash(IReadOnlyList<Creature> targets) =>
        Strike(SlashDamage, SlashHits, sfx: "e_imp_sword_n", effect: "common_hit_01");
}

public sealed class BloodboilElite : SolitaireMonster
{
    public override string SceneName => "bloodboil_elite";

    public override int MinInitialHp => Tough(86, 78);

    public override int MaxInitialHp => Tough(92, 84);

    private int SlashDamage => Deadly(9, 8);

    private int SlashHits => IsMutable && (Creature.GetPower<BloodboilPower>()?.Amount ?? 0) >= 5 ? 2 : 1;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<BloodboilPower>(Creature, 0);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", Slash, new RepeatingAttackIntent(() => SlashDamage, () => SlashHits));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState frenzy = new("FRENZY_MOVE", _ => Strike(SlashDamage, 2, sfx: "e_imp_sword_h", effect: "common_hit_01"), new MultiAttackIntent(SlashDamage, 2));
        slash.FollowUpState = guard;
        guard.FollowUpState = frenzy;
        frenzy.FollowUpState = slash;
        return Chain(slash, guard, frenzy);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(14);
    }

    private Task Slash(IReadOnlyList<Creature> targets) =>
        Strike(SlashDamage, SlashHits, sfx: "e_imp_sword_h", effect: "common_hit_01");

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
