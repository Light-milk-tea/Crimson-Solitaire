using CrimsonSolitaire.ThirstHall.Acts;
using CrimsonSolitaire.ThirstHall.Encounters;
using HarmonyLib;

namespace CrimsonSolitaire.ThirstHall;

internal static class ThirstHallContent
{
    internal static readonly Type[] EncounterTypes =
    [
        typeof(UrsusHungerElite),
        typeof(PlaywrightBoss)
    ];

    internal static void Register(STS2RitsuLib.Content.ModContentRegistry registry)
    {
        registry.RegisterAct<ThirstHallAct>();
        foreach (Type encounter in EncounterTypes)
        {
            registry.RegisterActEncounter(typeof(ThirstHallAct), encounter);
        }
    }

    internal static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(MegaCrit.Sts2.Core.Saves.Managers.ProgressSaveManager), "ObtainCharUnlockEpoch"),
            new HarmonyMethod(typeof(ThirstHallContent), nameof(OnlyVanillaActs)));
    }

    // 角色解锁只看前三幕，原版遇到第四幕会往日志里报错。
    private static bool OnlyVanillaActs(int act) => act < 3;
}
