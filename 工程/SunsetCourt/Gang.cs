using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class Sicilian : SolitaireMonster
{
    public override string SceneName => "sicilian";

    public override int MinInitialHp => Tough(36, 32);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(6, 5);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_n", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState brace = new("BRACE_MOVE", Guard, new DefendIntent());
        slash.FollowUpState = guard;
        guard.FollowUpState = brace;
        brace.FollowUpState = slash;
        return Chain(slash, guard, brace);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(8);
    }
}

public sealed class Bruiser : SolitaireMonster
{
    public override string SceneName => "bruiser";

    public override int MinInitialHp => Tough(40, 36);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Deadly(3, 2);

    private const int Windup = 2;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(PunchDamage, 2));
        MoveState breath = new("BREATH_MOVE", Breath, new BuffIntent());
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent());
        flurry.FollowUpState = breath;
        breath.FollowUpState = brace;
        brace.FollowUpState = flurry;
        return Chain(flurry, breath, brace);
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        await Strike(PunchDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        StrengthPower? strength = Creature.GetPower<StrengthPower>();
        if (strength == null || strength.Amount <= 0)
        {
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), strength, -Math.Min(Windup, strength.Amount), Creature, null, false);
    }

    private async Task Breath(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await ApplyStrength(Windup);
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(6);
    }
}

public sealed class VeteranBruiser : SolitaireMonster
{
    public override string SceneName => "veteran_bruiser";

    public override int MinInitialHp => Tough(48, 44);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Deadly(5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(PunchDamage, 2));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent());
        MoveState brace = new("BRACE_MOVE", Guard, new DefendIntent());
        flurry.FollowUpState = guard;
        guard.FollowUpState = brace;
        brace.FollowUpState = flurry;
        return Chain(flurry, guard, brace);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        SolitaireSfx.Play("e_skill_buff");
        await GainBlock(10);
    }

    private Task Flurry(IReadOnlyList<Creature> targets) =>
        Strike(PunchDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
}

public sealed class TrainedFistPower : ModPowerTemplate
{
    public const int Threshold = 8;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/roaring_flare/images/powers/armor_tear_power.png",
        "res://CrimsonSolitaire/roaring_flare/images/powers/armor_tear_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
