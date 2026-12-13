@echo off
setlocal
REM Asks for a version, writes it into SplitWireTurkey.csproj and builds the
REM ZIP + Setup. The results are also copied to your Desktop.
cd /d "%~dp0"
echo ========================================
echo SplitWire-Turkey Version Builder
echo ========================================
echo.
set "version_number=%~1"
if "%version_number%"=="" set /p "version_number=Lutfen versiyon numarasini girin (orn: 1.5.8): "
if "%version_number%"=="" (
    echo Hata: Versiyon numarasi bos olamaz!
    pause
    exit /b 1
)
for /f "usebackq delims=" %%D in (`powershell -NoProfile -Command "[Environment]::GetFolderPath('Desktop')"`) do set "DESKTOP=%%D"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Version "%version_number%" -UpdateSources -CopyTo "%DESKTOP%"
if errorlevel 1 (
    echo.
    echo Build BASARISIZ.
    pause
    exit /b 1
)
echo.
echo ========================================
echo Tum islemler basariyla tamamlandi! (%version_number%)
echo ZIP ve Setup: dist klasoru ve Masaustu
echo ========================================
pause
