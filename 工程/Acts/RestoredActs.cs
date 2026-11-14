// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Unlocks;
using System.Collections.Generic;

namespace CrimsonSolitaire.Acts;

internal static class ActRoomPatches
{
	public static void Install(Harmony harmony)
	{
		// v0.115 多了一个 GenerateRooms(RunState) 重载，它最终会调用下面这个，所以必须写明参数类型。
		harmony.Patch(AccessTools.Method(typeof(ActModel), "GenerateRooms", [typeof(Rng), typeof(UnlockState), typeof(bool), typeof(bool)]), new HarmonyMethod(typeof(ActRoomPatches), "BeforeGenerateRooms"), new HarmonyMethod(typeof(ActRoomPatches), "AfterGenerateRooms"));
		harmony.Patch(AccessTools.Method(typeof(ActModel), "ValidateRoomsAfterLoad"), null, new HarmonyMethod(typeof(ActRoomPatches), "AfterValidateRoomsAfterLoad"));
	}

	private static void BeforeGenerateRooms(ActModel __instance)
	{
		if (__instance is ISolitaireActRooms)
		{
			__instance.SetSharedAncientSubset(new List<AncientEventModel>());
		}
	}

	private static void AfterGenerateRooms(ActModel __instance, Rng rng)
	{
		if (__instance is ISolitaireActRooms rooms)
		{
			rooms.DropVanillaEvents();
			rooms.PadShortPools(rng);
			rooms.WarnIfEncounterPoolsEmpty();
		}
	}

	private static void AfterValidateRoomsAfterLoad(ActModel __instance, Rng rng)
	{
		if (__instance is ISolitaireActRooms rooms)
		{
			rooms.RepairEmptyEncounterPools(rng);
			rooms.PadShortPools(rng);
		}
	}
}

internal interface ISolitaireActRooms
{
	void DropVanillaEvents();

	void WarnIfEncounterPoolsEmpty();

	void RepairEmptyEncounterPools(Rng rng);

	void PadShortPools(Rng rng);
}
