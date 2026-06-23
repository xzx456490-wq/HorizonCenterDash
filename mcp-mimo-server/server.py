"""
MCP Server: MiMo-V2.5 Vision Bridge
====================================
Exposes MiMo-V2.5 multimodal capabilities as MCP tools so the Kun agent
can call image analysis directly without manual model switching.

Usage:
  1. Copy .env.example to .env and fill in your MiMo API details.
  2. Install: pip install -e .
  3. Run:    mcp-mimo
  4. Or:     python server.py

Then configure Kun to launch this server as an MCP provider.
"""

import base64
import io
import json
import logging
import os
import sys
from pathlib import Path
from typing import Any

import httpx
from dotenv import load_dotenv
from mcp.server import Server
from mcp.server.stdio import stdio_server
from mcp.types import (
    CallToolResult,
    ImageContent,
    TextContent,
    Tool,
)

# ── config ──────────────────────────────────────────────────────────────────

# Load .env from the same directory as this script (not CWD)
_env_path = Path(__file__).resolve().parent / ".env"
load_dotenv(_env_path)

API_BASE = os.getenv("MIMO_API_BASE_URL", "").rstrip("/")
API_KEY  = os.getenv("MIMO_API_KEY", "")
MODEL    = os.getenv("MIMO_MODEL", "MiMo-V2.5")
TIMEOUT  = float(os.getenv("MIMO_TIMEOUT", "60"))
MAX_TOKENS = int(os.getenv("MIMO_MAX_TOKENS", "2048"))
MAX_IMAGE_SIZE = int(os.getenv("MIMO_MAX_IMAGE_SIZE", "2048"))

logging.basicConfig(
    level=logging.INFO,
    format="[mimo-mcp] %(levelname)s %(message)s",
    stream=sys.stderr,
)
log = logging.getLogger("mimo-mcp")


# ── image helpers ───────────────────────────────────────────────────────────

def _resize_if_needed(image_bytes: bytes, max_size: int) -> bytes:
    """Downscale an image so its longest edge ≤ max_size, preserving aspect ratio."""
    try:
        from PIL import Image
    except ImportError:
        log.warning("Pillow not installed; skipping resize.  pip install Pillow")
        return image_bytes

    img = Image.open(io.BytesIO(image_bytes))
    w, h = img.size
    if max(w, h) <= max_size:
        return image_bytes

    scale = max_size / max(w, h)
    new_size = (int(w * scale), int(h * scale))
    log.info("Resizing image %dx%d → %dx%d", w, h, *new_size)
    img = img.resize(new_size, Image.LANCZOS)

    buf = io.BytesIO()
    fmt = img.format or "JPEG"
    img.save(buf, format=fmt)
    return buf.getvalue()


def _image_to_data_url(path: str) -> str:
    """Read an image file and return a data: URL (base64)."""
    p = Path(path)
    if not p.exists():
        raise FileNotFoundError(f"Image not found: {path}")

    ext = p.suffix.lower()
    mime_map = {
        ".png":  "image/png",
        ".jpg":  "image/jpeg",
        ".jpeg": "image/jpeg",
        ".gif":  "image/gif",
        ".webp": "image/webp",
        ".bmp":  "image/bmp",
    }
    mime = mime_map.get(ext, "image/jpeg")

    raw = p.read_bytes()
    raw = _resize_if_needed(raw, MAX_IMAGE_SIZE)
    b64 = base64.b64encode(raw).decode("ascii")
    return f"data:{mime};base64,{b64}"


# ── API call ────────────────────────────────────────────────────────────────

