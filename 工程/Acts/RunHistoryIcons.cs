using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Acts;

internal static class RunHistoryIcons
{
    internal static EncounterAssetProfile ForRoom(RoomType roomType) =>
        Vanilla(roomType == RoomType.Elite ? "elite" : "monster");

    internal static EncounterAssetProfile Vanilla(string name) => new(
        RunHistoryIconPath: "res://images/ui/run_history/" + name + ".png",
        RunHistoryIconOutlinePath: "res://images/ui/run_history/" + name + "_outline.png");

    internal static EncounterAssetProfile Custom(string icon, string outline) => new(
        RunHistoryIconPath: icon,
        RunHistoryIconOutlinePath: outline);
}
