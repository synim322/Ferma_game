@echo off
setlocal
set "TOOLS=%~dp0..\..\.audio-tools"
set "TORCH_HOME=%TOOLS%\torch"
set "PATH=%TOOLS%\bin;%PATH%"
set "MPLCONFIGDIR=%TOOLS%\matplotlib"
set "PYTHONUTF8=1"
set "GRADIO_ANALYTICS_ENABLED=False"
set "HF_HUB_DISABLE_TELEMETRY=1"
set "HF_HUB_OFFLINE=1"
set "PY=%TOOLS%\studio\Scripts\python.exe"
if "%~1"=="" (
    echo Island Jam Audio
    echo 1. Sound effects
    echo 2. Music and speech demo
    echo 3. ACE-Step studio
    echo 4. Audacity
    echo 5. Preview folder
    choice /c 12345 /n
    if errorlevel 5 (
        if not exist "%~dp0Preview" mkdir "%~dp0Preview"
        start "" "%~dp0Preview"
    ) else if errorlevel 4 (
        call "%~f0" edit
    ) else if errorlevel 3 (
        call "%~f0" ui
    ) else if errorlevel 2 (
        call "%~dp0audio.cmd"
    ) else (
        call "%~f0" sfx
    )
    pause
    exit /b
)
if /i "%~1"=="sfx" set "PY=%TOOLS%\venv\Scripts\python.exe"
if /i "%~1"=="check" set "PY=%TOOLS%\venv\Scripts\python.exe"
if /i "%~1"=="import" set "PY=%TOOLS%\venv\Scripts\python.exe"
if /i "%~1"=="song" set "PY=%TOOLS%\ace\.venv\Scripts\python.exe"
if /i "%~1"=="edit" (
    start "" "%TOOLS%\Audacity\audacity-win-3.7.9-64bit\Audacity.exe"
    exit /b
)
if /i "%~1"=="ui" (
    cd /d "%TOOLS%\ace"
    .venv\Scripts\acestep.exe --server-name 127.0.0.1 --init_llm false
    exit /b
)
if /i "%~1"=="download" set "HF_HUB_OFFLINE=0"
"%PY%" "%~dp0studio.py" %*
