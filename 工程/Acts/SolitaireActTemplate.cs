using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Acts;

public abstract class SolitaireActTemplate<TVanilla> : ModActTemplate, ISolitaireActRooms
    where TVanilla : ActModel
{
    private static readonly MethodInfo AddWithoutRepeatingTags = AccessTools.Method(typeof(ActModel), "AddWithoutRepeatingTags");
    private static readonly MethodInfo WeakEncountersGetter = AccessTools.PropertyGetter(typeof(ActModel), "NumberOfWeakEncounters");
    private static readonly MethodInfo BaseRoomsGetter = AccessTools.PropertyGetter(typeof(ActModel), "BaseNumberOfRooms");

    private const int EliteEncounterCount = 15;

    protected static TVanilla Vanilla => ModelDb.Act<TVanilla>();

    public override bool IsDefault => false;

    public override bool AllowInRandomActList => !Integration.ActLikeIt2Bridge.IsLoaded;

    public override string[] BgMusicOptions => Vanilla.BgMusicOptions;

    public override string[] MusicBankPaths => Vanilla.MusicBankPaths;

    public override string AmbientSfx => Vanilla.AmbientSfx;

    protected override int NumberOfWeakEncounters => (int)WeakEncountersGetter.Invoke(Vanilla, null)!;

    protected override int BaseNumberOfRooms => (int)BaseRoomsGetter.Invoke(Vanilla, null)!;

    public override string ChestSpineResourcePath => Vanilla.ChestSpineResourcePath;

    public override string ChestSpineSkinNameNormal => Vanilla.ChestSpineSkinNameNormal;

    public override string ChestSpineSkinNameStroke => Vanilla.ChestSpineSkinNameStroke;

    public override string ChestOpenSfx => Vanilla.ChestOpenSfx;

    public override Color MapTraveledColor => Vanilla.MapTraveledColor;

    public override Color MapUntraveledColor => Vanilla.MapUntraveledColor;

    public override Color MapBgColor => Vanilla.MapBgColor;

    public override IEnumerable<AncientEventModel> AllAncients => [ModelDb.AncientEvent<Neow>()];

    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState unlockState) => AllAncients;

    protected override void ApplyActDiscoveryOrderModifications(UnlockState unlockState)
    {
    }

    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng)
    {
        return Vanilla.GetMapPointTypes(mapRng);
    }

    protected static IEnumerable<EncounterModel> RegisteredEncounters(IEnumerable<Type> encounterTypes)
    {
        return encounterTypes
            .OrderBy(type => type.FullName ?? type.Name, StringComparer.Ordinal)
            .Select(type => ModelDb.GetById<EncounterModel>(ModelDb.GetId(type)))
            .ToArray();
    }

    public void DropVanillaEvents()
    {
        _rooms.events.RemoveAll(evt =>
            evt.GetType().Namespace?.StartsWith("CrimsonSolitaire.", StringComparison.Ordinal) != true);
    }

    public void RepairEmptyEncounterPools(Rng rng)
    {
        bool normalEmpty = _rooms.normalEncounters.Count == 0;
        bool eliteEmpty = _rooms.eliteEncounters.Count == 0;
        if (!normalEmpty && !eliteEmpty)
        {
            return;
        }

        if (normalEmpty)
        {
            RunState? run = RunManager.Instance.DebugOnlyGetState();
            bool multiplayer = run != null && run.Players.Count > 1;
            Fill(_rooms.normalEncounters, AllWeakEncounters, NumberOfWeakEncounters, rng);
            Fill(_rooms.normalEncounters, AllRegularEncounters, GetNumberOfRooms(multiplayer) - NumberOfWeakEncounters, rng);
        }

        if (eliteEmpty)
        {
            Fill(_rooms.eliteEncounters, AllEliteEncounters, EliteEncounterCount, rng);
        }

        Log.Warn($"[CrimsonSolitaire] {Id.Entry}: 存档里的遭遇池是空的，已重新填上。", 2);
    }

    public void PadShortPools(Rng rng)
    {
        RunState? run = RunManager.Instance.DebugOnlyGetState();
        bool multiplayer = run != null && run.Players.Count > 1;
        int rooms = GetNumberOfRooms(multiplayer);
        if (_rooms.normalEncounters.Count < rooms)
        {
            EncounterModel[] pool = AllWeakEncounters.Concat(AllRegularEncounters).ToArray();
            Fill(_rooms.normalEncounters, pool, rooms - _rooms.normalEncounters.Count, rng);
        }

        if (_rooms.eliteEncounters.Count < EliteEncounterCount)
        {
            Fill(_rooms.eliteEncounters, AllEliteEncounters, EliteEncounterCount - _rooms.eliteEncounters.Count, rng);
        }
    }

    public void WarnIfEncounterPoolsEmpty()
    {
        RunState? run = RunManager.Instance.DebugOnlyGetState();
        bool multiplayer = run != null && run.Players.Count > 1;
        int rooms = GetNumberOfRooms(multiplayer);
        if ((rooms > 0 && _rooms.normalEncounters.Count == 0) || _rooms.eliteEncounters.Count == 0)
        {
            Log.Error($"[CrimsonSolitaire] {Id.Entry}: 生成的遭遇池是空的。普通 {_rooms.normalEncounters.Count}，精英 {_rooms.eliteEncounters.Count}。", 2);
        }
    }

    private static void Fill(List<EncounterModel> target, IEnumerable<EncounterModel> pool, int count, Rng rng)
    {
        GrabBag<EncounterModel> bag = new();
        for (int i = 0; i < count; i++)
        {
            if (!bag.Any())
            {
                foreach (EncounterModel encounter in pool)
                {
                    bag.Add(encounter, 1.0);
                }
            }

            AddWithoutRepeatingTags.Invoke(null, [target, bag, rng]);
        }
    }
}
