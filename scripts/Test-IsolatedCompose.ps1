#requires -Version 7.2
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$project='supportaiprobe'+[guid]::NewGuid().ToString('N').Substring(0,8)
$root=(New-Item -ItemType Directory ".local/$project").FullName
Write-Host "Isolated project $project"
Copy-Item compose.yaml $root
New-Item -ItemType Directory "$root/scripts"|Out-Null
Copy-Item scripts/Initialize-Local.ps1 "$root/scripts"
$exports=foreach($suffix in 'error','ingest','embed','notify','business'){
    Get-Content "automation/n8n/workflows/supportai-$suffix.json" -Raw|ConvertFrom-Json -Depth 80
}
if($exports.Count -ne 5 -or ($exports.nodes|Where-Object credentials)){throw 'Unexpected export contents'}
ConvertTo-Json -InputObject @($exports) -Depth 80|Set-Content "$root/workflows.json"
Set-Location $root
./scripts/Initialize-Local.ps1
# Inherit no original secrets, volumes or host ports.
Remove-Item Env:QDRANT_API_KEY,Env:N8N_ENCRYPTION_KEY -ErrorAction SilentlyContinue
@'
services:
  n8n:
    ports: !reset []
    volumes:
      - ./workflows.json:/tmp/workflows.json:ro
  qdrant:
    ports: !override ["127.0.0.1:16334:6333"]
'@ | Set-Content override.yaml
$dc=@('compose','-p',$project,'-f','compose.yaml','-f','override.yaml')
$config=docker @dc config --format json|ConvertFrom-Json
if($config.name -ne $project -or $config.services.n8n.ports -or
    $config.volumes.n8n_data.name -ne "${project}_n8n_data" -or $config.volumes.qdrant_data.name -ne "${project}_qdrant_data"){throw 'Unexpected Compose scope'}
if(Get-NetTCPConnection -State Listen -LocalPort 16334 -ErrorAction SilentlyContinue){throw 'Test port busy'}
try{
    docker @dc up -d --wait --wait-timeout 180 qdrant
    $headers=@{'api-key'=$config.services.qdrant.environment.QDRANT__SERVICE__API_KEY}
    $uri='http://127.0.0.1:16334/collections/supportai_orbit_v1'
    Invoke-RestMethod $uri -Method Put -Body '{"vectors":{"size":768,"distance":"Cosine"}}' -ContentType application/json -Headers $headers -NoProxy -MaximumRedirection 0|Out-Null
    $info=Invoke-RestMethod $uri -Headers $headers -NoProxy -MaximumRedirection 0
    if($info.result.config.params.vectors.size -ne 768){throw 'Vector schema mismatch'}
    Write-Host 'Isolated collection initialized'
}finally{docker @dc stop qdrant}
docker @dc run -T --no-deps n8n import:workflow --input=/tmp/workflows.json 2>&1 | Select-String 'successfully imported|error|failed|cannot|workflow.*invalid'|Select-Object -Last 5
$names=docker @dc run -T --no-deps n8n list:workflow 2>&1 | Select-String 'SupportAI - '
if($names.Count -ne 5){throw "Unexpected workflow count $($names.Count)"}
'Five workflow imports verified. Test containers stopped and volumes retained.'
