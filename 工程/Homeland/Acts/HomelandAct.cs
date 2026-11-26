using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Homeland.Acts;

public sealed class HomelandAct : CrimsonSolitaire.Acts.SolitaireActTemplate<Hive>
{
    public override int Index => 1;

    public override ActAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.Homeland;

    public override Color MapTraveledColor => CrimsonSolitaire.Acts.StageArt.ChernobogTraveled;

    public override Color MapUntraveledColor => CrimsonSolitaire.Acts.StageArt.ChernobogUntraveled;

    public override Color MapBgColor => CrimsonSolitaire.Acts.StageArt.ChernobogMap;

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<Encounters.SnowPairBoss>(),
        ModelDb.Encounter<Encounters.WanderingPuppetBoss>(),
        ModelDb.Encounter<Encounters.AbandonedBoss>()
    ];

    public override IEnumerable<EventModel> AllEvents =>
        CrimsonSolitaire.SunsetCourt.Events.EventRoster.Models(CrimsonSolitaire.SunsetCourt.Events.EventRoster.ActTwo);

    public override IEnumerable<AncientEventModel> AllAncients => Vanilla.AllAncients;

    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState unlockState) =>
        Vanilla.GetUnlockedAncients(unlockState);

    public override bool IsUnlocked(UnlockState unlockState) => true;

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
        CrimsonSolitaire.Acts.SolitaireActTemplate<Hive>.RegisteredEncounters(HomelandContent.EncounterTypes);
}
