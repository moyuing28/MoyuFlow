using System.Runtime.CompilerServices;
using MoyuFlow.Server.Map;
using MoyuFlow.Server.Map.Geometry;

// 每组使用独立的离线地图。任何断言失败都会使控制台程序以非零状态退出。
Run("改号和移动后仍按原 ID 解析端点", StableReferences);
Run("删除不重排，旧 ID 不复用，自动站号跳过占用", NumberAllocation);
Run("站号必须是正整数且唯一，失败不消耗编号", InvalidNumbers);
Run("重合移动整步拒绝，停用站仍保留站号和位置", AtomicUpdate);
Run("重合按世界距离判断，包含毫米边界", WorldDistance);
Run("坐标平移后的毫米边界与浮点误差上限", DistancePrecision);
Run("自动补站复用最近站点，等距时结果稳定", ReuseStation);
Run("容差按地图隔离，支持精确比较并拒绝非法值", MapIsolation);

static void StableReferences()
{
    var map = new MapModel();
    var a = map.AddStation(new(0, 0));
    var b = map.AddStation(new(0, 2));
    Equal(1, a.Number);
    Equal(2, b.Number);
    Equal(true, a.Enabled);
    // 模拟将来道路仅保存端点 ID。原站号即使分配给新站，端点也不能跟着换站。
    var endpoints = (Start: a.Id, End: b.Id);
    var updated = map.UpdateStation(a.Id, number: 42, position: new(-1, 0), enabled: false);
    Equal(a.Id, updated.Id);
    Equal(null, map.FindStationByNumber(1));
    Equal(updated, map.FindStationByNumber(42));
    var other = map.AddStation(new(1, 0), number: 1);
    Equal(other, map.FindStationByNumber(1));
    Equal(42, map.GetStation(endpoints.Start).Number);
    Equal(new WorldPoint(-1, 0), map.GetStation(endpoints.Start).Position);
    Equal(false, map.GetStation(endpoints.Start).Enabled);
    Equal(b, map.GetStation(endpoints.End));
    Equal(3, map.Stations.Count);
}

static void NumberAllocation()
{
    var map = new MapModel();
    var a = map.AddStation(new(0, 0));
    var b = map.AddStation(new(1, 0));
    map.UpdateStation(a.Id, number: 3);
    var c = map.AddStation(new(2, 0));
    Equal(4, c.Number);
    map.RemoveStation(b.Id);
    Equal(3, map.GetStation(a.Id).Number);
    Equal(4, map.GetStation(c.Id).Number);
    Equal(null, map.FindStationByNumber(2));
    map.RemoveStation(c.Id);
    var d = map.AddStation(c.Position);
    Equal(c.Id.Value + 1, d.Id.Value);
    Equal(5, d.Number);
    Reject<KeyNotFoundException>(() => map.GetStation(c.Id));
    Reject<KeyNotFoundException>(() => map.UpdateStation(c.Id, number: 10));
    Reject<KeyNotFoundException>(() => map.RemoveStation(c.Id));
    map.AddStation(b.Position, number: int.MaxValue);
    Equal(6, map.AddStation(new(3, 0)).Number);
}

static void InvalidNumbers()
{
    var map = new MapModel();
    var a = map.AddStation(new(0, 0), number: 17);
    var b = map.AddStation(new(1, 0));
    Equal(1, b.Number);
    Equal(b, map.UpdateStation(b.Id, b.Number, b.Position));
    foreach (var invalid in new[] { 0, -1, int.MinValue })
    {
        Reject<ArgumentOutOfRangeException>(() => map.AddStation(new(2, 0), invalid));
        Reject<ArgumentOutOfRangeException>(() => map.UpdateStation(b.Id, invalid));
    }
    Conflict(StationConflictKind.Number, a, () => map.AddStation(new(2, 0), a.Number));
    Conflict(StationConflictKind.Number, a, () => map.UpdateStation(b.Id, a.Number, new(3, 0), false));
    Equal(a, map.FindStationByNumber(17));
    Equal(b, map.GetStation(b.Id));
    var c = map.AddStation(new(2, 0));
    Equal(2, c.Number);
    Equal(b.Id.Value + 1, c.Id.Value);
}

