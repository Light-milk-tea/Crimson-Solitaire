using CrimsonSolitaire.ThirstHall.Acts;
using CrimsonSolitaire.ThirstHall.Encounters;
using HarmonyLib;

namespace CrimsonSolitaire.ThirstHall;

internal static class ThirstHallContent
{
    internal static readonly Type[] EncounterTypes =
    [
        typeof(SingerSoloNormal),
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
    }
}
