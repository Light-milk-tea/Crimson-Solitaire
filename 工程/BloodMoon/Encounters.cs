using MegaCrit.Sts2.Core.Models.Dread;
using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Homeland.Monsters;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.BloodMoon.Encounters;

public abstract class BloodMoonEncounter : ModEncounterTemplate
{
    public override bool IsValidForAct(ActModel act) => this is not CrimsonSolitaire.Acts.IEventOnlyEncounter;

    protected static MonsterModel M<T>() where T : MonsterModel => ModelDb.Monster<T>();

    protected abstract IReadOnlyList<MonsterModel> Lineup { get; }

    public override IEnumerable<MonsterModel> AllPossibleMonsters => Lineup;

    public override EncounterAssetProfile AssetProfile => RunHistoryIcons.ForRoom(RoomType);

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        MonsterModel[] monsters = Lineup.Select(monster => monster.ToMutable()).ToArray();
        for (int i = 0; i < monsters.Length; i++)
        {
            if (monsters[i] is SolitaireMonster solitaire)
            {
                solitaire.OpeningOffset = monsters[i] is LittleSurprise ? 0 : i;
            }
        }

        return monsters.Select(monster => (monster, (string?)null)).ToArray();
    }
}

public sealed class LucienBoss : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireLucienDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act3_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("lucien_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("lucien_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("lucien_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Lucien>()];

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [M<Lucien>(), M<OminousShade>()];
}

public sealed class SadLockBoss : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireSadLockDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act3_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("sad_lock_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("sad_lock_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("sad_lock_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SadLock>()];
}









