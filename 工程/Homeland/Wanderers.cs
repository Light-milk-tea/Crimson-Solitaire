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
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Homeland.Monsters;

// 原作里被阻挡时只和阻挡者互相伤害，双方防御都下降。这里改成：玩家没有格挡时，双方的攻击都更疼。
public sealed class TiacauhChampion : SolitaireMonster
{
    public override string SceneName => "tiacauh_champion";

    public override int MinInitialHp => Tough(168, 156);

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(13, 12);

    private int CrushDamage => Deadly(18, 17);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<DuelPower>(Creature, 1);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Strike(SlashDamage, sfx: "e_imp_sword_h", effect: "common_hit_01"), new SingleAttackIntent(SlashDamage));
        MoveState taunt = new("TAUNT_MOVE", Taunt, new DefendIntent(), new BuffIntent());
        MoveState crush = new("CRUSH_MOVE", _ => Strike(CrushDamage, sfx: "e_imp_sword_h", effect: "common_hit_01"), new SingleAttackIntent(CrushDamage));
        slash.FollowUpState = taunt;
        taunt.FollowUpState = crush;
        crush.FollowUpState = slash;
        return Chain(slash, taunt, crush);
    }

    private async Task Taunt(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(10);
        await ApplyStrength(2);
    }
}

// 倒下时冰会炸开，伤害能挡，寒冷挡不住。
public sealed class IcefieldCaster : SolitaireMonster
{
    public override string SceneName => "icefield_caster";

    public override int MinInitialHp => Tough(46, 42);

    public override int MaxInitialHp => MinInitialHp;

    private int BoltDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IceBurialPower>(Creature, Deadly(12, 10));
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState bolt = new("BOLT_MOVE", Bolt, new SingleAttackIntent(BoltDamage), new DebuffIntent(false));
        MoveState ward = new("WARD_MOVE", Ward, new DefendIntent());
        bolt.FollowUpState = ward;
        ward.FollowUpState = bolt;
        return Chain(bolt, ward);
    }

    private async Task Bolt(IReadOnlyList<Creature> targets)
    {
        await Strike(BoltDamage, sfx: "e_imp_magic_m", effect: "icebrk_attack_01_hit", flightEffect: "common_magic_trail_01");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ColdPower.Inflict(foe, Creature, 1);
        }
    }

    private async Task Ward(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(6);
        await GiveBlock(OtherAllies(), 6);
    }
}

public sealed class IcefieldBerserker : SolitaireMonster
{
    public override string SceneName => "icefield_berserker";

    public override int MinInitialHp => Tough(96, 90);

    public override int MaxInitialHp => MinInitialHp;

    private int ChopDamage => Deadly(13, 12);

    private int FrenzyDamage => Deadly(8, 7);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<IcebreakPower>(Creature, 50);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState chop = new("CHOP_MOVE", Chop, new SingleAttackIntent(ChopDamage), new DebuffIntent(false));
        MoveState frenzy = new("FRENZY_MOVE", _ => Strike(FrenzyDamage, 2, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit"), new MultiAttackIntent(FrenzyDamage, 2));
        MoveState roar = new("ROAR_MOVE", Roar, new DefendIntent(), new BuffIntent());
        chop.FollowUpState = frenzy;
        frenzy.FollowUpState = roar;
        roar.FollowUpState = chop;
        return Chain(chop, frenzy, roar);
    }

    private async Task Chop(IReadOnlyList<Creature> targets)
    {
        await Strike(ChopDamage, sfx: "e_imp_sword_h", effect: "icebrk_attack_01_hit");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ColdPower.Inflict(foe, Creature, 1);
        }
    }

    private async Task Roar(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
        await ApplyStrength(2);
    }
}

public sealed class DuelPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/duel_power.png",
        "res://CrimsonSolitaire/images/powers/duel_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target == null || dealer == null || amount <= 0m || !props.IsPoweredAttack())
        {
            return 1m;
        }

        Creature? player = dealer == Owner ? target : target == Owner ? dealer : null;
        // 奥斯提这类随从替主人动手，看的是主人的格挡。
        player = player?.PetOwner?.Creature ?? player;
        return player is { Block: <= 0 } ? 1.5m : 1m;
    }

    public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (creature != Owner && Owner.IsAlive && Owner.Monster is SolitaireMonster monster)
        {
            await monster.RefreshIntent();
        }
    }
}

public sealed class IceBurialPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/ice_burial_power.png",
        "res://CrimsonSolitaire/images/powers/ice_burial_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<ColdPower>()];

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature != Owner || Owner.CombatState == null)
        {
            return;
        }

        foreach (Creature player in Owner.CombatState.PlayerCreatures.Where(opponent => opponent.IsAlive).ToList())
        {
            SolitaireSfx.Play("e_imp_magic_m");
            SolitaireFx.PlayOn(player, "icebrk_attack_01_hit");
            await CreatureCmd.Damage(choiceContext, player, Amount, ValueProp.Move, null, null);
            if (player.IsAlive)
            {
                await ColdPower.Inflict(player, player, 1);
            }
        }
    }
}
