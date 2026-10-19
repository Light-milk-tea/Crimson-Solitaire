using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.SunsetCourt.Acts;

public sealed class SunsetCourtAct : CrimsonSolitaire.Acts.SolitaireActTemplate<Underdocks>
{
    public override int Index => 0;

    public override ActAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.DarkAge;

    public override Color MapTraveledColor => CrimsonSolitaire.Acts.StageArt.DarkAgeTraveled;

    public override Color MapUntraveledColor => CrimsonSolitaire.Acts.StageArt.DarkAgeUntraveled;

    public override Color MapBgColor => CrimsonSolitaire.Acts.StageArt.DarkAgeMap;

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<Encounters.FallenKnightsBoss>()
    ];

    public override IEnumerable<EventModel> AllEvents => [];

    public override bool IsUnlocked(UnlockState unlockState) => unlockState.NumberOfRuns > 0;

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
        CrimsonSolitaire.Acts.SolitaireActTemplate<Underdocks>.RegisteredEncounters(SunsetCourtContent.EncounterTypes);
}
