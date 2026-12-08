using CrimsonSolitaire.Audio;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.SunsetCourt.Cards;

// W 的定时炸弹。花一点能量扔回去；留在手里，倒计时归零就炸自己。
public sealed class D12 : CardModel
{
    public const string PortraitAssetPath = "res://CrimsonSolitaire/images/cards/d12.png";

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    public override string PortraitPath => PortraitAssetPath;

    public override IEnumerable<string> AllPortraitPaths => [PortraitPath];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8m, ValueProp.Move), new DynamicVar("Fuse", 2m), new DynamicVar("Blast", 14m)];

    public D12()
        : base(1, CardType.Status, CardRarity.Status, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
        SolitaireFx.Fly(Owner.Creature, cardPlay.Target, "cqbw_skill_01_trail", 0.3f);
        await Cmd.CustomScaledWait(0.1f, 0.3f);
        SolitaireSfx.Play("e_imp_grenade_n");
        SolitaireFx.PlayOn(cardPlay.Target, "cqbw_skill_01_hit");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target).Execute(choiceContext);
    }

    // 不用 OnTurnEndInHand：那条路径结算后会把牌丢进弃牌堆，保留就失效了。
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner.Creature) || Pile?.Type != PileType.Hand)
        {
            return;
        }

        DynamicVars["Fuse"].BaseValue -= 1m;
        if (DynamicVars["Fuse"].BaseValue > 0m)
        {
            return;
        }

        Creature me = Owner.Creature;
        List<Creature> bombers = me.CombatState?.GetOpponentsOf(me).Where(foe => foe.IsAlive && foe.HasPower<DetonatorPower>()).ToList() ?? [];
        await CardCmd.Exhaust(choiceContext, this);
        SolitaireSfx.Play("e_imp_mortar_n");
        SolitaireFx.PlayOn(me, "cqbw_skill_03_hit");
        await CreatureCmd.Damage(choiceContext, me, DynamicVars["Blast"].BaseValue, ValueProp.Unpowered | ValueProp.Move, null, null);
        foreach (Creature bomber in bombers)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, bomber, bomber.GetPower<DetonatorPower>()?.Amount ?? 0, bomber, null);
        }
    }
}
