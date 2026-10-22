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
                solitaire.OpeningOffset = monsters[i] is LittleSurprise && i == 2 ? 1 : i;
            }
        }

        return monsters.Select(monster => (monster, (string?)null)).ToArray();
    }
}

public sealed class LucienBoss : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "roaring_flare",
        "talulah_boss",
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

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "roaring_flare",
        "emperors_blade_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("sad_lock_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("sad_lock_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("sad_lock_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SadLock>()];
}

public sealed class RitualNightNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<SarkazWarrior>(), M<SarkazCaster>()];
}

public sealed class BoneColdNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<YetiOperative>(), M<IceSlug>(), M<YetiCaster>()];
}

public sealed class FrostMirageElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Nibbit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<IllusoryDrone>(), M<Frostfang>()];
}

public sealed class TroupeBoxNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.None];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LittleSurprise>(), M<LittleSurprise>()];
}

public sealed class GalleryElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<CrimsonSinger>()];
}

public sealed class PropHaulElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<TheaterAssembly>()];
}

public sealed class TrioNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Jaxfruit];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<CrimsonSinger>(), M<LittleSurprise>()];
}

public sealed class HallNormal : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Ghost>(), M<Ghost>(), M<Ghost>()];
}

public sealed class EncoreElite : BloodMoonEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LaughingAudience>(), M<LaughingAudience>(), M<CrimsonSinger>()];
}