async def _call_mimo(prompt: str, image_paths: list[str]) -> str:
    """Send a multimodal chat completion request to MiMo."""

    # Build content array: text + images
    content: list[dict[str, Any]] = [{"type": "text", "text": prompt}]
    for img_path in image_paths:
        data_url = _image_to_data_url(img_path)
        content.append({
            "type": "image_url",
            "image_url": {"url": data_url, "detail": "high"},
        })

    body = {
        "model": MODEL,
        "messages": [{"role": "user", "content": content}],
        "max_tokens": MAX_TOKENS,
        "temperature": 0.3,
    }

    headers = {
        "api-key": API_KEY,
        "Content-Type": "application/json",
    }

    url = f"{API_BASE}/chat/completions"
    log.info("→ POST %s  model=%s  images=%d  prompt_len=%d",
             url, MODEL, len(image_paths), len(prompt))

    async with httpx.AsyncClient(timeout=TIMEOUT) as client:
        resp = await client.post(url, json=body, headers=headers)
        log.info("← %d %s", resp.status_code, resp.reason_phrase[:80])

        if resp.status_code != 200:
            detail = resp.text[:500]
            raise RuntimeError(f"MiMo API error {resp.status_code}: {detail}")

        data = resp.json()
        return data["choices"][0]["message"]["content"]


# ── MCP server ──────────────────────────────────────────────────────────────

server = Server("mimo-vision")


@server.list_tools()
async def list_tools() -> list[Tool]:
    return [
        Tool(
            name="analyze_image",
            description=(
                "Analyze one or more images using MiMo-V2.5 vision model. "
                "Provide image file paths and a text prompt describing what "
                "to look for. Returns MiMo's analysis as text. "
                "Use this for UI review, screenshot analysis, diagram reading, "
                "OCR, visual QA, design feedback, and any image understanding task."
            ),
            inputSchema={
                "type": "object",
                "properties": {
                    "image_paths": {
                        "type": "array",
                        "items": {"type": "string"},
                        "description": "Absolute or workspace-relative paths to image files (png, jpg, webp, etc.)",
                    },
                    "prompt": {
                        "type": "string",
                        "description": "What to analyze / look for in the images. Be specific.",
                    },
                },
                "required": ["image_paths", "prompt"],
            },
        ),
        Tool(
            name="compare_images",
            description=(
                "Compare two or more images side-by-side using MiMo-V2.5. "
                "Great for before/after comparisons, UI diffing, and design reviews."
            ),
            inputSchema={
                "type": "object",
                "properties": {
                    "image_paths": {
                        "type": "array",
                        "items": {"type": "string"},
                        "description": "Two or more image paths to compare",
                    },
                    "prompt": {
                        "type": "string",
                        "description": "What aspects to compare (layout, colors, regressions, etc.)",
                    },
                },
                "required": ["image_paths", "prompt"],
            },
        ),
    ]


@server.call_tool()
async def call_tool(name: str, arguments: dict[str, Any]) -> list[TextContent | ImageContent]:
    if not API_BASE or not API_KEY:
        return [TextContent(
            type="text",
            text="❌ MiMo MCP server not configured. Copy .env.example to .env and fill in MIMO_API_BASE_URL and MIMO_API_KEY.",
        )]

    image_paths = arguments.get("image_paths", [])
    prompt = arguments.get("prompt", "")

    if not image_paths:
        return [TextContent(type="text", text="❌ No image_paths provided.")]
    if not prompt:
        return [TextContent(type="text", text="❌ No prompt provided.")]

    try:
        result = await _call_mimo(prompt, image_paths)
        return [TextContent(type="text", text=result)]
    except FileNotFoundError as e:
        return [TextContent(type="text", text=f"❌ {e}")]
    except Exception as e:
        log.exception("Tool call failed")
        return [TextContent(type="text", text=f"❌ MiMo API call failed: {e}")]


async def main():
    log.info("Starting MiMo-V2.5 MCP server  (model=%s  endpoint=%s)", MODEL, API_BASE)
    async with stdio_server() as (reader, writer):
        await server.run(reader, writer, server.create_initialization_options())


if __name__ == "__main__":
    import asyncio
    asyncio.run(main())
