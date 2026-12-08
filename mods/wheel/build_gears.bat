@echo off
REM Build custom Gears.asi (Logitech G920 LegacyCompat) and StopWheelFFB.exe
setlocal
set "VSDIR=C:\Program Files\Microsoft Visual Studio\2022\Community"
if not exist "%VSDIR%\MSBuild\Current\Bin\MSBuild.exe" (
  for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do set "VSDIR=%%i"
)
set "MSBUILD=%VSDIR%\MSBuild\Current\Bin\MSBuild.exe"
if not exist "%MSBUILD%" (echo MSBuild.exe not found & exit /b 1)

cd /d "%~dp0"
set "BUILDTMP=%TEMP%\GTAV_Peripherals_build\Gears"
if not exist "%BUILDTMP%\obj" mkdir "%BUILDTMP%\obj"
if not exist "%BUILDTMP%\bin" mkdir "%BUILDTMP%\bin"

echo === Building Gears.asi (Release x64) ===
"%MSBUILD%" "src\mt\Gears\Gears.vcxproj" /p:Configuration=Release /p:Platform=x64 /p:SolutionDir="%~dp0src\mt\\" /p:PreBuildEventUseInBuild=false /p:IntDir="%BUILDTMP%/obj/" /p:OutDir="%BUILDTMP%/bin/" /m /v:minimal
if errorlevel 1 (echo *** Gears.asi build FAILED & exit /b 1)

if not exist "%BUILDTMP%\bin\Gears.asi" (echo *** Built Gears.asi not found in %BUILDTMP%\bin\ & exit /b 1)
if not exist "..\peripherals" mkdir "..\peripherals"
copy /y "%BUILDTMP%\bin\Gears.asi" "..\peripherals\GTAV_Peripherals.asi" >nul || exit /b 1

if exist "src\stop_wheel_ffb\stop_wheel_ffb.cpp" (
  echo === Building StopWheelFFB.exe ===
  call "%VSDIR%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
  if not exist "assets\ManualTransmission" mkdir "assets\ManualTransmission"
  cl /nologo /O2 /MT /EHsc /W3 /DNDEBUG src\stop_wheel_ffb\stop_wheel_ffb.cpp ^
     /Fe:"assets\ManualTransmission\StopWheelFFB.exe" /link /MACHINE:X64 /OPT:REF /OPT:ICF
  if errorlevel 1 (echo *** StopWheelFFB.exe build FAILED & exit /b 1)
  if exist "stop_wheel_ffb.obj" del /q "stop_wheel_ffb.obj"
)

echo === GEARS BUILD OK ===
exit /b 0
