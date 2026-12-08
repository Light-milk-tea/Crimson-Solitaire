using MegaCrit.Sts2.Core.Models.Dread;
using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Encounters;

public abstract class SunsetEncounter : ModEncounterTemplate
{
    public override bool IsValidForAct(ActModel act) => this is not CrimsonSolitaire.Acts.IEventOnlyEncounter;

    protected abstract IReadOnlyList<MonsterModel> Lineup { get; }

    // 大于 0 时，全场都带同仇：有同伴倒下就涨这么多力量。
    protected virtual int Sworn => 0;

    public override IEnumerable<MonsterModel> AllPossibleMonsters => Lineup;

    public override EncounterAssetProfile AssetProfile => RunHistoryIcons.ForRoom(RoomType);

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        MonsterModel[] monsters = Lineup.Select(monster => monster.ToMutable()).ToArray();
        for (int i = 0; i < monsters.Length; i++)
        {
            if (monsters[i] is SolitaireMonster solitaire)
            {
                solitaire.OpeningOffset = i;
                solitaire.Sworn = Sworn;
            }
        }

        return monsters.Select(monster => (monster, (string?)null)).ToArray();
    }

    protected static MonsterModel M<T>() where T : MonsterModel => ModelDb.Monster<T>();
}

public sealed class PincersWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<TrainingPincerbeast>(), M<TrainingPincerbeast>(), M<TrainingPincerbeast>()];
}

public sealed class GhostLeadNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<GhostLeader>(), M<Ghost>()];
}

public sealed class ColossusBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireColossusDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("colossus_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("colossus_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("colossus_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<LostColossus>()];
}

// 原作第三层「似曾相识」的主角。
public sealed class DejaVuBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireDejaVuDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("w_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("w_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("w_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WMercenary>()];
}

public sealed class JetBoss : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Boss;

    public override DominionModel GetDominion() => ModelDb.Dominion<CrimsonSolitaireJetDominion>();

    protected override bool UseActCombatBackground => false;

    public override EncounterAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.BossRoom(
        "act1_boss",
        CrimsonSolitaire.Acts.StageArt.MapNode("jet_boss_icon") + ".png",
        CrimsonSolitaire.Acts.StageArt.MapNode("jet_boss_icon") + "_outline.png");

    public override string BossNodePath => CrimsonSolitaire.Acts.StageArt.MapNode("jet_boss_icon");

    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<JetMan>()];
}
