@echo off
setlocal
set "EXE=%~dp0app\GTAVPeripheralsManager\bin\x64\Release\net9.0-windows\GTAVPeripheralsManager.exe"
if not exist "%EXE%" (
  echo GTAVPeripheralsManager.exe not built yet - running build_all.bat...
  call "%~dp0build_all.bat" || pause & exit /b 1
)
start "" "%EXE%"
exit /b 0
