@echo off
cd /d "%~dp0"
net session >nul 2>&1
if %errorlevel% neq 0 (
    set "ZAPRET_LAUNCHER=%~f0"
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath $env:ZAPRET_LAUNCHER -Verb RunAs"
    exit /b
)
chcp 65001 >nul
sc stop zapret >nul 2>&1
taskkill /f /im winws2.exe >nul 2>&1
sc delete zapret >nul 2>&1
if exist "C:\Program Files\Cloudflare\Cloudflare WARP\warp-cli.exe" (
    "C:\Program Files\Cloudflare\Cloudflare WARP\warp-cli.exe" --accept-tos disconnect >nul 2>&1
    "C:\Program Files\Cloudflare\Cloudflare WARP\warp-cli.exe" --accept-tos tunnel ip reset >nul 2>&1
)
netsh advfirewall firewall delete rule name="Block-Broken-IPv6" >nul 2>&1
echo Done. Zapret removed.
pause