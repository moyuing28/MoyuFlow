using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using MQTTnet.Server;
using System.Net;

if (args.Length == 3 && args[0] == "listen") return await StateListener.Run(args[1], args[2]);

if (args.Length == 2 && args[0] == "ping10") return await Diagnostic.Run(args[1]);

if (args.Length != 0)
{
    Console.Error.WriteLine("无参数仅自检；只读监听使用 listen <Broker地址> <车辆编号或 all>；独立诊断使用 ping10 <Broker地址>。");
    return 2;
}

const int port = 28883;
const string prefix = "profcontrol/v2/SIM/TEST01/";
const string orderTopic = prefix + "order", stateTopic = prefix + "state";
const MqttQualityOfServiceLevel qos = MqttQualityOfServiceLevel.AtLeastOnce;
var factory = new MqttFactory();
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
var ct = timeout.Token;
using var broker = factory.CreateMqttServer(new MqttServerOptionsBuilder()
    .WithDefaultEndpoint().WithDefaultEndpointPort(port)
    .WithDefaultEndpointBoundIPAddress(IPAddress.Loopback)
    .WithDefaultEndpointBoundIPV6Address(IPAddress.IPv6Loopback).Build());

try
{
    // 只有自己的 Broker 成功启动后才能连接，端口冲突时直接退出。
    await broker.StartAsync();
    using var dispatch = factory.CreateMqttClient();
    using var vehicle = factory.CreateMqttClient();
    var order = await Subscribe(vehicle, orderTopic);
    var state = await Subscribe(dispatch, stateTopic);
    var id = Guid.NewGuid().ToString("N");
    await Send(dispatch, orderTopic, Demo.Order(id));

    // 模拟车独立解析收到的 JSON，验证几何后才回报。这里不模拟车辆运动。
    using var received = await order.WaitAsync(ct);
    var ack = Demo.Accept(received.RootElement);
    Console.WriteLine("PASS  模拟车收到订单，直线和 90° 圆弧校验通过");
    await Send(vehicle, stateTopic, ack);
    using var reply = await state.WaitAsync(ct);
    var s = reply.RootElement;
    if (s.GetProperty("orderId").GetString() != id || s.GetProperty("orderUpdateId").GetInt32() != 0
        || s.GetProperty("serialNumber").GetString() != "TEST01" || s.GetProperty("driving").GetBoolean())
        throw new InvalidDataException("状态与订单不符");
    Console.WriteLine("PASS  调度端收到匹配的 state，模拟车静止。仅验证本机 MQTT 往返。");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("自检失败：" + ex.Message);
    return 1;
}
finally { if (broker.IsStarted) await broker.StopAsync(); }

async Task<Task<JsonDocument>> Subscribe(IMqttClient client, string topic)
{
    var next = new TaskCompletionSource<JsonDocument>(TaskCreationOptions.RunContinuationsAsynchronously);
    client.ApplicationMessageReceivedAsync += e =>
    {
        var msg = e.ApplicationMessage;
        if (msg.Topic == topic && !msg.Retain)
        {
            try
            {
                var doc = JsonDocument.Parse(msg.ConvertPayloadToString());
                if (!next.TrySetResult(doc)) doc.Dispose();
            }
            catch (JsonException ex) { next.TrySetException(ex); }
        }
        return Task.CompletedTask;
    };
    await client.ConnectAsync(new MqttClientOptionsBuilder().WithTcpServer("127.0.0.1", port).Build(), ct);
    var result = await client.SubscribeAsync(new MqttClientSubscribeOptionsBuilder()
        .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(qos)).Build(), ct);
    if ((int)result.Items.Single().ResultCode >= 128) throw new IOException("订阅被拒绝");
    return next.Task;
}

async Task Send(IMqttClient client, string topic, object payload)
{
    var message = new MqttApplicationMessageBuilder().WithTopic(topic)
        .WithPayload(JsonSerializer.Serialize(payload)).WithQualityOfServiceLevel(qos)
        .WithRetainFlag(false).Build();
    var result = await client.PublishAsync(message, ct);
    if (!result.IsSuccess) throw new IOException("发布失败");
}
