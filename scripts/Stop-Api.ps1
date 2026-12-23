#requires -Version 7.2
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$state=Get-Content .local/api-process.json -Raw|ConvertFrom-Json
$p=Get-Process -Id $state.id -ErrorAction SilentlyContinue
if(!$p){return}
$exe=(Resolve-Path backend/src/SupportAI.API/bin/Debug/net10.0/SupportAI.API.exe).Path
if($p.Path -ne $exe -or $p.StartTime.ToUniversalTime().Ticks -ne $state.started){throw 'Process identity mismatch'}
Stop-Process -InputObject $p
$p.WaitForExit()
'Stopped the recorded background API'
