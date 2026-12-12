using MegaCrit.Sts2.Core.Models.Dread;
using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Encounters;
using CrimsonSolitaire.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.ThirstHall.Encounters;

// 原作第六层「渴欲大厅」自己的关卡「乌萨斯的渴求」，这一幕唯一的精英。
public sealed class UrsusHungerElite : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<RiftbeastMatriarch>(), M<ImperialForerunner>()];

    // 炮击固定落在第三回合，两只都从头开始。
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
        foreach ((MonsterModel monster, _) in monsters)
        {
            if (monster is SolitaireMonster beast)
            {
                beast.OpeningOffset = 0;
            }
        }

        return monsters;
    }
}

public sealed class PlaywrightBoss : HomelandEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitairePlaywrightDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => StageArt.BossRoom(
        "act4_boss",
        StageArt.MapNode("playwright_boss_icon") + ".png",
        StageArt.MapNode("playwright_boss_icon") + "_outline.png");

    public override string BossNodePath => StageArt.MapNode("playwright_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Playwright>()];
}
