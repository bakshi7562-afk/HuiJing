@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0src" || goto :fail
echo Huijing 1.0 - Windows build and local regression tests
echo Close the application first. No image generation request is submitted.
set "CHECK_SHELL=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
for %%P in (pwsh.exe) do if not "%%~$PATH:P"=="" set "CHECK_SHELL=%%~$PATH:P"
rem Use a shell only to locate the configured Python. The checks run as a local Python program.
"%CHECK_SHELL%" -NoLogo -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $cfg=Join-Path $env:LOCALAPPDATA 'HuijingStudio\device20.json'; $py='D:\AI\ComfyUI\venv\Scripts\python.exe'; if(Test-Path -LiteralPath $cfg){$s=Get-Content -Raw -Encoding UTF8 -LiteralPath $cfg | ConvertFrom-Json; if($s.python){$py=$s.python}}; if(!(Test-Path -LiteralPath $py -PathType Leaf) -or [IO.Path]::GetFileName($py) -ne 'python.exe'){throw 'Check the Python path in Huijing settings.'}; & $py -I -B -X utf8 .\regression24.py; exit $LASTEXITCODE" > "%~dp0verify-1.0.log" 2>&1
if errorlevel 1 goto :fail
echo Windows regression checks passed. See verify-1.0.log.
pause
exit /b 0
:fail
echo Tests failed or could not start. See verify-1.0.log.
if exist "%~dp0verify-1.0.log" type "%~dp0verify-1.0.log"
pause
exit /b 1
