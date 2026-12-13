@echo off
REM Builds SplitWire-Turkey with the version in SplitWireTurkey.csproj.
REM Output: <repo>\dist\stage (ready-to-run folder), ZIP and Setup in <repo>\dist
REM Extra arguments are passed to build.ps1, e.g.:  build_simple.bat -NoInstaller
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" %*
if errorlevel 1 (
    echo.
    echo Build BASARISIZ.
    if not defined CI pause
    exit /b 1
)
echo.
echo Build basarili.
