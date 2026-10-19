using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.SunsetCourt.Cards;

public sealed class C4 : CardModel
{
    public const string PortraitAssetPath = "res://CrimsonSolitaire/dark_age/images/cards/c4.png";

    public override int MaxUpgradeLevel => 0;

    public override string PortraitPath => PortraitAssetPath;

    public override IEnumerable<string> AllPortraitPaths => [PortraitPath];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Ethereal];

    public override bool HasTurnEndInHandEffect => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Unpowered | ValueProp.Move),
        new DynamicVar("Explosion", 8m)
    ];

    public C4()
        : base(1, CardType.Status, CardRarity.Status, TargetType.AnyEnemy)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        Audio.SolitaireSfx.Play("e_skill_wc4explo");
        SolitaireFx.PlayOn(cardPlay.Target, "enemy_cqbw_attack_01_hit");
        await CreatureCmd.Damage(choiceContext, cardPlay.Target, DynamicVars.Damage, Owner.Creature, this, cardPlay);
    }

    protected override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
    {
        Audio.SolitaireSfx.Play("e_skill_wc4explo");
        SolitaireFx.PlayOn(Owner.Creature, "enemy_cqbw_attack_01_hit");
        await CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars["Explosion"].BaseValue, ValueProp.Unpowered | ValueProp.Move, this, null);
    }
}
