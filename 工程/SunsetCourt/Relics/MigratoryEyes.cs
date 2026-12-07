using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Relics;

public sealed class RightMigratoryEye : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/right_migratory_eye.png",
        "res://CrimsonSolitaire/images/relics/right_migratory_eye_outline.png",
        "res://CrimsonSolitaire/images/relics/right_migratory_eye.png");

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsMutable || dealer != Owner.Creature || amount <= 0m || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return 1.15m;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal amount, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsMutable || target != Owner.Creature || amount <= 0m)
        {
            return 1m;
        }

        return 0.95m;
    }
}

public sealed class LeftMigratoryEye : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/left_migratory_eye.png",
        "res://CrimsonSolitaire/images/relics/left_migratory_eye_outline.png",
        "res://CrimsonSolitaire/images/relics/left_migratory_eye.png");

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsMutable || dealer != Owner.Creature || amount <= 0m || (props & ValueProp.Move) == 0)
        {
            return 1m;
        }

        return 0.95m;
    }

    public override decimal ModifyBlockMultiplicative(Creature target, decimal amount, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!IsMutable || target != Owner.Creature || amount <= 0m)
        {
            return 1m;
        }

        return 1.15m;
    }
}

public sealed class BrokenDoll : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/broken_doll.png",
        "res://CrimsonSolitaire/images/relics/broken_doll_outline.png",
        "res://CrimsonSolitaire/images/relics/broken_doll.png");
}

public sealed class BlankWill : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/broken_doll.png",
        "res://CrimsonSolitaire/images/relics/broken_doll_outline.png",
        "res://CrimsonSolitaire/images/relics/broken_doll.png");
}
