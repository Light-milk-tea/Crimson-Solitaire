using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Encounters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.ThirstHall.Encounters;

public sealed class SingerSoloNormal : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<CrimsonSinger>()];
}

public sealed class PlaywrightBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => StageArt.BossRoom(
        "act4_boss",
        StageArt.MapNode("playwright_boss_icon") + ".png",
        StageArt.MapNode("playwright_boss_icon") + "_outline.png");

    public override string BossNodePath => StageArt.MapNode("playwright_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Playwright>()];
}
