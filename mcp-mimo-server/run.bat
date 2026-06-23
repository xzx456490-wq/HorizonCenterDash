@echo off
REM MiMo-V2.5 MCP Server Launcher for Windows
REM Kun will launch this script as an MCP provider.

cd /d "%~dp0"

REM Activate venv if exists
if exist venv\Scripts\activate.bat (
    call venv\Scripts\activate.bat
)

python -u server.py
