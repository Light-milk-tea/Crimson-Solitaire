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

namespace CrimsonSolitaire.Homeland.Monsters;

public sealed class Bully : SolitaireMonster
{
    public override string SceneName => "bully";

    public override int MinInitialHp => Tough(178, 166);

    public override int MaxInitialHp => MinInitialHp;

    private int ChargeDamage => Deadly(24, 22);

    private int GrabDamage => Deadly(16, 15);

    private const int Windup = 4;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<CrushLinePower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState stare = new("STARE_MOVE", Stare, new BuffIntent());
        MoveState charge = new("CHARGE_MOVE", Charge, new SingleAttackIntent(ChargeDamage));
        MoveState grab = new("GRAB_MOVE", Grab, new SingleAttackIntent(GrabDamage), new DebuffIntent(false));
        stare.FollowUpState = charge;
        charge.FollowUpState = grab;
        grab.FollowUpState = stare;
        return Chain(stare, charge, grab);
    }

    // 揪住人不放，脆弱会一直拖到下一次冲撞。
    private async Task Grab(IReadOnlyList<Creature> targets)
    {
        await Strike(GrabDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        await ApplyPower<FrailPower>(targets.Where(creature => creature.IsAlive).ToList(), 2);
    }

    private async Task Stare(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyStrength(Windup);
    }

    private async Task Charge(IReadOnlyList<Creature> targets)
    {
        if (BlockBelow(targets, CrushLinePower.Threshold))
        {
            await Pierce(targets, ChargeDamage, sfx: "e_imp_blunt_n");
        }
        else
        {
            await Strike(ChargeDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        }
        StrengthPower? strength = Creature.GetPower<StrengthPower>();
        if (strength == null || strength.Amount <= 0)
        {
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), strength, -Math.Min(Windup, strength.Amount), Creature, null, false);
    }
}

public sealed class CrushLinePower : ModPowerTemplate
{
    public const int Threshold = 8;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/crush_line_power.png",
        "res://CrimsonSolitaire/images/powers/crush_line_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
