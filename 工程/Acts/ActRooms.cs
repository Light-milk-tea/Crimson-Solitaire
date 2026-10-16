using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace CrimsonSolitaire.Acts;

internal static class ActRoomPatches
{
    public static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(ActModel), "GenerateRooms"),
            prefix: new HarmonyMethod(typeof(ActRoomPatches), nameof(BeforeGenerateRooms)),
            postfix: new HarmonyMethod(typeof(ActRoomPatches), nameof(AfterGenerateRooms)));
        harmony.Patch(
            AccessTools.Method(typeof(ActModel), "ValidateRoomsAfterLoad"),
            postfix: new HarmonyMethod(typeof(ActRoomPatches), nameof(AfterValidateRoomsAfterLoad)));
        harmony.Patch(
            AccessTools.Method(typeof(RunManager), nameof(RunManager.GenerateMap)),
            prefix: new HarmonyMethod(typeof(ActRoomPatches), nameof(BeforeGenerateMap)));
    }

    private static void BeforeGenerateMap()
    {
        RunManager? run = RunManager.Instance;
        if (run == null || !run.IsInProgress)
        {
            return;
        }

        IRunState? state = AccessTools.Property(typeof(RunManager), "State")?.GetValue(run) as IRunState;
        if (state?.Act is not BloodMoon.Acts.BloodMoonAct)
        {
            return;
        }

        bool carried = state.Players.Any(player => player.Relics.Any(relic => relic is SunsetCourt.Relics.BrokenDoll));
        EncounterModel boss = carried
            ? ModelDb.Encounter<BloodMoon.Encounters.SadLockBoss>()
            : ModelDb.Encounter<BloodMoon.Encounters.LucienBoss>();
        state.Act.SetBossEncounter(boss);
    }

    private static void BeforeGenerateRooms(ActModel __instance)
    {
        if (__instance is ISolitaireActRooms)
        {
            __instance.SetSharedAncientSubset([]);
        }
    }

    private static void AfterGenerateRooms(ActModel __instance, Rng rng)
    {
        if (__instance is ISolitaireActRooms rooms)
        {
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
    void WarnIfEncounterPoolsEmpty();

    void RepairEmptyEncounterPools(Rng rng);

    void PadShortPools(Rng rng);
}
