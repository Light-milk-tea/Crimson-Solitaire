using MegaCrit.Sts2.Core.Entities.Relics;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.ThirstHall.Relics;

public sealed class DanceOfTheCondemned : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/dance_of_the_condemned.png",
        "res://CrimsonSolitaire/images/relics/dance_of_the_condemned_outline.png",
        "res://CrimsonSolitaire/images/relics/dance_of_the_condemned.png");
}

public sealed class FirstPage : ModRelicTemplate
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override RelicAssetProfile AssetProfile => new(
        "res://CrimsonSolitaire/images/relics/first_page.png",
        "res://CrimsonSolitaire/images/relics/first_page_outline.png",
        "res://CrimsonSolitaire/images/relics/first_page.png");
}
