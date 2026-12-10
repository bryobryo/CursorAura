@echo off
if not exist "%~dp0CursorAura.exe" (
    echo Please build CursorAura first using Build-and-Run.cmd.
    pause
    exit /b 1
)
start "" /wait "%~dp0CursorAura.exe" --restore
if errorlevel 1 pause
