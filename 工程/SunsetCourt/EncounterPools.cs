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

public sealed class KnightPairNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Knights];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<NamelessKnight>(), M<NamelessKnight>()];
}

public sealed class MortarHoundNormal : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Monster;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Slugs];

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

public sealed class GangElite : SunsetEncounter
{
    public override RoomType RoomType => RoomType.Elite;

    public override IEnumerable<EncounterTag> Tags => [EncounterTag.Exoskeletons];

    protected override IReadOnlyList<MonsterModel> Lineup => [M<Sicilian>(), M<Bruiser>()];
}
