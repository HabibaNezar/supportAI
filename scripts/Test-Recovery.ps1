#requires -Version 7.2
# Run in a separate pwsh process. All test artifacts are retained.
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$label='SupportAIProof'+[guid]::NewGuid().ToString('N').Substring(0,8)
$root=(New-Item -ItemType Directory -Path ".local/$label").FullName
Write-Host "Recovery workspace $label"
foreach($file in (git ls-files --cached --others --exclude-standard -- backend frontend global.json SupportAI.sln dotnet-tools.json compose.yaml scripts/Initialize-Local.ps1)){
    if($file -match '(^|/)(\.env|secrets.json|appsettings.Local.json)$'){throw 'Unexpected secret file'}
    $target=Join-Path $root $file
    New-Item -ItemType Directory -Force -Path (Split-Path $target)|Out-Null
    Copy-Item -LiteralPath $file -Destination $target
}
Set-Location $root
./scripts/Initialize-Local.ps1
docker compose -p $label.ToLowerInvariant() config --quiet
dotnet tool restore
dotnet restore --disable-parallel
dotnet build --no-restore -m:1 --disable-build-servers
$api='backend/src/SupportAI.API'
$server="(localdb)\$label"
$env:ConnectionStrings__SupportAI="Server=$server;Database=SupportAI_Dev;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=30"
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Workers__Enabled='false'
foreach($key in 'Jwt__Key','Agent__ServiceKey','N8n__WebhookKey'){Set-Item "env:$key" ([guid]::NewGuid().ToString('N'))}
$env:Demo__Password='Aa1!'+[guid]::NewGuid().ToString('N')
$env:Demo__Seed='false'
SqlLocalDB create $label
try{
    SqlLocalDB start $label
    dotnet ef database update --no-build -p backend/src/SupportAI.Infrastructure -s $api
    $env:Demo__Seed='true'
    $env:ASPNETCORE_URLS='http://127.0.0.1:15081'
    if(Get-NetTCPConnection -LocalPort 15081 -State Listen -ErrorAction SilentlyContinue){throw 'Test port busy'}
    $p=Start-Process dotnet -ArgumentList 'bin/Debug/net10.0/SupportAI.API.dll' -WorkingDirectory "$root/$api" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$root/probe.log" -RedirectStandardError "$root/probe-err.log"
    try{
        for($i=0;$i -lt 60;$i++){
            if($p.HasExited){throw 'Isolated API failed'}
            try{$live=Invoke-RestMethod http://127.0.0.1:15081/health/live -TimeoutSec 2 -NoProxy; if($live.live){break}}catch{Start-Sleep 1}
        }
        if(!$live.live){throw 'No liveness'}
        $auth=Invoke-RestMethod http://127.0.0.1:15081/api/auth/login -Method Post -Body (@{email='mira@supportai.test';password=$env:Demo__Password}|ConvertTo-Json) -ContentType application/json -MaximumRedirection 0 -NoProxy
        if($auth.role -ne 'Customer'){throw 'Seed login failed'}
    }finally{if(!$p.HasExited){Stop-Process -InputObject $p; $p.WaitForExit()}}
    $backup="$root/demo.bak"
    sqlcmd -S $server -E -C -b -d SupportAI_Dev -Q "IF (SELECT count(*) FROM sys.tables)<>19 OR (SELECT count(*) FROM AspNetUsers)<>4 OR (SELECT count(*) FROM Orders)<>2 THROW 50001,'Seed mismatch',1; BACKUP DATABASE SupportAI_Dev TO DISK='$backup' WITH COPY_ONLY,CHECKSUM"
    sqlcmd -S $server -E -C -b -d master -Q "RESTORE VERIFYONLY FROM DISK='$backup' WITH CHECKSUM; RESTORE DATABASE SupportAI_ProofRestore FROM DISK='$backup' WITH CHECKSUM, MOVE 'SupportAI_Dev' TO '$root/restored.mdf', MOVE 'SupportAI_Dev_log' TO '$root/restored.ldf'"
    sqlcmd -S $server -E -C -b -d SupportAI_ProofRestore -Q "IF (SELECT count(*) FROM Orders)<>2 OR (SELECT count(*) FROM AspNetUsers)<>4 THROW 50002,'Restore mismatch',1; SELECT MigrationId FROM __EFMigrationsHistory"
}finally{SqlLocalDB stop $label}
Set-Location "$root/frontend/supportai-web"
npm ci --no-audit --no-fund
$env:NG_BUILD_MAX_WORKERS=1
npm test -- --watch=false
npm run build

