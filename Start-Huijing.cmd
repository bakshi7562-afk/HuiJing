@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0src" || goto :missing
if not exist "build10.cmd" goto :missing
if exist "Huijing-1.0.6.exe" goto :open
if not exist "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" goto :compiler
echo Building Huijing 1.0 on this PC. Please wait...
call build10.cmd > "%~dp0build-1.0.6.log" 2>&1
if errorlevel 1 goto :failed
if not exist "Huijing-1.0.6.exe" goto :failed
:open
start "Huijing 1.0.6" "%CD%\Huijing-1.0.6.exe"
if errorlevel 1 goto :launchfailed
exit /b 0
:missing
echo Extract the entire ZIP to a writable local folder and keep the src folder next to this launcher.
goto :halt
:compiler
echo Windows .NET Framework 4.x 64-bit compiler not found.
echo Expected "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
echo Check the Windows .NET Framework installation. No files were downloaded.
goto :halt
:failed
echo Build failed. Use a writable folder and review build-1.0.6.log.
if exist "%~dp0build-1.0.6.log" type "%~dp0build-1.0.6.log"
goto :halt
:launchfailed
echo Could not start src\Huijing-1.0.6.exe.
:halt
pause
exit /b 1
