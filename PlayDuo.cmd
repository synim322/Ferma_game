@echo off
setlocal
set "game=%~dp0Island\Builds\Windows\IslandJam.exe"
if not exist "%game%" set "game=%~dp0IslandJam.exe"
if not exist "%game%" (
  echo Build Island Jam for Windows first.
  pause
  exit /b 1
)
start "" /min "%game%" -batchmode -nographics -jamserver -jamautoquit -logFile "%TEMP%\IslandJam-Server.log"
start "" "%game%" -jamjoin -logFile "%TEMP%\IslandJam-1.log"
start "" "%game%" -jamjoin -logFile "%TEMP%\IslandJam-2.log"
