using CrimsonSolitaire.Acts;
using CrimsonSolitaire.SunsetCourt.Encounters;
using CrimsonSolitaire.SunsetCourt.Events;
using Godot;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;

namespace CrimsonSolitaire.SunsetCourt.Acts;

public sealed class SunsetCourtAct : SolitaireActTemplate<Underdocks>
{
	public override int Index => 0;

	public override ActAssetProfile AssetProfile => StageArt.SunsetCourt;

	public override Color MapTraveledColor => StageArt.DarkAgeTraveled;

	public override Color MapUntraveledColor => StageArt.DarkAgeUntraveled;

	public override Color MapBgColor => StageArt.DarkAgeMap;

	public override IEnumerable<EncounterModel> BossDiscoveryOrder => [
		ModelDb.Encounter<ColossusBoss>(),
		ModelDb.Encounter<JetBoss>(),
		ModelDb.Encounter<DejaVuBoss>()];

	public override IEnumerable<EventModel> AllEvents => EventRoster.Models(EventRoster.ActOne);

	public override bool IsUnlocked(UnlockState unlockState)
	{
		return true;
	}

	public override IEnumerable<EncounterModel> GenerateAllEncounters()
	{
		return SolitaireActTemplate<Underdocks>.RegisteredEncounters(SunsetCourtContent.EncounterTypes);
	}
}
