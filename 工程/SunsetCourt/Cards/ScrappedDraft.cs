using CrimsonSolitaire.SunsetCourt.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace CrimsonSolitaire.SunsetCourt.Cards;

// 剧作家扔出来的废稿。花一点能量，拿它把身上的墨擦掉。
public sealed class ScrappedDraft : CardModel
{
    public const string PortraitAssetPath = "res://CrimsonSolitaire/images/cards/scrapped_draft.png";

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    public override string PortraitPath => PortraitAssetPath;

    public override IEnumerable<string> AllPortraitPaths => [PortraitPath];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<InkPower>()];

    public ScrappedDraft()
        : base(1, CardType.Status, CardRarity.Status, TargetType.Self)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        InkPower? ink = Owner.Creature.GetPower<InkPower>();
        if (ink != null)
        {
            await PowerCmd.Remove(ink);
        }
    }
}
