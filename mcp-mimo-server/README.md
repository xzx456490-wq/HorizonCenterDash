# MiMo-V2.5 Vision MCP Server

让 Kun Agent 能够调用小米 MiMo-V2.5 多模态模型进行图片识别和分析。

## 架构

```
Kun Agent (我)  ──MCP协议──▶  MCP Server  ──HTTP──▶  MiMo-V2.5 API
   "分析这张仪表盘"           analyze_image()         vision API
                              extract_text()
                              compare_images()
```

## 提供的工具

| 工具名 | 用途 |
|-------|------|
| `analyze_image` | 分析单张图片，自定义 prompt |
| `analyze_dashboard` | 专门分析仪表盘/UI 截图 |
| `extract_text` | OCR 提取图片中的文字 |

## 安装

```powershell
cd mcp-mimo-server
python -m venv venv
.\venv\Scripts\activate
pip install -e .
```

## 配置

```powershell
copy .env.example .env
# 编辑 .env，填入你的 MiMo API 地址和 Key
```

## 在 Kun 中配置

Kun 设置 → MCP Servers → 添加：

- **名称**: MiMo Vision
- **命令**: `python`
- **参数**: `-m mcp_mimo_server` 或直接 `C:\...\mcp-mimo-server\server.py`
- **工作目录**: `C:\Users\xxz20\Desktop\Horizon CenterDash\mcp-mimo-server`

或者用 stdio 模式：

```json
{
  "mcpServers": {
    "mimo-vision": {
      "command": "python",
      "args": ["-u", "server.py"],
      "cwd": "C:\\Users\\xxz20\\Desktop\\Horizon CenterDash\\mcp-mimo-server",
      "env": {
        "MIMO_API_BASE_URL": "https://your-endpoint/v1",
        "MIMO_API_KEY": "sk-your-key",
        "MIMO_MODEL": "MiMo-V2.5"
      }
    }
  }
}
```

## 联动效果

配置好后，Kun Agent 就能自动调用图片识别。例如：

> **你**: 分析 artifact 里的仪表盘截图，看看和 design-qa.md 的设计稿有哪些差异

> **Kun**: [自动调用 analyze_dashboard 工具] → [拿到 MiMo 分析结果] → [对比设计文档] → [列出差异和建议]
