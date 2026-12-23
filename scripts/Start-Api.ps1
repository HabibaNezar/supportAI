#requires -Version 7.2
param([switch]$Background)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
if(Get-NetTCPConnection -LocalPort 5080 -State Listen -ErrorAction SilentlyContinue){throw 'Port 5080 already occupied'}
$env:Qdrant__Key=((Get-Content .env|Where-Object {$_ -match '^QDRANT_API_KEY='}) -split '=',2)[1]
if(!$env:Qdrant__Key){throw 'Missing local Qdrant key'}
$env:Workers__Enabled='true'
if(!$Background){dotnet run --project backend/src/SupportAI.API --launch-profile http;return}
New-Item -ItemType Directory -Force .local|Out-Null
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:ASPNETCORE_URLS='http://localhost:5080'
$dir=Resolve-Path backend/src/SupportAI.API
$exe=Resolve-Path "$dir/bin/Debug/net10.0/SupportAI.API.exe"
$tag=[guid]::NewGuid().ToString('N')
$p=Start-Process -FilePath $exe -WorkingDirectory $dir -WindowStyle Hidden -PassThru -RedirectStandardOutput ".local/$tag.log" -RedirectStandardError ".local/$tag.err.log"
@{id=$p.Id;started=$p.StartTime.ToUniversalTime().Ticks}|ConvertTo-Json|Set-Content .local/api-process.json
for($i=0;$i -lt 60;$i++){
    if($p.HasExited){throw 'API exited during startup'}
    try{
        $live=Invoke-RestMethod http://localhost:5080/health/live -TimeoutSec 2 -NoProxy
        if($live.live){Write-Host "Started SupportAI API $($p.Id) log .local/$tag.log";return}
    }catch{Start-Sleep 1}
}
throw 'API did not become live'
