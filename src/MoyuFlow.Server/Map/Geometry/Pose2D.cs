using System.Runtime.CompilerServices;

namespace MoyuFlow.Server.Map.Geometry;

internal static class GeometryGuard
{
    public static double Finite(double value, [CallerArgumentExpression(nameof(value))] string? name = null) =>
        double.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(name, "坐标、长度和角度必须是有限数值。");
}

// 世界坐标单位 m，+X 向右、+Y 向上。与局部向量分开，防止把偏移当作位置平移两次。
public readonly record struct WorldPoint(double X, double Y)
{
    public double X { get; } = GeometryGuard.Finite(X);
    public double Y { get; } = GeometryGuard.Finite(Y);
}

public readonly record struct LocalOffset(double Forward, double Left)
{
    public double Forward { get; } = GeometryGuard.Finite(Forward);
    public double Left { get; } = GeometryGuard.Finite(Left);
}

// Position 和旋转基准取同一个参考点（本车为前轴中心）。位移单位 m，航向单位 rad。
public readonly record struct Pose2D(WorldPoint Position, double HeadingRadians)
{
    public double HeadingRadians { get; } = AngleConvention.NormalizeRadians(HeadingRadians);

    public WorldPoint ToWorld(LocalOffset offset)
    {
        var (sin, cos) = Math.SinCos(HeadingRadians);
        return new(Position.X + (cos * offset.Forward - sin * offset.Left),
                   Position.Y + (sin * offset.Forward + cos * offset.Left));
    }

    public LocalOffset ToLocal(WorldPoint point)
    {
        // 先减去参考点，再用旋转矩阵的转置还原前、左分量。
        var dx = point.X - Position.X;
        var dy = point.Y - Position.Y;
        var (sin, cos) = Math.SinCos(HeadingRadians);
        return new(cos * dx + sin * dy, -sin * dx + cos * dy);
    }

    public WorldPoint GeometricCenter(LocalOffset centerToReference) =>
        ToWorld(new(-centerToReference.Forward, -centerToReference.Left));
}
