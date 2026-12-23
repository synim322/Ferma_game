@echo off
setlocal
node "%~dp0Online\server.mjs"
if errorlevel 1 pause
