using Godot;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Acts;

internal static class StageArt
{
    private const string Root = "res://CrimsonSolitaire/";

    internal static ActAssetProfile DarkAge => Profile("dark_age", "dark_age_act");

    internal static ActAssetProfile Chernobog => Profile("chernobog", "chernobog_act");

    internal static readonly Color DarkAgeTraveled = new("221D16");

    internal static readonly Color DarkAgeUntraveled = new("857056");

    internal static readonly Color DarkAgeMap = new("AA906E");

    internal static readonly Color ChernobogTraveled = new("1A2836");

    internal static readonly Color ChernobogUntraveled = new("8AA0B5");

    internal static readonly Color ChernobogMap = new("3E5568");

    internal static string MapNode(string iconKey) =>
        Root + "dark_age/images/map_nodes/" + iconKey;

    internal static EncounterAssetProfile History(string iconKey) => new(
        RunHistoryIconPath: MapNode(iconKey) + ".png",
        RunHistoryIconOutlinePath: MapNode(iconKey) + "_outline.png");

    internal static EncounterAssetProfile BossRoom(string bossKey, string historyIcon, string historyOutline) =>
        BossRoom("dark_age", bossKey, historyIcon, historyOutline);

    internal static EncounterAssetProfile BossRoom(string actFolder, string bossKey, string historyIcon, string historyOutline)
    {
        string room = Root + actFolder + "/scenes/backgrounds/" + bossKey;
        return new EncounterAssetProfile(
            null,
            room + "/" + bossKey + "_background.tscn",
            room + "/layers",
            null,
            null,
            null,
            historyIcon,
            historyOutline);
    }

    private static ActAssetProfile Profile(string actFolder, string actKey)
    {
        string root = Root + actFolder;
        return new ActAssetProfile(
            root + "/scenes/backgrounds/" + actKey + "/" + actKey + "_background.tscn",
            root + "/scenes/rest_site/" + actKey + "_rest_site.tscn",
            root + "/images/map/map_top_" + actKey + ".png",
            root + "/images/map/map_middle_" + actKey + ".png",
            root + "/images/map/map_bottom_" + actKey + ".png",
            null,
            root + "/scenes/backgrounds/" + actKey + "/layers");
    }
}
