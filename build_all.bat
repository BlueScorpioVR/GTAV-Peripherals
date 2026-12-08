@echo off
REM Build all GTAV_Peripherals native binaries (HOTAS, Custom Gears, OpenXR R3+L3 Layer), WPF Manager, and Single-File EXE
setlocal
cd /d "%~dp0"

echo === [1/5] Building PeripheralsDI.dll and HOTAS_InputTester.exe ===
call "%~dp0mods\hotas\build.bat"
if errorlevel 1 exit /b 1

echo === [2/5] Building Unified GTAV_Peripherals.asi (Wheel, HOTAS, Pause ^& HUD) ===
call "%~dp0mods\wheel\build_gears.bat"
if errorlevel 1 exit /b 1

echo === [3/5] Building OpenXR R3+L3 VR Recenter Bridge Layer ===
call "%~dp0mods\openxr_recenter\build_recenter_layer.bat"
if errorlevel 1 exit /b 1

echo === [4/5] Building GTAVPeripheralsManager (Release x64) ===
dotnet build "%~dp0app\GTAVPeripheralsManager\GTAVPeripheralsManager.csproj" -c Release -p:Platform=x64
if errorlevel 1 (echo *** GTAVPeripheralsManager build FAILED & exit /b 1)

echo === [5/5] Publishing Standalone Single-File EXE (dist\GTAV_Peripherals_Setup.exe) ===
call "%~dp0publish_single_exe.bat"
if errorlevel 1 exit /b 1

echo === ALL BUILDS + SINGLE-FILE EXE OK ===
exit /b 0
