@echo off
REM Build HOTAS_InputTester.exe and PeripheralsDI.dll (x64 Release, static CRT)
setlocal
set "VSDIR=C:\Program Files\Microsoft Visual Studio\2022\Community"
if not exist "%VSDIR%\VC\Auxiliary\Build\vcvars64.bat" (
  for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do set "VSDIR=%%i"
)
call "%VSDIR%\VC\Auxiliary\Build\vcvars64.bat" >nul || (echo vcvars64 failed & exit /b 1)

cd /d "%~dp0"
set "OBJTMP=%TEMP%\GTAV_Peripherals_build\hotas\obj"
if not exist build mkdir build
if not exist "%OBJTMP%" mkdir "%OBJTMP%"

set CFLAGS=/nologo /std:c++17 /O2 /MT /EHsc /W4 /WX /permissive- /DNDEBUG /DWIN32_LEAN_AND_MEAN /DNOMINMAX /I src

echo === Building HOTAS_InputTester.exe ===
cl %CFLAGS% src\InputTester.cpp /Fo:"%OBJTMP%\\" /Fe:build\HOTAS_InputTester.exe ^
   /link /MACHINE:X64 /SUBSYSTEM:CONSOLE /OPT:REF /OPT:ICF dinput8.lib dxguid.lib user32.lib
if errorlevel 1 (echo *** HOTAS_InputTester.exe build FAILED & exit /b 1)

echo === Building PeripheralsDI.dll ===
cl %CFLAGS% /LD src\PeripheralsDI.cpp /Fo:"%OBJTMP%\\" /Fe:build\PeripheralsDI.dll ^
   /link /MACHINE:X64 /OPT:REF /OPT:ICF /IMPLIB:"%OBJTMP%\PeripheralsDI.lib" ^
   dinput8.lib dxguid.lib user32.lib ole32.lib
if errorlevel 1 (echo *** PeripheralsDI.dll build FAILED & exit /b 1)

echo === HOTAS + DI BRIDGE BUILD OK ===
exit /b 0
