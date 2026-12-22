using MoyuFlow.Server.Map.Geometry;

namespace MoyuFlow.Server.Vehicles;

// 仅转换现有 AGV 的车体局部向量。世界位置、现场原点和协议航向不经过这里。
public static class AgvLocalAxes
{
    public static LocalOffset ToInternal(double xRight, double yForward, LengthUnit unit) =>
        new(LengthConverter.ToMeters(yForward, unit), -LengthConverter.ToMeters(xRight, unit));

    public static (double XRight, double YForward) FromInternal(LocalOffset offset, LengthUnit unit) =>
        (-LengthConverter.FromMeters(offset.Left, unit), LengthConverter.FromMeters(offset.Forward, unit));
}
