using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.BloodMoon.Acts;

public sealed class BloodMoonAct : CrimsonSolitaire.Acts.SolitaireActTemplate<Glory>
{
    public override int Index => 2;

    public override ActAssetProfile AssetProfile => ContentAssetProfiles.FromVanillaActId("glory");

    public override IEnumerable<EncounterModel> BossDiscoveryOrder =>
    [
        ModelDb.Encounter<Encounters.LucienBoss>(),
        ModelDb.Encounter<Encounters.SadLockBoss>()
    ];

    public override IEnumerable<EventModel> AllEvents => [];

    public override IEnumerable<AncientEventModel> AllAncients => Vanilla.AllAncients;

    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState unlockState) =>
        Vanilla.GetUnlockedAncients(unlockState);

    public override bool IsUnlocked(UnlockState unlockState) => true;

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
        CrimsonSolitaire.Acts.SolitaireActTemplate<Glory>.RegisteredEncounters(BloodMoonContent.EncounterTypes);
}
