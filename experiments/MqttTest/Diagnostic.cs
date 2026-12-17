using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using System.Text.Json;

static class Diagnostic
{
    // 仅允许固定的诊断主题，没有控制字段、自动重试或遗嘱。
    public static async Task<int> Run(string host)
    {
        const string topic = "moyuflow/diagnostics/10/ping";
        using var client = new MqttFactory().CreateMqttClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var id = Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.Serialize(new { type = "ping", vehicle = "10", id, utc = DateTimeOffset.UtcNow });
        try
        {
            var options = new MqttClientOptionsBuilder().WithTcpServer(host, 1883)
                .WithClientId("mf-" + id[..16]).WithCleanSession().Build();
            await client.ConnectAsync(options, timeout.Token);
            var message = new MqttApplicationMessageBuilder().WithTopic(topic).WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .WithRetainFlag(false).Build();
            Console.WriteLine($"{topic} {payload}");
            var result = await client.PublishAsync(message, timeout.Token);
            if (!result.IsSuccess) throw new IOException(result.ReasonCode.ToString());
            Console.WriteLine("Broker 已确认诊断消息。请对照监控端 id 核实，不能据此判断车辆在线。");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"未确认发送结果，第 {id} 号诊断消息：{ex.Message}");
            return 1;
        }
    }
}
