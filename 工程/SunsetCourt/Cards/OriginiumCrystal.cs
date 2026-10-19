using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace CrimsonSolitaire.SunsetCourt.Cards;

public sealed class OriginiumCrystal : CardModel
{
    public const string PortraitAssetPath = "res://CrimsonSolitaire/dark_age/images/cards/originium_crystal.png";

    public override int MaxUpgradeLevel => 0;

    public override bool CanBeGeneratedInCombat => false;

    public override string PortraitPath => PortraitAssetPath;

    public override IEnumerable<string> AllPortraitPaths => [PortraitPath];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public override bool HasTurnEndInHandEffect => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HpLoss", 2m)];

    public OriginiumCrystal()
        : base(1, CardType.Status, CardRarity.Status, TargetType.None)
    {
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;

    protected override Task OnTurnEndInHand(PlayerChoiceContext choiceContext) =>
        CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars["HpLoss"].BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, this, null);

    public static Task AddAfterArts(Creature attacker)
    {
        if (!attacker.IsAlive || attacker.CombatState == null)
        {
            return Task.CompletedTask;
        }

        List<Creature> foes = attacker.CombatState.GetOpponentsOf(attacker).Where(creature => creature.IsAlive).ToList();
        if (foes.Count == 0)
        {
            return Task.CompletedTask;
        }

        return CardPileCmd.AddToCombatAndPreview<OriginiumCrystal>(foes, PileType.Discard, 1, null, CardPilePosition.Bottom);
    }
}
