using MoyuFlow.Server.Map.Geometry;

namespace MoyuFlow.Server.Map;

// 工程内的稳定引用。与显示站号使用不同类型，避免改号时误把站号当作道路端点。
public readonly record struct StationId(int Value);

// 位置沿用世界坐标（m，+X 向右、+Y 向上）。编辑后按 Id 重新读取最新值。
public sealed record Station(StationId Id, int Number, WorldPoint Position, bool Enabled);

public enum StationConflictKind { Number, Position }

public sealed class StationConflictException(StationConflictKind kind, Station conflictingStation)
    : InvalidOperationException(kind == StationConflictKind.Number
        ? $"站号 {conflictingStation.Number} 已被占用。"
        : $"目标位置与站点 {conflictingStation.Number} 重合。")
{
    public StationConflictKind Kind { get; } = kind;
    public Station ConflictingStation { get; } = conflictingStation;
}
