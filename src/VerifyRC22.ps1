param([string]$PythonExe="",[switch]$InstalledNodes,[string]$ComfyRoot="")
$settingsFile=Join-Path $env:LOCALAPPDATA 'HuijingStudio\device20.json'
if(Test-Path -LiteralPath $settingsFile){
 $settings=Get-Content -LiteralPath $settingsFile -Raw -Encoding UTF8|ConvertFrom-Json
 if(!$PythonExe){$PythonExe=$settings.python}
 if(!$ComfyRoot){$ComfyRoot=$settings.base}
 $env:HUIJING_CODE20=$settings.code
}
if(!$ComfyRoot){$ComfyRoot="D:\AI\ComfyUI"}
if(!$PythonExe){$PythonExe=Join-Path $ComfyRoot "venv\Scripts\python.exe"}
$env:HUIJING_BASE20=$ComfyRoot
$env:HUIJING_PYTHON20=$PythonExe
$env:PYTHONUTF8="1"
Set-Location -LiteralPath $PSScriptRoot
$ErrorActionPreference="Stop"
if(!(Test-Path -LiteralPath $PythonExe)){throw "找不到指定的 Python 环境"}
$extra=@()
if($InstalledNodes){$extra=@('--installed-nodes')}
& $PythonExe -I -B -X utf8 (Join-Path $PSScriptRoot 'regression24.py') @extra
if($LASTEXITCODE -ne 0){throw "Windows 本地回归未通过，请检查日志。"}
