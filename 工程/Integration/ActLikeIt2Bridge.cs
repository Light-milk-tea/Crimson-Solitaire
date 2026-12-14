using System.Collections;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;

namespace CrimsonSolitaire.Integration;

internal static class ActLikeIt2Bridge
{
    private const string RegistryTypeName = "ActLikeIt2.ActRegistry";

    private static readonly List<Type> Acts = [];
    private static Type? _registryType;
    private static bool _modelDbInitialized;
    private static bool _absentAfterInit;

    public static bool IsLoaded => RegistryType != null;

    private static Type? RegistryType
    {
        get
        {
            if (_registryType == null && !_absentAfterInit)
            {
                _registryType = FindType(RegistryTypeName);
                _absentAfterInit = _registryType == null && _modelDbInitialized;
            }

            return _registryType;
        }
    }

    public static void Install(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(ModelDb), "Init"),
            postfix: new HarmonyMethod(typeof(ActLikeIt2Bridge), nameof(AfterModelDbInit))
            {
                priority = 600
            });
    }

    public static void Register<TAct>() where TAct : ActModel
    {
        Acts.Add(typeof(TAct));
    }

    private static void AfterModelDbInit()
    {
        _modelDbInitialized = true;
        Type? registryType = RegistryType;
        foreach (Type act in Acts)
        {
            ActModel model = ModelDb.GetById<ActModel>(ModelDb.GetId(act));
            int number = model.Index + 1;
            if (registryType == null)
            {
                Log.Info($"[CrimsonSolitaire] 没有 Act Like It 2，第 {number} 幕固定用本作的，不再出现原版幕。", 2);
                continue;
            }

            try
            {
                Register(registryType, model, number);
                Log.Info($"[CrimsonSolitaire] 已把 {act.Name} 登记为第 {number} 幕的可选项。", 2);
            }
            catch (Exception exception)
            {
                Log.Error($"[CrimsonSolitaire] 无法登记到 Act Like It 2：{exception}", 2);
            }
        }
    }

    private static void Register(Type registry, ActModel act, int number)
    {
        Type registrationType = registry.Assembly.GetType("ActLikeIt2.ActRegistration")
            ?? throw new MissingMemberException("ActLikeIt2.ActRegistration");
        object registration = Activator.CreateInstance(registrationType)
            ?? throw new InvalidOperationException("ActLikeIt2.ActRegistration");
        Set(registrationType, registration, "CanonicalAct", act);
        Set(registrationType, registration, "ActNumber", number);
        Set(registrationType, registration, "OptionDescription", new LocString("acts", act.Id.Entry + ".description"));
        MethodInfo register = registry.GetMethod("Register", BindingFlags.Static | BindingFlags.Public, [registrationType])
            ?? throw new MissingMethodException("ActLikeIt2.ActRegistry", "Register");
        register.Invoke(null, [registration]);
    }

    private static void Set(Type type, object target, string property, object value)
    {
        (type.GetProperty(property) ?? throw new MissingMemberException(type.FullName, property)).SetValue(target, value);
    }

    private static Type? FindType(string fullName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
            {
                continue;
            }

            Type? type = assembly.GetType(fullName, throwOnError: false);
            if (type != null)
            {
                return type;
            }
        }

        return null;
    }
}
