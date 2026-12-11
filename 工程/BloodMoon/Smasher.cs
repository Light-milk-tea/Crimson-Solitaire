using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.BloodMoon.Monsters;

// 粉碎攻坚组长。只在傀影原作第五层出现。原作里每隔几次攻击就会把人砸晕，
// 这里改成：第三锤如果打穿格挡，玩家下个回合只能打出三张牌。
public sealed class Smasher : SolitaireMonster
{
    private const int SwingsBeforeCrush = 2;

    private const int CardsWhenDazed = 3;

    public override string SceneName => "smasher";

    public override int MinInitialHp => Tough(330, 310);

    public override int MaxInitialHp => MinInitialHp;

    private int SlamDamage => Deadly(30, 28);

    private int CrushDamage => Deadly(38, 35);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<HeavyHammerPower>(Creature, SwingsBeforeCrush);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slam = new("SLAM_MOVE", _ => Slam(SlamDamage), new SingleAttackIntent(SlamDamage));
        MoveState slamAgain = new("SLAM_AGAIN_MOVE", _ => Slam(SlamDamage + 4), new SingleAttackIntent(SlamDamage + 4));
        MoveState crush = new("CRUSH_MOVE", Crush, new SingleAttackIntent(CrushDamage), new DebuffIntent(true));
        MoveState brace = new("BRACE_MOVE", Brace, new DefendIntent(), new BuffIntent());
        slam.FollowUpState = slamAgain;
        slamAgain.FollowUpState = crush;
        crush.FollowUpState = brace;
        brace.FollowUpState = slam;
        return Chain(slam, slamAgain, crush, brace);
    }

    private async Task Slam(int damage)
    {
        await Strike(damage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        HeavyHammerPower? hammer = Creature.GetPower<HeavyHammerPower>();
        if (hammer == null)
        {
            return;
        }

        if (hammer.Amount > 1)
        {
            await PowerCmd.Decrement(hammer);
        }
        else
        {
            hammer.Arm();
        }
    }

    private async Task Crush(IReadOnlyList<Creature> targets)
    {
        Dictionary<Creature, int> before = targets.Where(creature => creature.IsAlive).ToDictionary(creature => creature, creature => creature.CurrentHp);
        await Strike(CrushDamage, sfx: "e_imp_blunt_n", effect: "bsthmr_attack_01_hit");
        foreach ((Creature foe, int hp) in before)
        {
            if (foe.IsAlive && foe.CurrentHp < hp)
            {
                await ApplyPower<StoneStunPower>(foe, CardsWhenDazed);
            }
        }

        HeavyHammerPower? hammer = Creature.GetPower<HeavyHammerPower>();
        if (hammer != null)
        {
            await PowerCmd.Remove(hammer);
        }
    }

    private async Task Brace(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(16);
        await ApplyStrength(3);
        await ApplyPower<HeavyHammerPower>(Creature, SwingsBeforeCrush);
    }
}

public sealed class HeavyHammerPower : ModPowerTemplate
{
    private bool _armed;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/heavy_hammer_power.png",
        "res://CrimsonSolitaire/images/powers/heavy_hammer_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // 蓄满之后显示 0，表示下一锤就是重击。
    public override int DisplayAmount => _armed ? 0 : Amount;

    internal void Arm()
    {
        _armed = true;
        Flash();
        InvokeDisplayAmountChanged();
    }
}
