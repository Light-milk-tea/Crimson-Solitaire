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

    private int ShotDamage => Deadly(8, 7);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState shot = new("SHOT_MOVE", Shot, new SingleAttackIntent(ShotDamage), new DebuffIntent(false));
        MoveState shotAgain = new("SHOT_AGAIN_MOVE", Shot, new SingleAttackIntent(ShotDamage), new DebuffIntent(false));
        MoveState fallBack = new("FALL_BACK_MOVE", FallBack, new DefendIntent());
        shot.FollowUpState = shotAgain;
        shotAgain.FollowUpState = fallBack;
        fallBack.FollowUpState = shot;
        return Chain(shot, shotAgain, fallBack);
    }

    private async Task Shot(IReadOnlyList<Creature> targets)
    {
        await Strike(ShotDamage, sfx: "e_imp_sword_n", effect: "common_hit_01");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<VulnerablePower>(foe, 1);
        }
    }

    private async Task FallBack(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
    }
}

public sealed class Bruiser : SolitaireMonster
{
    public override string SceneName => "bruiser";

    public override int MinInitialHp => Tough(40, 36);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Deadly(5, 4);

    private const int Windup = 2;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState breath = new("BREATH_MOVE", Breath, new BuffIntent());
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(PunchDamage, 2));
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent());
        breath.FollowUpState = flurry;
        flurry.FollowUpState = brace;
        brace.FollowUpState = breath;
        return Chain(breath, flurry, brace);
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
        PlayCast();
        await ApplyStrength(Windup);
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(6);
    }
}

public sealed class VeteranBruiser : SolitaireMonster
{
    public override string SceneName => "veteran_bruiser";

    public override int MinInitialHp => Tough(72, 64);

    public override int MaxInitialHp => MinInitialHp;

    private int PunchDamage => Deadly(7, 6);

    private MoveState? _flurry;

    private MoveState? _guard;

    private MoveState? _guardPlain;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<TrainedFistPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState flurry = new("FLURRY_MOVE", Flurry, new MultiAttackIntent(PunchDamage, 2));
        MoveState guard = new("GUARD_MOVE", Guard, new DefendIntent(), new BuffIntent());
        MoveState guardPlain = new("GUARD_PLAIN_MOVE", Guard, new DefendIntent());
        flurry.FollowUpState = guard;
        guard.FollowUpState = flurry;
        guardPlain.FollowUpState = flurry;
        _flurry = flurry;
        _guard = guard;
        _guardPlain = guardPlain;
        return Chain(flurry, guard, guardPlain);
    }

    private async Task Guard(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(12);
        int strength = Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        if (strength >= 6)
        {
            return;
        }

        await ApplyStrength(Math.Min(2, 6 - strength));
    }

    private async Task Flurry(IReadOnlyList<Creature> targets)
    {
        if (BlockBelow(targets, TrainedFistPower.Threshold))
        {
            await Pierce(targets, PunchDamage, 2, sfx: "e_imp_blunt_n");
        }
        else
        {
            await Strike(PunchDamage, 2, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        }

        if (_flurry == null || _guard == null || _guardPlain == null)
        {
            return;
        }

        int strength = Creature.GetPower<StrengthPower>()?.Amount ?? 0;
        _flurry.FollowUpState = strength >= 6 ? _guardPlain : _guard;
    }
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
