using System.Text.Json;

// 仅测试协议字段子集。虚拟地图单位 m，X 向右、Y 向上，以后轴中心为参考点，逆时针为正。
static class Demo
{
    static object Node(string nodeId, int sequenceId, double x, double y) =>
        new { nodeId, sequenceId, released = true, nodePosition = new { x, y, mapId = "SIM" } };

    public static object Order(string id) => new
    {
        manufacturer = "SIM", serialNumber = "TEST01", orderId = id, orderUpdateId = 0,
        nodes = new[] { Node("A",0,0,0), Node("B",2,4,0), Node("C",4,7,3) },
        edges = new object[] {
            new { edgeId="AB", sequenceId=1, startNodeId="A", endNodeId="B", released=true, trajectory=new {} },
            new { edgeId="BC", sequenceId=3, startNodeId="B", endNodeId="C", released=true,
                trajectory=new { degree=999, controlPoints=new[] {
                    new {x=4,y=0,weight=1.0}, new {x=4,y=3,weight=1.0}, new {x=7,y=3,weight=1.0}
                } } }
        }
    };

    public static object Accept(JsonElement order)
    {
        var edges = order.GetProperty("edges");
        var nodes = order.GetProperty("nodes");
        var line = edges[0].GetProperty("trajectory");
        var arc = edges[1].GetProperty("trajectory");
        var points = arc.GetProperty("controlPoints");
        static (double,double) XY(JsonElement p) => (p.GetProperty("x").GetDouble(),p.GetProperty("y").GetDouble());
        // 固定样例的起点、圆心、终点应形成半径 3 m 的左转，直线与弧相切。
        if (line.EnumerateObject().Any() || arc.GetProperty("degree").GetInt32()!=999
            || points.GetArrayLength()!=3 || XY(points[0])!=(4,0) || XY(points[1])!=(4,3) || XY(points[2])!=(7,3)
            || XY(nodes[0].GetProperty("nodePosition"))!=(0,0)
            || XY(nodes[1].GetProperty("nodePosition"))!=XY(points[0])
            || XY(nodes[2].GetProperty("nodePosition"))!=XY(points[2]))
            throw new InvalidDataException("轨迹与固定样例不符");
        return new { serialNumber=order.GetProperty("serialNumber").GetString(),
            orderId=order.GetProperty("orderId").GetString(), orderUpdateId=order.GetProperty("orderUpdateId").GetInt32(),
            lastNodeId="A", driving=false };
    }
}
