@echo off
REM Publish GTAVPeripheralsManager + all ASIs, OpenXR bridge, assets & default INIs as a single standalone EXE
setlocal
cd /d "%~dp0"

if not exist "%~dp0mods\hotas\build\PeripheralsDI.dll" (
    call "%~dp0mods\hotas\build.bat"
    if errorlevel 1 exit /b 1
)
if not exist "%~dp0mods\peripherals\GTAV_Peripherals.asi" (
    call "%~dp0mods\wheel\build_gears.bat"
    if errorlevel 1 exit /b 1
)
if not exist "%~dp0mods\openxr_recenter\build\gtavxr_wheel_recenter.dll" (
    call "%~dp0mods\openxr_recenter\build_recenter_layer.bat"
    if errorlevel 1 exit /b 1
)

set "PUBTMP=%TEMP%\GTAV_Peripherals_build\Standalone"
if not exist "%PUBTMP%" mkdir "%PUBTMP%"
if not exist "%~dp0dist" mkdir "%~dp0dist"

echo === Publishing Standalone Single-File Executable ===
dotnet publish "%~dp0app\GTAVPeripheralsManager\GTAVPeripheralsManager.csproj" ^
    -c Release -r win-x64 --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:DebugType=None -p:DebugSymbols=false ^
    -o "%PUBTMP%"
if errorlevel 1 (echo *** Standalone single-file publish FAILED & exit /b 1)

copy /y "%PUBTMP%\GTAVPeripheralsManager.exe" "%~dp0dist\GTAV_Peripherals_Setup.exe" >nul
echo === SINGLE-FILE EXECUTABLE READY: dist\GTAV_Peripherals_Setup.exe ===
exit /b 0
