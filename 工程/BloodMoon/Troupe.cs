using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.Vfx;
using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Scaffolding.Content;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.BloodMoon.Monsters;

public sealed class LaughingAudience : SolitaireMonster
{
    public override string SceneName => "laughing_audience";

    public override int MinInitialHp => Tough(ByAct(44, 116, 90), ByAct(40, 108, 84));

    public override int MaxInitialHp => MinInitialHp;

    private int SlashDamage => Deadly(ByAct(8, 18, 16), ByAct(7, 16, 14));

    private int PeltDamage => Deadly(ByAct(4, 9, 9), ByAct(3, 8, 8));

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState slash = new("SLASH_MOVE", _ => Hit(SlashDamage, 1, true), new SingleAttackIntent(SlashDamage), new DebuffIntent(false));
        MoveState encore = new("ENCORE_MOVE", Encore, new DefendIntent(), new DebuffIntent(false));
        slash.FollowUpState = encore;
        MoveState pelt = new("PELT_MOVE", _ => Hit(PeltDamage, 2, false), new MultiAttackIntent(PeltDamage, 2));
        encore.FollowUpState = pelt;
        pelt.FollowUpState = slash;
        return Chain(slash, encore, pelt);
    }

    private async Task Encore(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(8);
        await GiveBlock(OtherAllies(), 6);
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }

    private async Task Hit(int damage, int hits, bool injure)
    {
        await Strike(damage, hits, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        if (!injure)
        {
            return;
        }

        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }
}

// 绯红歌伶：挨打次数攒够了，全场就给她喝彩，她立刻返场。多段攻击打得越欢，返场来得越快。
public sealed class CrimsonSinger : SolitaireMonster
{
    private const int Crowd = 6;

    private const int EncoreAria = 2;

    private MoveState? _encore;

    public override string SceneName => "crimson_singer";

    public override int MinInitialHp => Tough(68, 62);

    public override int MaxInitialHp => MinInitialHp;

    private int SongDamage => Deadly(11, 10);

    private int EncoreDamage => Deadly(4, 3);

    private int TrillDamage => Deadly(4, 3);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<ApplausePower>(Creature, Crowd);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState song = new("SONG_MOVE", Sing, new SingleAttackIntent(SongDamage));
        MoveState refrain = new("REFRAIN_MOVE", Refrain, new DefendIntent(), new DebuffIntent(false));
        MoveState trill = new("TRILL_MOVE", Trill, new MultiAttackIntent(TrillDamage, 3), new DebuffIntent(false));
        MoveState encore = new("ENCORE_MOVE", Encore, new RepeatingAttackIntent(() => EncoreDamage + EncoreAria, () => 3), new DebuffIntent(false))
        {
            MustPerformOnceBeforeTransitioning = true
        };
        song.FollowUpState = refrain;
        refrain.FollowUpState = trill;
        trill.FollowUpState = song;
        encore.FollowUpState = refrain;
        _encore = encore;
        return Chain(song, refrain, trill, encore);
    }

    private Task Sing(IReadOnlyList<Creature> targets) =>
        Strike(SongDamage, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");

    // 颤音：声音贴着耳朵连着来，听完手上没劲。
    private async Task Trill(IReadOnlyList<Creature> targets)
    {
        await Strike(TrillDamage, 3, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<WeakPower>(foe, 1);
        }
    }

    private async Task Refrain(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await GainBlock(6);
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }

    private async Task Encore(IReadOnlyList<Creature> targets)
    {
        await ApplyPower<AriaPower>(Creature, EncoreAria);
        await Strike(EncoreDamage, 3, sfx: "e_atk_magic_n", effect: "common_magic_hit_01_m");
        await ApplyStrength(1);
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }

        await ApplyPower<ApplausePower>(Creature, Crowd);
    }

    // 喝彩数到头，当场改成返场。
    internal void TakeABow()
    {
        if (Creature.IsAlive && !IsPerformingMove && _encore != null)
        {
            SetMoveImmediate(_encore, true);
        }
    }
}

public sealed class TheaterAssembly : SolitaireMonster
{
    public override string SceneName => "theater_assembly";

    public override int MinInitialHp => Tough(330, 310);

    public override int MaxInitialHp => MinInitialHp;

    private int HaulDamage => Deadly(23, 21);

    private int SpillDamage => Deadly(10, 9);

    private int ShownSlam()
    {
        int stacks = IsMutable ? Math.Min(3, Creature.GetPower<HaulPower>()?.Amount ?? 0) : 0;
        return HaulDamage + stacks * HaulPower.Weight;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState haul = new("HAUL_MOVE", _ => Carry(false), new SingleAttackIntent(HaulDamage), new BuffIntent());
        MoveState load = new("LOAD_MOVE", _ => Carry(true), new SingleAttackIntent(HaulDamage), new BuffIntent());
        MoveState slam = new("SLAM_MOVE", Slam, new SingleAttackIntent(() => ShownSlam()));
        haul.FollowUpState = load;
        load.FollowUpState = slam;
        MoveState spill = new("SPILL_MOVE", Spill, new MultiAttackIntent(SpillDamage, 3), new DebuffIntent(false));
        slam.FollowUpState = spill;
        spill.FollowUpState = haul;
        return Chain(haul, load, slam, spill);
    }

