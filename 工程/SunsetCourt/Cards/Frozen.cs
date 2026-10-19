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

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable, CardKeyword.Retain];

    public Frozen()
        : base(-1, CardType.Status, CardRarity.Status, TargetType.None)
    {
    }
}
