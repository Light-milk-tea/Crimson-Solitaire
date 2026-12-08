using CrimsonSolitaire.BloodMoon.Monsters;
using CrimsonSolitaire.SunsetCourt.Monsters;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace CrimsonSolitaire.SunsetCourt.Encounters;

public sealed class HoundPairWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Shrinker];

    protected override int Sworn => 3;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<WinterHound>(), M<WinterHound>()];
}

public sealed class KnightWeak : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override bool IsWeak => true;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<NamelessKnight>()];
}

public sealed class MortarSoloNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Crawler];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<MortarGunner>()];
}

public sealed class SicilianSoloNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Sicilian>()];
}

public sealed class BruiserSoloNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Workers];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Bruiser>()];
}

public sealed class MortarHoundNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Slugs];

    protected override int Sworn => 2;

    protected override IReadOnlyList<MonsterModel> Lineup => [M<MortarGunner>(), M<WinterHound>()];
}

public sealed class ApprenticeSoloNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Mushroom];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<BloodboilApprentice>()];
}

public sealed class BloodboilEliteSolo : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<BloodboilElite>()];
}

public sealed class VeteranElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Thieves];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<VeteranBruiser>()];
}

// 一个上易伤，一个越打越重。两个都是没练满的，血比单独出场时少。
public sealed class GangNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Sicilian>(), M<Bruiser>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
        foreach ((MonsterModel monster, _) in monsters)
        {
            if (monster is Sicilian sicilian)
            {
                sicilian.Crew = true;
            }
            else if (monster is Bruiser bruiser)
            {
                bruiser.Crew = true;
            }
        }

        return monsters;
    }
}

public sealed class FallenKnightsElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<HowlingApprentice>(), M<NamelessKnight>(), M<TrainingPincerbeast>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        IReadOnlyList<(MonsterModel, string?)> monsters = base.GenerateMonsters();
        foreach ((MonsterModel monster, _) in monsters)
        {
            if (monster is NamelessKnight knight)
            {
                knight.FallenBand = true;
            }
            else if (monster is TrainingPincerbeast beast)
            {
                beast.FallenBand = true;
            }
        }

        return monsters;
    }
}

// 原作第一层「死斗」里就有她。打多少下就返场，由你决定什么时候引爆。
public sealed class SingerSoloNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Seapunk];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<CrimsonSinger>()];
}