    private async Task Carry(bool second)
    {
        await Strike(HaulDamage, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        HaulPower? haul = Creature.GetPower<HaulPower>();
        int stacks = haul?.Amount ?? 0;
        if (stacks >= 3)
        {
            return;
        }

        if (haul == null)
        {
            await ApplyPower<HaulPower>(Creature, 1);
            return;
        }

        await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), haul, 1, Creature, null, false);
        if (second)
        {
            PlayCast();
        }
    }

    // 道具散落一地：三段轻伤，踩上去还会绊脚。
    private async Task Spill(IReadOnlyList<Creature> targets)
    {
        await Strike(SpillDamage, 3, sfx: "e_imp_blunt_n", effect: "common_hit_01");
        foreach (Creature foe in targets.Where(creature => creature.IsAlive))
        {
            await ApplyPower<FrailPower>(foe, 2);
        }
    }

    private async Task Slam(IReadOnlyList<Creature> targets)
    {
        await Strike(ShownSlam(), sfx: "e_imp_blunt_n", effect: "common_hit_01");
        HaulPower? haul = Creature.GetPower<HaulPower>();
        if (haul != null && haul.Amount > 0)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), haul, -haul.Amount, Creature, null, false);
        }
    }
}

public sealed class LittleSurprise : SolitaireMonster
{
    private bool _detonated;

    public override string SceneName => "little_surprise";

    public override int MinInitialHp => Tough(ByAct(24, 32, 38), ByAct(22, 29, 34));

    public override int MaxInitialHp => MinInitialHp;

    private int BurstDamage => Deadly(ByAct(8, 18, 20), ByAct(7, 16, 18));

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState drift = new("DRIFT_MOVE", Drift, new BuffIntent());
        MoveState hover = new("HOVER_MOVE", Hover, new BuffIntent());
        MoveState burst = new("BURST_MOVE", Burst, new SingleAttackIntent(BurstDamage), new DebuffIntent(false));
        drift.FollowUpState = hover;
        hover.FollowUpState = burst;
        burst.FollowUpState = drift;
        return Chain(drift, hover, burst);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        AnimState idle = new("Idle", true);
        CreatureAnimator animator = new(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("Move", false) { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("Die", false));
        return animator;
    }

    private async Task Drift(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyPower<FusePower>(Creature, 1);
    }

    private async Task Hover(IReadOnlyList<Creature> targets)
    {
        PlayCast();
        await ApplyPower<FusePower>(Creature, 1);
    }

    private async Task Burst(IReadOnlyList<Creature> targets)
    {
        await Detonate();
        if (Creature.IsAlive)
        {
            await CreatureCmd.Kill(Creature);
        }
    }

    private async Task Detonate()
    {
        if (_detonated || CombatState == null)
        {
            return;
        }

        _detonated = true;
        await Strike(BurstDamage, sfx: "e_imp_grenade_n", effect: "mocock_attack_01_hit");
        foreach (Creature foe in CombatState.PlayerCreatures.Where(creature => creature.IsAlive))
        {
            await NeuralInjuryPower.Inflict(foe, Creature);
        }
    }
}

public sealed class ApplausePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/applause_power.png",
        "res://CrimsonSolitaire/images/powers/applause_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || result.UnblockedDamage <= 0 || cardSource?.Type != CardType.Attack)
        {
            return;
        }

        Flash();
        if (Amount > 1)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, -1, Owner, null, false);
            return;
        }

        CrimsonSinger? singer = Owner.Monster as CrimsonSinger;
        await PowerCmd.Remove(this);
        singer?.TakeABow();
    }
}

public sealed class AriaPower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/aria_power.png",
        "res://CrimsonSolitaire/images/powers/aria_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || !props.IsPoweredAttack())
        {
            return 0m;
        }

        return Amount;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Amount <= 0)
        {
            return;
        }

        await PowerCmd.Remove(this);
    }
}

public sealed class HaulPower : ModPowerTemplate
{
    // 每件道具让砸台重这么多；一回合里每打掉这么多血，它就掉一件。
    public const int Weight = 11;

    public const int Grip = 30;

    private sealed class Data
    {
        public int Lost;
    }

    protected override object InitInternalData() => new Data();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Remaining", Grip)];

    private void ShowRemaining()
    {
        DynamicVars["Remaining"].BaseValue = Grip - GetInternalData<Data>().Lost;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            GetInternalData<Data>().Lost = 0;
            ShowRemaining();
        }

        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.IsDead || result.UnblockedDamage <= 0)
        {
            return;
        }

        Data data = GetInternalData<Data>();
        data.Lost += result.UnblockedDamage;
        int dropped = Math.Min(Amount, data.Lost / Grip);
        data.Lost %= Grip;
        ShowRemaining();
        if (dropped <= 0)
        {
            return;
        }

        Flash();
        SolitaireMonster? carrier = Owner.Monster as SolitaireMonster;
        await PowerCmd.ModifyAmount(choiceContext, this, -dropped, Owner, null, false);
        if (carrier != null)
        {
            await carrier.RefreshIntent();
        }
    }

    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/haul_power.png",
        "res://CrimsonSolitaire/images/powers/haul_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}

public sealed class FusePower : ModPowerTemplate
{
    public override PowerAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/powers/fuse_power.png",
        "res://CrimsonSolitaire/images/powers/fuse_power.png");

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;
}
