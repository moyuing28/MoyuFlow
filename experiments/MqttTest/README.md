# 单车 MQTT 可行性实验

在仓库根目录执行 `dotnet run --project experiments/MqttTest`。首次还原需要 NuGet。两行 PASS 和退出码 0 表示测试通过。此项目独立于正式服务，不需要启动 ProfControl、Mosquitto、网页或 ROS。

## 验证范围

Program.cs 用 MQTTnet 启动仅回环监听的临时 Broker（28883），两名客户端通过 TCP 分别扮演调度端和模拟车。仅使用 profcontrol/v2/SIM/TEST01 下的 order 和 state，QoS 1，不保留消息。启动失败则退出，不回退到其他 Broker。无参数自检不读取现场地址。Demo.cs 生成合成报文，校验固定的直线和左转轨迹，再以相同订单号和更新号回复静止状态。

这验证了 MQTT 和 JSON 字段子集。模拟车是本项目自己的测试替身，未调用原 ROS 代码。回报只表示匹配，不代表车辆接受、到达或停车。样例缺少完整报头、动作和现场地图条件，不可用于实车。

## 参考工程阅读记录

- InitScript/VDA5050Init/script.cs 注册车辆属性。script/VDA5050/RecvData.cs 的 MqttInit 同时出现本地服务和指定 Broker 的客户端。后者按车辆属性订阅 state、connection、factsheet。需要确认实际部署启用哪条连接。
- script/VDA5050/EventInit.cs 为 order 组包，订单发布 QoS 1。主题前缀为 profcontrol/{version}/{manufacturer}/{serialNumber}，序号按字符串保留前导零。
- 车端 moter1117/src/vda5050_connector/launch/mqtt.launch 加载 config/mqtt_bridge.yaml，JSON 桥把 order 送至 /order_from_mc。vda5050_connector.cpp 对订单号、更新号等有校验，处理后经 /order 到运动节点。/state 经桥返回 MQTT。部署时还需确认启动文件和命名空间。
- move/CMakeLists.txt 指向 moving_260918.cpp。4166 行用 degree == 0 判断直线。软件端直线给空 trajectory，需验证桥接默认值。软件端圆弧标记 999，控制点为起点、圆心、终点。车端 4286 行读取下标 1，随后计算半径。非零分支还可能遇到三次曲线，不能一概按圆弧处理。现场圆心另有换轴和平移，未验证。
- 即时动作存在单复数差异。EventInit.cs 和 ClearFault.cs 发 instantActions，mqtt_bridge.yaml 订阅 instantAction。先核查实际运行配置与转发规则，不能假定暂停或取消有效。

## 下一步

在断开底盘与生产网络的 ROS 测试环境，使用隔离 Broker 和脱敏样例验证原桥接、订单校验、重复订单及状态反馈。先核对实际运行的 Topic 和坐标约定，再单独安排实车只读验证。正式后端复用 MQTT 客户端及协议映射，测试 Broker 和模拟回包仅留在实验中。


## 手动只读监听

经授权后在根目录执行 `dotnet run --project experiments/MqttTest -- listen <Broker地址> <车辆编号>`，替换两个占位符，保留车号前导零。该入口直接进入 StateListener.cs，使用随机客户端 ID、匿名 TCP 1883，只订阅 profcontrol/v2/409/车辆编号/state。不会启动本机自检、发布订单或写日志文件。仅在受信网络使用，连接不加密。忽略订阅时下发的保留消息，问号代表字段缺失。Ctrl+C 结束。订阅成功不代表收到车辆状态，需对照连续 headerId、时间戳及车号。禁止自动测试使用生产 Broker。

## 多车监听和独立诊断

以下命令仅供获准的隔离环境手动使用，生产联调需另行授权。用实际主机名替换 HOST。匿名 TCP 1883，无 TLS。

- `dotnet run --project experiments/MqttTest -- listen HOST all` 精确订阅 01 至 10 共十个 state 主题，只读。单车时用 02 等编号替换 all。
- `dotnet run --project experiments/MqttTest -- ping10 HOST` 只向 moyuflow/diagnostics/10/ping 发布一条 QoS 1、非保留的 JSON。先在监控端订阅，按 id 核对。QoS 1 可能重复投递。该主题不在车辆控制链路内，不验证车端接收。

两个入口各自独立，不带参数仍执行本机自检。
