// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.Acts;
using CrimsonSolitaire.BloodMoon.Encounters;
using CrimsonSolitaire.SunsetCourt.Events;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;

namespace CrimsonSolitaire.BloodMoon.Acts;

public sealed class BloodMoonAct : SolitaireActTemplate<Glory>
{
	public override int Index => 2;

	public override ActAssetProfile AssetProfile => StageArt.BloodMoon;

	public override IEnumerable<EncounterModel> BossDiscoveryOrder => [
		ModelDb.Encounter<SadLockBoss>(),
		ModelDb.Encounter<MouthpieceBoss>(),
		ModelDb.Encounter<LucienBoss>()];

	public override IEnumerable<EventModel> AllEvents => EventRoster.Models(EventRoster.ActThree);

	public override IEnumerable<AncientEventModel> AllAncients => SolitaireActTemplate<Glory>.Vanilla.AllAncients;

	public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState unlockState)
	{
		return SolitaireActTemplate<Glory>.Vanilla.GetUnlockedAncients(unlockState);
	}

	public override bool IsUnlocked(UnlockState unlockState)
	{
		return true;
	}

	public override IEnumerable<EncounterModel> GenerateAllEncounters()
	{
		return SolitaireActTemplate<Glory>.RegisteredEncounters(BloodMoonContent.EncounterTypes);
	}
}
