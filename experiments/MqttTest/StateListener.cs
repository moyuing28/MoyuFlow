using MQTTnet;
using MQTTnet.Client;
using System.Text.Json;
using System.Text.RegularExpressions;

// 只订阅指定车辆，不复用调度器或车辆的 ClientId，不设置遗嘱，不发布应用消息。
static class StateListener
{
    public static async Task<int> Run(string host, string selection)
    {
        if (!Regex.IsMatch(selection, @"\A[A-Za-z0-9_-]{1,64}\z")) return 2;
        var ids = selection == "all"
            ? Enumerable.Range(1, 10).Select(id => id.ToString("D2"))
            : new[] { selection };
        var topics = ids.ToDictionary(id => $"profcontrol/v2/409/{id}/state");
        using var client = new MqttFactory().CreateMqttClient();
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
        client.ApplicationMessageReceivedAsync += e =>
        {
            var m = e.ApplicationMessage;
            if (m.Retain || !topics.TryGetValue(m.Topic, out var serial)) return Task.CompletedTask;
            try
            {
                using var doc = JsonDocument.Parse(m.ConvertPayloadToString());
                var s = doc.RootElement;
                if (s.ValueKind != JsonValueKind.Object) throw new JsonException();
                if (s.TryGetProperty("serialNumber", out var sn) && sn.ToString() != serial)
                {
                    Console.Error.WriteLine("报文车号与主题不符，已忽略。");
                    return Task.CompletedTask;
                }
                static string Field(JsonElement obj, string key) =>
                    obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var val)
                    ? val.GetRawText() : "?";
                s.TryGetProperty("agvPosition", out var pos);
                s.TryGetProperty("batteryState", out var battery);
                Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} 车={serial} headerId={Field(s,"headerId")} 时间={Field(s,"timestamp")} 行驶={Field(s,"driving")} 定位={Field(pos,"positionInitialized")} X={Field(pos,"x")} Y={Field(pos,"y")} θ={Field(pos,"theta")} 电量={Field(battery,"batteryCharge")} 订单={Field(s,"orderId")}");
            }
            catch (JsonException) { Console.Error.WriteLine("收到无效 JSON。"); }
            return Task.CompletedTask;
        };
        try
        {
            var options = new MqttClientOptionsBuilder().WithClientId("mf-"+Guid.NewGuid().ToString("N")[..16])
                .WithTcpServer(host,1883).WithCleanSession().Build();
            await client.ConnectAsync(options, stop.Token);
            // 精确订阅十个主题，避免通配符收到范围外的车辆。
            var request = new MqttClientSubscribeOptionsBuilder();
            foreach (var topic in topics.Keys)
                request.WithTopicFilter(f => f.WithTopic(topic));
            var result = await client.SubscribeAsync(request.Build(), stop.Token);
            if (result.Items.Count != topics.Count || result.Items.Any(item => (int)item.ResultCode >= 128))
                throw new IOException("订阅未全部成功，结束监听。");
            Console.WriteLine($"已订阅 {string.Join(", ", topics.Values)} 的 state，等待新报文。Ctrl+C 退出。");
            while (client.IsConnected) await Task.Delay(500,stop.Token);
            Console.Error.WriteLine("连接已断开。");
            return 1;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { return 0; }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }
}
