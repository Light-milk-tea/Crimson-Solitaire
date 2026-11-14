using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;

namespace CrimsonSolitaire.Acts;

internal static class HiddenAct
{
    public static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(ActModel), nameof(ActModel.GetRandomList)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(KeepThreeActs)));
        harmony.Patch(
            AccessTools.Method(typeof(ActModel), nameof(ActModel.GetDefaultList)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(KeepThreeDefaults)));
        harmony.Patch(
            AccessTools.Method(typeof(RunManager), nameof(RunManager.EnterNextAct)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(BeforeNextAct)));
        harmony.Patch(
            AccessTools.Method(typeof(ActModel), nameof(ActModel.CreateMap)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(UseSecretHallMap)));
    }

    private static bool UseSecretHallMap(ActModel __instance, ref ActMap __result)
    {
        if (__instance is not ThirstHall.Acts.ThirstHallAct)
        {
            return true;
        }

        __result = new ThirstHall.Acts.SecretHallMap();
        return false;
    }

    private static bool KeepThreeActs(ref IEnumerable<ActModel> __result, Rng rng, UnlockState unlockState, bool isMultiplayer)
    {
        IReadOnlyList<IReadOnlyList<ActModel>> actsByIndex = ModelDb.ActsByIndex;
        List<ActModel> list = [];
        int count = Math.Min(3, actsByIndex.Count);
        for (int i = 0; i < count; i++)
        {
            ActModel? discovered = null;
            List<ActModel> pool = [];
            foreach (ActModel item in actsByIndex[i])
            {
                if (!item.IsUnlocked(unlockState))
                {
                    continue;
                }

                if (!item.IsDefault && !isMultiplayer && !SaveManager.Instance.Progress.DiscoveredActs.Contains(item.Id) && TestMode.IsOff)
                {
                    discovered = item;
                    break;
                }

                pool.Add(item);
            }

            list.Add(discovered ?? rng.NextItem(pool) ?? throw new InvalidOperationException($"No unlocked acts for index {i}!"));
        }

        __result = list;
        return false;
    }

    private static bool KeepThreeDefaults(ref IReadOnlyList<ActModel> __result)
    {
        IReadOnlyList<IReadOnlyList<ActModel>> actsByIndex = ModelDb.ActsByIndex;
        List<ActModel> list = [];
        int count = Math.Min(3, actsByIndex.Count);
        for (int i = 0; i < count; i++)
        {
            ActModel? act = null;
            foreach (ActModel item in actsByIndex[i])
            {
                if (item.IsDefault)
                {
                    act = item;
                    break;
                }
            }

            list.Add(act ?? throw new InvalidOperationException($"No default act for index {i}!"));
        }

        __result = list;
        return false;
    }

    private static void BeforeNextAct(RunManager __instance)
    {
        PropertyInfo? stateProperty = AccessTools.Property(typeof(RunManager), "State");
        if (stateProperty?.GetValue(__instance) is not RunState state || state.CurrentActIndex != 2)
        {
            return;
        }

        if (state.Acts.Count > 3 || state.Acts.Any(act => act.Index >= 3))
        {
            return;
        }

        bool held = state.Players.Any(player => player.Relics.Any(relic => relic is ThirstHall.Relics.FirstPage));
        if (!held)
        {
            return;
        }

        List<ActModel> acts = state.Acts.ToList();
        acts.Add(ModelDb.Act<ThirstHall.Acts.ThirstHallAct>());
        AccessTools.Property(typeof(RunState), "Acts").SetValue(state, acts);
        Log.Info("[CrimsonSolitaire] 持有初幕，血月长廊之后进入渴欲大厅。", 2);
    }
}
