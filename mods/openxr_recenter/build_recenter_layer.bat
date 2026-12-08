@echo off
REM Build gtavxr_wheel_recenter.dll (R3+L3 native OpenXR shortcut bridge, zero SDK deps)
setlocal
set "VSDIR=C:\Program Files\Microsoft Visual Studio\2022\Community"
if not exist "%VSDIR%\VC\Auxiliary\Build\vcvars64.bat" (
  for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -property installationPath`) do set "VSDIR=%%i"
)
call "%VSDIR%\VC\Auxiliary\Build\vcvars64.bat" >nul || (echo vcvars64 failed & exit /b 1)

cd /d "%~dp0"
set "OBJTMP=%TEMP%\GTAV_Peripherals_build\openxr\obj"
if not exist build mkdir build
if not exist "%OBJTMP%" mkdir "%OBJTMP%"

echo === Building gtavxr_wheel_recenter.dll (Native R3+L3 OpenXR Bridge) ===
cl /nologo /std:c++17 /O2 /MT /EHsc /W4 /WX /permissive- /DNDEBUG src\gtavxr_wheel_recenter.cpp ^
   /Fo:"%OBJTMP%\\" /Fe:build\gtavxr_wheel_recenter.dll ^
   /link /DLL /MACHINE:X64 /OPT:REF /OPT:ICF /IMPLIB:"%OBJTMP%\gtavxr_wheel_recenter.lib" kernel32.lib user32.lib d3d11.lib gdi32.lib
if errorlevel 1 (echo *** gtavxr_wheel_recenter.dll build FAILED & exit /b 1)

copy /y "gtavxr_wheel_recenter.json" "build\gtavxr_wheel_recenter.json" >nul
echo === OPENXR R3+L3 BRIDGE BUILD OK ===
exit /b 0
