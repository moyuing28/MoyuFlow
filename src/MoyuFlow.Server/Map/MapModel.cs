using MoyuFlow.Server.Map.Geometry;

namespace MoyuFlow.Server.Map;

// 一个实例对应一份编辑中的地图。站点内容只存一份，站号索引只保存内部 ID。
public sealed class MapModel
{
    private readonly Dictionary<StationId, Station> _stations = new();
    private readonly Dictionary<int, StationId> _idsByNumber = new();
    private int _lastStationId;
    private int _lastAutoNumber;

    public double StationToleranceMeters { get; }
    public IReadOnlyCollection<Station> Stations => _stations.Values;

    // 暂用 1 mm 验证重合规则。鼠标吸附范围和界面显示精度均不参与这里的判断。
    public MapModel(double stationToleranceMeters = 0.001)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stationToleranceMeters);
        StationToleranceMeters = GeometryGuard.Finite(stationToleranceMeters);
    }

    public Station GetStation(StationId id) =>
        _stations.TryGetValue(id, out var station)
            ? station
            : throw new KeyNotFoundException($"找不到内部 ID 为 {id.Value} 的站点。");

    public Station? FindStationByNumber(int number) =>
        _idsByNumber.TryGetValue(number, out var id) ? _stations[id] : null;

    public Station AddStation(WorldPoint position, int? number = null, bool enabled = true)
    {
        if (FindStationAt(position) is { } conflict)
            throw new StationConflictException(StationConflictKind.Position, conflict);

        return InsertStation(position, number, enabled);
    }

    // 自动补站时允许复用原站。明确点中已有站点时直接按 ID 取站，不猜测屏幕距离。
    public Station GetOrAddStation(WorldPoint position) =>
        FindStationAt(position) ?? InsertStation(position, null, enabled: true);

    public Station UpdateStation(StationId id, int? number = null, WorldPoint? position = null, bool? enabled = null)
    {
        var current = GetStation(id);
        var next = current with
        {
            Number = number ?? current.Number,
            Position = position ?? current.Position,
            Enabled = enabled ?? current.Enabled
        };
        if (next == current) return current;

        // 一次编辑可同时改号、移动和启停。先完成所有校验，避免移动失败却已经改号。
        if (next.Number != current.Number) CheckNumber(next.Number);
        if (next.Position != current.Position && FindStationAt(next.Position, id) is { } conflict)
            throw new StationConflictException(StationConflictKind.Position, conflict);

        if (next.Number != current.Number)
        {
            _idsByNumber.Add(next.Number, id);
            _idsByNumber.Remove(current.Number);
        }
        _stations[id] = next;
        return next;
    }

    public void RemoveStation(StationId id)
    {
        var station = GetStation(id);
        _stations.Remove(id);
        _idsByNumber.Remove(station.Number);
    }

    private Station InsertStation(WorldPoint position, int? number, bool enabled)
    {
        // 两个计数器独立。手动指定大站号不会导致自动跳号，删除也不会回退计数。
        int assigned;
        if (number is int requested)
        {
            CheckNumber(requested);
            assigned = requested;
        }
        else
        {
            assigned = _lastAutoNumber;
            do { assigned = checked(assigned + 1); } while (_idsByNumber.ContainsKey(assigned));
        }

        // 校验失败和复用已有站点都不消耗编号。计数耗尽时禁止回绕到旧 ID。
        var id = new StationId(checked(_lastStationId + 1));
        var station = new Station(id, assigned, position, enabled);
        _stations.Add(id, station);
        _idsByNumber.Add(assigned, id);
        _lastStationId = id.Value;
        if (number is null) _lastAutoNumber = assigned;
        return station;
    }

    private void CheckNumber(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        if (FindStationByNumber(number) is { } conflict)
            throw new StationConflictException(StationConflictKind.Number, conflict);
    }

    private Station? FindStationAt(WorldPoint position, StationId? excludedId = null)
    {
        Station? closest = null;
        var bestDistance = double.PositiveInfinity;
        foreach (var station in _stations.Values)
        {
            if (station.Id == excludedId) continue;
            var distance = double.Hypot(station.Position.X - position.X, station.Position.Y - position.Y);
            // 两个站点的容差圆可能相交。选最近者，等距时按 ID 保证结果与遍历顺序无关。
            if (distance > bestDistance || !WithinTolerance(distance, station.Position, position)) continue;
            if (distance == bestDistance && closest is not null && station.Id.Value > closest.Id.Value) continue;
            closest = station;
            bestDistance = distance;
        }
        return closest;
    }

    private bool WithinTolerance(double distance, WorldPoint a, WorldPoint b)
    {
        if (distance <= StationToleranceMeters) return true;

        // 20.001 - 20 在 double 中略大于 0.001。只在边界附近补偿坐标表示误差，
        // 上限取容差的百万分之一（默认 1 nm），避免大坐标扩大判重半径，零容差仍精确比较。
        var excess = distance - StationToleranceMeters;
        if (excess > StationToleranceMeters * 1e-6) return false;
        return excess <= AxisPrecision(a.X, b.X) + AxisPrecision(a.Y, b.Y);
    }

    private static double AxisPrecision(double a, double b)
    {
        if (a == b) return 0;
        // 两个坐标各有最多半个浮点间距的舍入误差，取较大的间距作为差值误差上界。
        var magnitude = Math.Max(Math.Abs(a), Math.Abs(b));
        return magnitude - Math.BitDecrement(magnitude);
    }
}
