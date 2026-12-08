using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Cards;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

// 往玩家手里塞定时炸弹。花能量扔回去炸她，还是留着能量防守、赌下回合再处理。
public sealed class WMercenary : SolitaireMonster
{
    public override string SceneName => "w_mercenary_boss";

    public override int MinInitialHp => Tough(250, 235) + Dread(20);

    public override int MaxInitialHp => MinInitialHp;

    private int GrenadeDamage => Deadly(12, 9);

    private int StepDamage => Deadly(16, 13);

    private int FinaleDamage => Deadly(30, 25);

    private bool _wild;

    private MoveState? _finale;

    private MoveState? _gift;

    private MoveState? _party;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await ApplyPower<DetonatorPower>(Creature, 2);
    }

    // 四拍一轮：送礼（两枚炸弹）、连发榴弹、边退边打、礼花（重击再补一枚）。半血后插一次狂欢。
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState gift = new("GIFT_MOVE", targets => Plant(targets, 2), new StatusIntent(2));
        MoveState grenade = new("GRENADE_MOVE", Grenade, new MultiAttackIntent(GrenadeDamage, 2));
        MoveState step = new("STEP_MOVE", Step, new SingleAttackIntent(StepDamage), new DefendIntent());
        MoveState finale = new("FINALE_MOVE", Finale, new SingleAttackIntent(FinaleDamage), new StatusIntent(1));
        MoveState party = new("PARTY_MOVE", Party, new StatusIntent(3), new BuffIntent());
        gift.FollowUpState = grenade;
        grenade.FollowUpState = step;
        step.FollowUpState = finale;
        finale.FollowUpState = gift;
        party.FollowUpState = grenade;
        _gift = gift;
        _finale = finale;
        _party = party;
        return Chain(gift, grenade, step, finale, party);
    }

    private async Task Plant(IReadOnlyList<Creature> targets, int count)
    {
        PlayCast();
        List<Creature> victims = targets.Where(creature => creature.IsAlive).ToList();
        foreach (Creature victim in victims)
        {
            SolitaireFx.PlayOn(victim, "cqbw_skill_03_buff");
        }

        await CardPileCmd.AddToCombatAndPreview<D12>(victims, PileType.Hand, count, null, CardPilePosition.Bottom);
    }

    private Task Grenade(IReadOnlyList<Creature> targets) =>
        Strike(GrenadeDamage, 2, sfx: "e_imp_grenade_n", effect: "cqbw_attack_01_hit_01", flightEffect: "cqbw_attack_01_trail_01");

    private async Task Step(IReadOnlyList<Creature> targets)
    {
        await Strike(StepDamage, sfx: "e_imp_grenade_n", effect: "cqbw_attack_01_hit_01", flightEffect: "cqbw_attack_01_trail_01");
        await GainBlock(10);
    }

    private async Task Finale(IReadOnlyList<Creature> targets)
    {
        await Strike(FinaleDamage, animation: "Skill", sfx: "e_imp_mortar_n", effect: "cqbw_skill_01_hit", flightEffect: "cqbw_skill_01_trail");
        await Plant(targets, 1);
        if (_finale == null || _gift == null || _party == null)
        {
            return;
        }

        bool enrage = !_wild && Creature.CurrentHp * 2 <= Creature.MaxHp;
        _finale.FollowUpState = enrage ? _party : _gift;
    }

    private async Task Party(IReadOnlyList<Creature> targets)
    {
        _wild = true;
        await ApplyStrength(2);
        await Plant(targets, 3);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        CreatureAnimator animator = Clips(controller, "Idle", "Attack", "Die");
        AddClip(animator, new AnimState("Idle", true), "Skill", "Skill");
        return animator;
    }
}
