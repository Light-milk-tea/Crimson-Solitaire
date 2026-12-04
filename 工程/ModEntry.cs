using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using STS2RitsuLib.Content;

namespace CrimsonSolitaire;

[ModInitializer("Initialize")]
public static class ModEntry
{
    public const string ModId = "CrimsonSolitaire";

    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        ModContentRegistry registry = ModContentRegistry.For(ModId);
        SunsetCourt.SunsetCourtContent.Register(registry);
        Homeland.HomelandContent.Register(registry);
        BloodMoon.BloodMoonContent.Register(registry);
        ThirstHall.ThirstHallContent.Register(registry);

        Harmony harmony = new("CrimsonSolitaire");
        Integration.ActLikeIt2Bridge.Install(harmony);
        Audio.SolitaireSfx.Install(harmony);
        Audio.SolitaireMusic.Install(harmony);
        Acts.ActRoomPatches.Install(harmony);
        Acts.HiddenAct.Install(harmony);
        SunsetCourt.SunsetCourtContent.Install(harmony);
        Homeland.HomelandContent.Install(harmony);
        BloodMoon.BloodMoonContent.Install(harmony);
        ThirstHall.ThirstHallContent.Install(harmony);

        Log.Info("[CrimsonSolitaire] 已加载落阳庭院、故土残躯和血月长廊。", 2);
    }

    internal static IEnumerable<Type> ConcreteTypes<TBase>(string rootNamespace)
    {
        return typeof(ModEntry).Assembly.GetTypes()
            .Where(type => !type.IsAbstract
                && typeof(TBase).IsAssignableFrom(type)
                && type.Namespace != null
                && (type.Namespace == rootNamespace || type.Namespace.StartsWith(rootNamespace + ".", StringComparison.Ordinal)))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);
    }
}
