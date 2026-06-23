# Horizon CenterDash

Horizon CenterDash 是一个给《极限竞速：地平线》Data Out 遥测使用的 Windows 透明置顶转速仪表。它把原游戏右下角圆形转速表改成屏幕底部的水平转速条，只保留发动机转速和挡位，方便手动挡玩家判断换挡时机。

当前版本重点优化了：

- 底部水平转速刻度和右侧圆形挡位显示。
- 读取 Forza Data Out UDP 遥测，自动跟随当前车辆最大转速、当前转速和挡位。
- 车辆红区自动识别/校准，支持 8.0、8.5、9.0 等非整段红区。
- 使用 WPF `CompositionTarget.Rendering` 与显示刷新同步，减少独立计时器造成的小卡顿。
- 透明置顶、鼠标穿透、不抢焦点、断流自动隐藏。

## 使用方法

1. 将游戏显示模式设置为无边框窗口。
2. 在游戏设置中启用 Data Out：
   - Data Out：开启
   - IP 地址：`127.0.0.1`
   - 端口：`20777`
3. 运行 `HorizonCenterDash.exe`。
4. 需要退出时，右键系统托盘图标，选择退出。

如果更换车辆后红区不匹配，按一次 `Ctrl` 触发自动校准。校准时需要保持游戏右下角原版仪表可见。

## 配置

`appsettings.json` 需要和程序放在同一目录。常用配置：

- `udpPort`：Data Out UDP 端口，默认 `20777`。
- `width`：仪表宽度。
- `bottomMargin`：距离屏幕底部的距离。
- `opacity`：整体透明度。
- `refreshRate`：内部目标刷新率配置。v5 起实际绘制跟随 WPF/显示器渲染节奏。
- `telemetryTimeoutMs`：遥测断流后自动隐藏的延迟。
- `demoMode`：没有游戏时播放模拟转速，便于预览。

## 开发验证

```powershell
dotnet test tests\HorizonCenterDash.Tests\HorizonCenterDash.Tests.csproj
dotnet run --project src\HorizonCenterDash\HorizonCenterDash.csproj -- --demo
```
