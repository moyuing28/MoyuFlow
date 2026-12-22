namespace MoyuFlow.Server.Map.Geometry;

public enum LengthUnit { Meter, Millimeter }

public static class LengthConverter
{
    // 坐标分量、偏移和倒车位移允许负值。道路长度等业务约束由调用者校验。
    public static double ToMeters(double value, LengthUnit unit) => unit switch
    {
        LengthUnit.Meter => GeometryGuard.Finite(value),
        LengthUnit.Millimeter => GeometryGuard.Finite(value) / 1000,
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static double FromMeters(double meters, LengthUnit unit) => unit switch
    {
        LengthUnit.Meter => GeometryGuard.Finite(meters),
        LengthUnit.Millimeter => GeometryGuard.Finite(meters * 1000),
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };
}
