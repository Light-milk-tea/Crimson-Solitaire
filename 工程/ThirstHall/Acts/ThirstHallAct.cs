using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.ThirstHall.Acts;

public sealed class ThirstHallAct : CrimsonSolitaire.Acts.SolitaireActTemplate<Glory>
{
    public override int Index => 3;

    public override bool AllowInRandomActList => false;

    public override ActAssetProfile AssetProfile => CrimsonSolitaire.Acts.StageArt.ThirstHall;

    public override Color MapTraveledColor => CrimsonSolitaire.Acts.StageArt.ChernobogTraveled;

    public override Color MapUntraveledColor => CrimsonSolitaire.Acts.StageArt.ChernobogUntraveled;

    public override Color MapBgColor => CrimsonSolitaire.Acts.StageArt.ChernobogMap;

    // 地图是 SecretHallMap，不走标准生成。房间数设成 0，普通遭遇的填充循环不会跑。
    // 精英循环仍会固定抽 15 场，乌萨斯的渴求是这一幕唯一的精英。
    protected override int NumberOfWeakEncounters => 0;

    protected override int BaseNumberOfRooms => 0;

    public override IEnumerable<EncounterModel> BossDiscoveryOrder
    {
        get
        {
            EncounterModel boss = ModelDb.Encounter<Encounters.PlaywrightBoss>();
            return [boss, boss, boss];
        }
    }

    public override IEnumerable<EventModel> AllEvents => [];

    public override bool IsUnlocked(UnlockState unlockState) => true;

    public override IEnumerable<EncounterModel> GenerateAllEncounters() =>
        CrimsonSolitaire.Acts.SolitaireActTemplate<Glory>.RegisteredEncounters(ThirstHallContent.EncounterTypes);
}