static void AtomicUpdate()
{
    var map = new MapModel();
    var a = map.AddStation(new(4, 0));
    var b = map.AddStation(new(0, 0));
    a = map.UpdateStation(a.Id, number: 19, enabled: false);
    Conflict(StationConflictKind.Number, a, () => map.AddStation(new(8, 0), 19));
    Conflict(StationConflictKind.Position, a, () => map.AddStation(a.Position));
    Conflict(StationConflictKind.Position, a, () => map.UpdateStation(b.Id, 20, new(4, -0.0005), false));
    Equal(b, map.GetStation(b.Id));
    Equal(b, map.FindStationByNumber(b.Number));
    Equal(null, map.FindStationByNumber(20));
    // 允许微调自身坐标，重合校验须排除正在编辑的站点。
    var moved = map.UpdateStation(b.Id, position: new(0.0001, 0));
    Equal(new WorldPoint(0.0001, 0), moved.Position);
    Equal(2, map.Stations.Count);
}

static void WorldDistance()
{
    var map = new MapModel();
    var mm = LengthConverter.ToMeters(1, LengthUnit.Millimeter);
    var origin = map.AddStation(new(0, 0));
    Conflict(StationConflictKind.Position, origin, () => map.AddStation(new(-mm, 0)));
    Conflict(StationConflictKind.Position, origin, () => map.AddStation(new(0.0006, 0.0008)));
    // 两轴分别小于 1 mm，斜向距离却大于 1 mm。
    var diagonal = map.AddStation(new(0.0008, 0.0008));
    Equal(2, diagonal.Number);
    Equal(2, diagonal.Id.Value);
}

static void DistancePrecision()
{
    foreach (var y in new[] { 0d, 20, -20, 1_000_000 })
    {
        var map = new MapModel();
        var a = map.AddStation(new(10, y));
        Conflict(StationConflictKind.Position, a, () => map.AddStation(new(10, y + 0.001)));
        Conflict(StationConflictKind.Position, a, () => map.AddStation(new(10, y - 0.001)));
        map.AddStation(new(10, y + 0.001001));
        Equal(2, map.Stations.Count);
    }
    var precise = new MapModel();
    precise.AddStation(new(0, 0));
    precise.AddStation(new(0, 0.001 + 1e-12));
    // 极大坐标的两个相邻 double 可能相距数米，仍应视为两站。
    precise.AddStation(new(1e16, 0));
    precise.AddStation(new(Math.BitIncrement(1e16), 0));
    Equal(4, precise.Stations.Count);
}

static void ReuseStation()
{
    var map = new MapModel(stationToleranceMeters: 1);
    var removed = map.AddStation(new(-5, 0));
    var a = map.AddStation(new(0, 0), enabled: false);
    map.RemoveStation(removed.Id);
    var b = map.AddStation(new(1.5, 0));
    Equal(b, map.GetOrAddStation(new(0.9, 0)));
    Equal(a, map.GetOrAddStation(new(0.75, 0)));
    Equal(a, map.GetOrAddStation(a.Position));
    Equal(2, map.Stations.Count);
    var c = map.GetOrAddStation(new(5, 0));
    Equal(b.Id.Value + 1, c.Id.Value);
    Equal(b.Number + 1, c.Number);
    Equal(c, map.FindStationByNumber(c.Number));
}

static void MapIsolation()
{
    foreach (var invalid in new[] { -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        Reject<ArgumentOutOfRangeException>(() => new MapModel(invalid));

    var first = new MapModel(stationToleranceMeters: 0);
    var second = new MapModel();
    var a = first.AddStation(new(0, 0));
    Conflict(StationConflictKind.Position, a, () => first.AddStation(a.Position));
    first.AddStation(new(0, 0.00001));
    var b = second.AddStation(new(0, 0));
    Equal(1, b.Id.Value);
    Equal(1, b.Number);
    Conflict(StationConflictKind.Position, b, () => second.AddStation(new(0, 0.00001)));
    Equal(2, first.Stations.Count);
    Equal(1, second.Stations.Count);
}

static void Run(string name, Action test)
{
    test();
    Console.WriteLine($"通过  {name}");
}

static void Equal<T>(T expected, T actual, [CallerArgumentExpression(nameof(actual))] string? expression = null)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{expression} 期望 {expected}，实际 {actual}");
}

static T Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T exception) { return exception; }
    throw new Exception($"应拒绝操作并报告 {typeof(T).Name}");
}

static void Conflict(StationConflictKind kind, Station station, Action action)
{
    var error = Reject<StationConflictException>(action);
    Equal(kind, error.Kind);
    Equal(station, error.ConflictingStation);
    Equal(true, error.Message.Contains(station.Number.ToString()));
}
