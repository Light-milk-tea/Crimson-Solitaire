using Godot;
using STS2RitsuLib.Scaffolding.Content;

namespace CrimsonSolitaire.Acts;

internal static class StageArt
{
    private const string Root = "res://CrimsonSolitaire/";

    // 每一幕都有自己的两间房：actN_hall 是普通战，actN_boss 是首领战。
    // 图由 tools/build_stage_backgrounds.py 生成。地图和篝火暂时还是原来的。
    internal static ActAssetProfile SunsetCourt => Profile("act1_hall", "dark_age", "dark_age_act");

    internal static ActAssetProfile Homeland => Profile("act2_hall", "chernobog", "chernobog_act");

    internal static ActAssetProfile ThirstHall => Profile("act4_hall", "chernobog", "chernobog_act");

    internal static ActAssetProfile BloodMoon
    {
        get
        {
            ActAssetProfile glory = ContentAssetProfiles.FromVanillaActId("glory");
            return new ActAssetProfile(
                RoomScene("act3_hall"),
                glory.RestSiteBackgroundPath,
                glory.MapTopBgPath,
                glory.MapMidBgPath,
                glory.MapBotBgPath,
                glory.ChestSpineResourcePath,
                RoomLayers("act3_hall"));
        }
    }

    private static string RoomScene(string room) => Root + "stage/" + room + "/" + room + "_background.tscn";

    private static string RoomLayers(string room) => Root + "stage/" + room + "/layers";

    internal static readonly Color DarkAgeTraveled = new("221D16");

    internal static readonly Color DarkAgeUntraveled = new("857056");

    internal static readonly Color DarkAgeMap = new("AA906E");

    // 底图用解包原图，不再重绘。节点图标仍会拿 MapBgColor 做着色，
    // 所以这个颜色跟原图的灰蓝一致，不再染成暖黄。
    internal static readonly Color ChernobogTraveled = new("1A2836");

    internal static readonly Color ChernobogUntraveled = new("8AA0B5");

    internal static readonly Color ChernobogMap = new("8E98A3");

    internal static string MapNode(string iconKey) =>
        Root + "dark_age/images/map_nodes/" + iconKey;

    internal static EncounterAssetProfile History(string iconKey) => new(
        RunHistoryIconPath: MapNode(iconKey) + ".png",
        RunHistoryIconOutlinePath: MapNode(iconKey) + "_outline.png");

    internal static EncounterAssetProfile BossRoom(string room, string historyIcon, string historyOutline) => new(
        null,
        RoomScene(room),
        RoomLayers(room),
        null,
        null,
        null,
        historyIcon,
        historyOutline);

    private static ActAssetProfile Profile(string room, string actFolder, string actKey)
    {
        string root = Root + actFolder;
        return new ActAssetProfile(
            RoomScene(room),
            root + "/scenes/rest_site/" + actKey + "_rest_site.tscn",
            root + "/images/map/map_top_" + actKey + ".png",
            root + "/images/map/map_middle_" + actKey + ".png",
            root + "/images/map/map_bottom_" + actKey + ".png",
            null,
            RoomLayers(room));
    }
}
