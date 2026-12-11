using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.BloodMoon.Monsters;

// 两回合校准，第三回合炮击。打掉它多少生命，这一轮的炮击就少多少。
public sealed class ImperialForerunner : SolitaireMonster
{
    public override string SceneName => "imperial_forerunner";

    public override int MinInitialHp => Tough(146, 140);

    public override int MaxInitialHp => MinInitialHp;

    // 每轰完一轮就校得更准，下一轮更重。
    private const int Sharper = 8;

    private int _volleys;

    private int ShellDamage => Deadly(48, 45) + _volleys * Sharper;

    private int SparkDamage => Deadly(12, 11);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<CalibratePower>(Creature, ShellDamage);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState mark = new("MARK_MOVE", Mark, new DefendIntent());
        MoveState spark = new("SPARK_MOVE", _ => Strike(SparkDamage, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m"), new SingleAttackIntent(SparkDamage));
        MoveState barrage = new("BARRAGE_MOVE", Barrage, new SingleAttackIntent(() => Shell));
        mark.FollowUpState = spark;
        spark.FollowUpState = barrage;
        barrage.FollowUpState = mark;
        return Chain(mark, spark, barrage);
    }

    private int Shell => IsMutable ? Creature.GetPower<CalibratePower>()?.Amount ?? ShellDamage : ShellDamage;

    private async Task Mark(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GiveBlock(OtherAllies(), 18);
    }

    private async Task Barrage(IReadOnlyList<Creature> targets)
    {
        await Strike(Shell, sfx: "e_imp_mortar_n", effect: "mocock_attack_01_hit");
        _volleys++;
        CalibratePower? aim = Creature.GetPower<CalibratePower>();
        if (aim != null && aim.Amount < ShellDamage)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), aim, ShellDamage - aim.Amount, Creature, null, false);
        }
    }
}

// 咬出血才会越来越凶，挡住就没事。
public sealed class RiftbeastMatriarch : SolitaireMonster
{
    public override string SceneName => "riftbeast_matriarch";

    public override int MinInitialHp => Tough(220, 210);

    public override int MaxInitialHp => MinInitialHp;

    private int BiteDamage => Deadly(10, 9);

    private int PounceDamage => Deadly(25, 23);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<BloodscentPower>(Creature, 3);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bite = new("BITE_MOVE", targets => Hunt(targets, BiteDamage, 2), new MultiAttackIntent(BiteDamage, 2));
        MoveState pounce = new("POUNCE_MOVE", targets => Hunt(targets, PounceDamage, 1), new SingleAttackIntent(PounceDamage));
        MoveState prowl = new("PROWL_MOVE", Prowl, new SingleAttackIntent(BiteDamage), new DefendIntent());
        bite.FollowUpState = pounce;
        pounce.FollowUpState = prowl;
        prowl.FollowUpState = bite;
        return Chain(bite, pounce, prowl);
    }

    private async Task Prowl(IReadOnlyList<Creature> targets)
    {
        await Hunt(targets, BiteDamage, 1);
        await GainBlock(16);
    }

    private async Task Hunt(IReadOnlyList<Creature> targets, int damage, int hits)
    {
        int before = targets.Sum(creature => creature.CurrentHp);
        await Strike(damage, hits, sfx: "e_imp_general_w", effect: "common_enemy_hit_01");
        BloodscentPower? scent = Creature.GetPower<BloodscentPower>();
        if (Creature.IsAlive && scent != null && targets.Sum(creature => creature.CurrentHp) < before)
        {
            await ApplyStrength(scent.Amount);
        }
    }
}

// 每回合烧自己的命，倒下时把剩下的怨气还给玩家。让它死在自己的回合，还是抢先收掉。
public sealed class WinterwispShaman : SolitaireMonster
{
    public override string SceneName => "winterwisp_shaman";

    public override int MinInitialHp => Tough(112, 104);

    public override int MaxInitialHp => MinInitialHp;

    private int CurseDamage => Deadly(13, 12);

    private int LeechDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<BloodRitePower>(Creature, Deadly(20, 18));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState curse = new("CURSE_MOVE", Curse, new SingleAttackIntent(CurseDamage), new DebuffIntent(false));
        MoveState leech = new("LEECH_MOVE", _ => Strike(LeechDamage, 2, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m", flightEffect: "common_magic_trail_01"), new MultiAttackIntent(LeechDamage, 2));
        MoveState rite = new("RITE_MOVE", Rite, new BuffIntent());
        curse.FollowUpState = leech;
        leech.FollowUpState = rite;
        rite.FollowUpState = curse;
        return Chain(curse, leech, rite);
    }

    private async Task Curse(IReadOnlyList<Creature> targets)
    {
        await Strike(CurseDamage, sfx: "e_imp_magic_m", effect: "common_magic_hit_01_m", flightEffect: "common_magic_trail_01");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }

    private async Task Rite(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyStrength(3);
    }
}

public sealed class CalibratePower : ModPowerTemplate
{
    // 再怎么打也会有一发落下来。
    private const int Least = 5;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/calibrate_power.png",
        "res://CrimsonSolitaire/images/powers/calibrate_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        int lost = Math.Min((int)result.UnblockedDamage, Amount - Least);
        if (target != Owner || Owner.IsDead || lost <= 0)
        {
            return;
        }

        Flash();
        await PowerCmd.ModifyAmount(choiceContext, this, -lost, Owner, null, false);
        if (Owner.Monster is SolitaireMonster monster)
        {
            await monster.RefreshIntent();
        }
    }
}

public sealed class BloodscentPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/bloodscent_power.png",
        "res://CrimsonSolitaire/images/powers/bloodscent_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class BloodRitePower : ModPowerTemplate
{
    public const int Toll = 10;

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/blood_rite_power.png",
        "res://CrimsonSolitaire/images/powers/blood_rite_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Owner.IsDead)
        {
            return;
        }

        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, Toll, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature != Owner || Owner.CombatState == null)
        {
            return;
        }

        foreach (Creature player in Owner.CombatState.PlayerCreatures.Where(opponent => opponent.IsAlive).ToList())
        {
            SolitaireSfx.Play("e_imp_magic_m");
            SolitaireFx.PlayOn(player, "common_magic_hit_01_m");
            await CreatureCmd.Damage(choiceContext, player, Amount, ValueProp.Move, null, null);
        }
    }
}
