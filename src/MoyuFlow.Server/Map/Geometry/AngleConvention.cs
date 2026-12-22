namespace MoyuFlow.Server.Map.Geometry;

public enum ZeroAxis { PositiveX, PositiveY, NegativeX, NegativeY }
public enum AngleRange { Unsigned, Signed }

// 工程输入和显示用度。内部航向始终从世界 +X 起算，逆时针为正，单位 rad。
public readonly record struct AngleConvention(
    ZeroAxis Zero, bool Clockwise = false, AngleRange Range = AngleRange.Unsigned)
{
    public static AngleConvention Cad => new(ZeroAxis.PositiveX);
    public static AngleConvention Agv => new(ZeroAxis.PositiveY);

    private double ZeroDegrees => Zero switch
    {
        ZeroAxis.PositiveX => 0,
        ZeroAxis.PositiveY => 90,
        ZeroAxis.NegativeX => 180,
        ZeroAxis.NegativeY => -90,
        _ => throw new ArgumentOutOfRangeException(nameof(Zero))
    };

    public double ToHeadingRadians(double degrees)
    {
        // 先去掉整圈，避免较大的输入在加零点偏角时丢失精度。
        var relative = GeometryGuard.Finite(degrees) % 360;
        var world = ZeroDegrees + (Clockwise ? -relative : relative);
        return SignedTurn(world, 360) * (Math.PI / 180);
    }

    public double FromHeadingRadians(double radians)
    {
        var relative = NormalizeRadians(radians) * (180 / Math.PI) - ZeroDegrees;
        var degrees = SignedTurn(Clockwise ? -relative : relative, 360);
        return Range switch
        {
            AngleRange.Signed => degrees,
            AngleRange.Unsigned => degrees < 0 ? (degrees + 360) % 360 : degrees,
            _ => throw new ArgumentOutOfRangeException(nameof(Range))
        };
    }

    public static double NormalizeRadians(double radians) =>
        SignedTurn(GeometryGuard.Finite(radians), Math.Tau);

    // 半圈统一取正值，使 -X 唯一表示为 π。清除负零，避免界面出现 -0°。
    private static double SignedTurn(double value, double turn)
    {
        var angle = value % turn;
        if (angle <= -turn / 2) return angle + turn;
        if (angle > turn / 2) return angle - turn;
        return angle == 0 ? 0 : angle;
    }
}
