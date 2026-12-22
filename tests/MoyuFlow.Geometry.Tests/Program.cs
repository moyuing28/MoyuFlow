using System.Text.Json;
using MoyuFlow.Server.Map.Geometry;
using MoyuFlow.Server.Vehicles;

// 独立运行，不启动 Web 服务。前端 Node 测试读取同一组世界方向和长度样例。
var path = Path.Combine(AppContext.BaseDirectory, "geometry-cases.json");
var cases = JsonSerializer.Deserialize<Cases>(File.ReadAllText(path), JsonSerializerOptions.Web)!;
var start = new WorldPoint(10, 20);
var cad = AngleConvention.Cad;
var agv = AngleConvention.Agv;

foreach (var h in cases.Headings)
{
    Near(cad.ToHeadingRadians(h.Cad), h.Radians);
    Near(agv.ToHeadingRadians(h.Agv), h.Radians);
    Near(cad.FromHeadingRadians(h.Radians), h.Cad);
    Near(agv.FromHeadingRadians(h.Radians), h.Agv);
    var pose = new Pose2D(start, agv.ToHeadingRadians(h.Agv));
    Point(pose.ToWorld(new(1, 0)), 10 + h.Dx, 20 + h.Dy);
    Point(pose.ToWorld(new(-1, 0)), 10 - h.Dx, 20 - h.Dy);
}
Point(new Pose2D(start, cad.ToHeadingRadians(0)).ToWorld(new(5, 0)), 15, 20);
Point(new Pose2D(start, agv.ToHeadingRadians(0)).ToWorld(new(5, 0)), 10, 25);
Console.WriteLine("通过  CAD、AGV 预设与前进、倒车、直线终点");

var signed = cad with { Range = AngleRange.Signed };
Near(signed.FromHeadingRadians(-Math.PI), 180);
Near(signed.FromHeadingRadians(3 * Math.PI / 2), -90);
Near(cad.FromHeadingRadians(-Math.PI / 180), 359);
Near(agv.ToHeadingRadians(-450), 0);
Near(cad.ToHeadingRadians(720), 0);
Near(cad.ToHeadingRadians(-180), Math.PI);
Near(new AngleConvention(ZeroAxis.PositiveY, Clockwise: true).ToHeadingRadians(90), 0);
Near(new AngleConvention(ZeroAxis.NegativeX).ToHeadingRadians(90), -Math.PI / 2);
Near(new AngleConvention(ZeroAxis.NegativeY).ToHeadingRadians(90), 0);
foreach (var zero in Enum.GetValues<ZeroAxis>())
foreach (var clockwise in new[] { false, true })
foreach (var range in Enum.GetValues<AngleRange>())
foreach (var angle in new[] { -720.5, -360, -180, -0.01, 0, 0.01, 179.99, 180, 270, 360, 721.2 })
{
    var convention = new AngleConvention(zero, clockwise, range);
    var radians = convention.ToHeadingRadians(angle);
    var display = convention.FromHeadingRadians(radians);
    if (radians <= -Math.PI || radians > Math.PI || (range == AngleRange.Signed
        ? display <= -180 || display > 180 : display < 0 || display >= 360))
        throw new Exception($"角度越界 {convention} {angle}° → {radians} rad → {display}°");
    Near(convention.ToHeadingRadians(display), radians);
}
Console.WriteLine("通过  四种零度方向、顺逆时针、显示范围和跨圈往返");

foreach (var length in cases.Lengths)
{
    Near(LengthConverter.ToMeters(length.Millimeters, LengthUnit.Millimeter), length.Meters);
    Near(LengthConverter.FromMeters(length.Meters, LengthUnit.Millimeter), length.Millimeters);
    Near(LengthConverter.ToMeters(length.Meters, LengthUnit.Meter), length.Meters);
    Near(LengthConverter.FromMeters(length.Meters, LengthUnit.Meter), length.Meters);
}
var frontAxle = AgvLocalAxes.ToInternal(0, 650, LengthUnit.Millimeter);
Near(frontAxle.Forward, 0.65);
Near(frontAxle.Left, 0);
var lateral = AgvLocalAxes.ToInternal(120, 650, LengthUnit.Millimeter);
Near(lateral.Left, -0.12);
var vehicle = AgvLocalAxes.FromInternal(lateral, LengthUnit.Millimeter);
Near(vehicle.XRight, 120);
Near(vehicle.YForward, 650);
var north = new Pose2D(start, Math.PI / 2);
Point(north.GeometricCenter(frontAxle), 10, 19.35);
Point(north.ToWorld(lateral), 10.12, 20.65);
foreach (var angle in new[] { 0, -Math.PI, Math.PI / 2, -0.73, 8.5 })
{
    var pose = new Pose2D(start, angle);
    Point(pose.ToWorld(default), 10, 20);
    var center = pose.GeometricCenter(lateral);
    Point(new Pose2D(center, angle).ToWorld(lateral), 10, 20);
    var local = pose.ToLocal(pose.ToWorld(lateral));
    Near(local.Forward, lateral.Forward);
    Near(local.Left, lateral.Left);
}
Console.WriteLine("通过  长度单位、车体局部轴与参考点正逆变换");

foreach (var invalid in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity })
{
    Reject(() => cad.ToHeadingRadians(invalid));
    Reject(() => agv.FromHeadingRadians(invalid));
    Reject(() => LengthConverter.ToMeters(invalid, LengthUnit.Millimeter));
    Reject(() => new WorldPoint(0, invalid));
    Reject(() => new LocalOffset(invalid, 0));
    Reject(() => new Pose2D(start, invalid));
}
Reject(() => LengthConverter.FromMeters(double.MaxValue, LengthUnit.Millimeter));
Reject(() => LengthConverter.ToMeters(1, (LengthUnit)99));
Console.WriteLine("通过  非有限数、换算溢出和未知单位");

static void Near(double actual, double expected)
{
    if (!double.IsFinite(actual) || Math.Abs(actual - expected) > 1e-10)
        throw new Exception($"期望 {expected}，实际 {actual}");
}

static void Point(WorldPoint actual, double x, double y)
{
    Near(actual.X, x);
    Near(actual.Y, y);
}

static void Reject(Action action)
{
    try { action(); }
    catch (ArgumentOutOfRangeException) { return; }
    throw new Exception("未拒绝非法输入");
}

record Cases(HeadingCase[] Headings, LengthCase[] Lengths);
record HeadingCase(double Cad, double Agv, double Radians, double Dx, double Dy);
record LengthCase(double Meters, double Millimeters);
