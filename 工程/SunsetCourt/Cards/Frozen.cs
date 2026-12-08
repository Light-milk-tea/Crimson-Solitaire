using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace CrimsonSolitaire.SunsetCourt.Cards;

public sealed class Frozen : CardModel
{
    public const string PortraitAssetPath = "res://CrimsonSolitaire/chernobog/images/cards/frozen.png";

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    public override string PortraitPath => PortraitAssetPath;

    public override IEnumerable<string> AllPortraitPaths => [PortraitPath];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    public Frozen()
        : base(1, CardType.Status, CardRarity.Status, TargetType.None)
    {
    }

    // 花一点能量敲碎冰块，本身没有别的效果。
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;
}
