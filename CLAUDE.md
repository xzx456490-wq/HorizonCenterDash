# Horizon CenterDash

《极限竞速：地平线 6》底部中央转速仪表 overlay。C# / .NET 8 WPF 应用，通过 UDP 读取游戏 Data Out 遥测，渲染动态转速刻度、RPM 和挡位。

## 架构

```
src/HorizonCenterDash/
├── Telemetry/          UDP 接收 + Forza 数据包解析
├── Presentation/       转速表渲染 (TachometerControl, TachometerScale)
├── Calibration/        红区检测 (RedZoneArcDetector)
├── Configuration/      appsettings.json 配置模型
├── App.xaml            WPF 应用入口
└── MainWindow.xaml     主窗口（无边框 overlay）

tests/HorizonCenterDash.Tests/   xUnit 单元测试

mcp-mimo-server/        MCP Server：MiMo-V2.5 Vision Bridge
                        → 给 Kun/Claude Code 提供图片分析能力
```

## 构建与运行

```powershell
# 构建
dotnet build src\HorizonCenterDash\HorizonCenterDash.csproj

# 运行（Demo 模式，不需要游戏）
dotnet run --project src\HorizonCenterDash\HorizonCenterDash.csproj -- --demo

# 测试
dotnet test tests\HorizonCenterDash.Tests\HorizonCenterDash.Tests.csproj
```

## MCP Server（MiMo Vision）

`mcp-mimo-server/` 是一个 MCP stdio server，把 MiMo-V2.5 的多模态能力暴露为两个工具：

- `analyze_image` — 分析单张或多张图片
- `compare_images` — 并排比较图片（before/after, UI diff）

Claude Code 已在 `.claude/settings.local.json` 中配置好此 MCP server。启动对话后 MCP 工具自动可用。

配置方式：复制 `mcp-mimo-server/.env.example` 为 `.env`，填入 MiMo API key。

## 设计参考

- 参考截图：`微信图片_20260622181720_520_15.png`（全屏 HUD）和 `微信图片_20260622182619_521_15.jpg`（近景仪表）
- 设计 QA：`design-qa.md`（v3 passed）
- 视觉对比：`artifacts/` 目录

## 约束

- 接收地址固定为 `127.0.0.1`，不接收局域网/公网数据
- 断流超过配置时间自动隐藏仪表
- 红区起点 = EngineMaxRpm - 1000，支持半格起点
- .NET 8，C# latest，Nullable enable，TreatWarningsAsErrors
