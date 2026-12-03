using MegaCrit.Sts2.Core.Map;

namespace CrimsonSolitaire.ThirstHall.Acts;

/// <summary>
/// 渴欲大厅只有四个节点，排成一条直线：商店、精英、火堆、首领。
/// 商店是起点，不放进格子。格子第 0 行留空，避免和起点撞同一个坐标。
/// 精英在第 1 行，火堆在第 2 行。首领的行号等于格子高度，和原版地图一样，站在火堆上就能走到。
/// </summary>
internal sealed class SecretHallMap : ActMap
{
    private const int Width = 7;
    private const int Center = 3;

    public override MapPoint BossMapPoint { get; }

    public override MapPoint StartingMapPoint { get; }

    protected override MapPoint?[,] Grid { get; }

    public SecretHallMap()
    {
        MapPointType[] rooms = [MapPointType.Elite, MapPointType.RestSite];
        Grid = new MapPoint?[Width, rooms.Length + 1];
        StartingMapPoint = new MapPoint(Center, 0)
        {
            PointType = MapPointType.Shop,
            CanBeModified = false
        };

        MapPoint previous = StartingMapPoint;
        for (int i = 0; i < rooms.Length; i++)
        {
            MapPoint point = new(Center, i + 1)
            {
                PointType = rooms[i],
                CanBeModified = false
            };
            Grid[Center, i + 1] = point;
            previous.AddChildPoint(point);
            previous = point;
        }

        BossMapPoint = new MapPoint(Center, GetRowCount())
        {
            PointType = MapPointType.Boss,
            CanBeModified = false
        };
        previous.AddChildPoint(BossMapPoint);
        startMapPoints.Add(Grid[Center, 1]!);
    }
}
