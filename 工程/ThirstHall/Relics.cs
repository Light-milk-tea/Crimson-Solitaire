using MegaCrit.Sts2.Core.Entities.Relics;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.ThirstHall.Relics;

public sealed class DanceOfTheCondemned : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/broken_doll.png",
        "res://CrimsonSolitaire/images/relics/broken_doll_outline.png",
        "res://CrimsonSolitaire/images/relics/broken_doll.png");
}

public sealed class FirstPage : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/broken_doll.png",
        "res://CrimsonSolitaire/images/relics/broken_doll_outline.png",
        "res://CrimsonSolitaire/images/relics/broken_doll.png");
}
