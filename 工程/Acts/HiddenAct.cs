using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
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
            // 要赶在 Act Like It 2 判断“还有没有下一幕”之前把第四幕接上。
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(BeforeNextAct)) { priority = Priority.First });
        harmony.Patch(
            AccessTools.Method(typeof(RunManager), nameof(RunManager.EnterAct)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(CallTheLock)) { priority = Priority.First });
        harmony.Patch(
            AccessTools.Method(typeof(ActModel), nameof(ActModel.CreateMap)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(UseSecretHallMap)));
        harmony.Patch(
            AccessTools.Method(typeof(RoomSet), nameof(RoomSet.FromSave)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(FillMissingLists)));
        harmony.Patch(
            AccessTools.Method(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready)),
            transpiler: new HarmonyMethod(typeof(HiddenAct), nameof(RestLikeActThree)));
        harmony.Patch(
            AccessTools.Method(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling)),
            prefix: new HarmonyMethod(typeof(HiddenAct), nameof(ScaleLikeActThree)));
    }

    // 联机的血量和格挡倍率也只写到第三幕，不补的话联机进第四幕的战斗会抛异常卡死。
    private static void ScaleLikeActThree(ref int actIndex) => actIndex = Math.Min(actIndex, 2);

    // 篝火边的角色只有前三幕的动作，第四幕沿用第三幕的，否则原版会直接报错、角色不动也选不中。
    private static IEnumerable<CodeInstruction> RestLikeActThree(IEnumerable<CodeInstruction> code)
    {
        foreach (CodeInstruction step in code)
        {
            yield return step;
            if (step.operand is MethodInfo { Name: "get_CurrentActIndex" })
            {
                yield return new CodeInstruction(OpCodes.Ldc_I4_2);
                yield return CodeInstruction.Call(typeof(Math), nameof(Math.Min), [typeof(int), typeof(int)]);
            }
        }
    }

    // 存档会省掉空列表。渴欲大厅没有事件也没有普通战，不补上就读不回来。
    private static void FillMissingLists(SerializableRoomSet save)
    {
        save.EventIds ??= [];
        save.NormalEncounterIds ??= [];
        save.EliteEncounterIds ??= [];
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

    // 装了本作就只走本作的三幕，不和原版幕混抽。别的 mod 登记的幕照样进池。
    // 装了 Act Like It 2 时本作的幕不进这个池，由玩家在岔路上自己选。
    private static IReadOnlyList<ActModel> WithoutVanilla(IReadOnlyList<ActModel> acts)
    {
        ActModel[] modded = acts.Where(act => act.GetType().Assembly != typeof(ActModel).Assembly).ToArray();
        return modded.Length > 0 ? modded : acts;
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
            foreach (ActModel item in WithoutVanilla(actsByIndex[i]))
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

    // 带着残破的玩偶走进血月长廊，大锁会来找它。放在进幕这一刻做，选幕 mod 重排过房间也不会漏。
    private static void CallTheLock(RunManager __instance, int currentActIndex)
    {
        if (AccessTools.Property(typeof(RunManager), "State")?.GetValue(__instance) is not RunState state
            || currentActIndex < 0 || currentActIndex >= state.Acts.Count
            || state.Acts[currentActIndex] is not BloodMoon.Acts.BloodMoonAct act
            || !state.Players.Any(player => player.Relics.Any(relic => relic is SunsetCourt.Relics.BrokenDoll)))
        {
            return;
        }

        EncounterModel sadLock = ModelDb.Encounter<BloodMoon.Encounters.SadLockBoss>();
        EncounterModel first = act.BossEncounter;
        if (first.Id == sadLock.Id)
        {
            return;
        }

        if (act.SecondBossEncounter?.Id == sadLock.Id)
        {
            act.SetSecondBossEncounter(first);
        }

        act.SetBossEncounter(sadLock);
    }

    private static void BeforeNextAct(RunManager __instance)
    {
        PropertyInfo? stateProperty = AccessTools.Property(typeof(RunManager), "State");
        if (stateProperty?.GetValue(__instance) is not RunState state || state.CurrentActIndex != 2)
        {
            return;
        }

        // 极速模式的地图是固定的一条线，换成别的地图会直接报错。
        if (state.GameMode == GameMode.Blitz)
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
        // 开局时没有这一幕，房间要在这里现生成，否则加载这一幕的资源时会因为没有首领而报错。
        ActModel hall = ModelDb.Act<ThirstHall.Acts.ThirstHallAct>().ToMutable();
        acts.Add(hall);
        AccessTools.Property(typeof(RunState), "Acts").SetValue(state, acts);
        hall.GenerateRooms(state);
        Log.Info("[CrimsonSolitaire] 持有初幕，血月长廊之后进入渴欲大厅。", 2);
    }
}
