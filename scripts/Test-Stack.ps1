$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
function Assert-HttpStatus([string]$url, [int]$expected) {
    $response = Invoke-WebRequest $url -SkipHttpErrorCheck -TimeoutSec 20
    if ($response.StatusCode -ne $expected) { throw "$url returned $($response.StatusCode), expected $expected" }
    Write-Host "$url returned $expected"
    return $response.Content | ConvertFrom-Json
}
function Wait-Ready {
    foreach ($attempt in 1..10) {
        $response = Invoke-WebRequest 'http://localhost:5080/health/ready' -SkipHttpErrorCheck -TimeoutSec 20
        if ($response.StatusCode -eq 200 -and ($response.Content | ConvertFrom-Json).ready) {
            Write-Host 'API readiness 200'
            return
        }
        Start-Sleep -Seconds 3
    }
    throw 'API readiness did not recover.'
}
function Invoke-Stack {
    docker compose @args
    if ($LASTEXITCODE) { throw 'SupportAI Compose operation failed.' }
}
$null = Assert-HttpStatus 'http://localhost:5080/health/live' 200
Wait-Ready
$marker = [guid]::NewGuid().ToString('N')
$paths = @{n8n='/home/node/.n8n'; qdrant='/qdrant/storage'}
foreach ($service in $paths.Keys) {
    $id = docker compose ps -q $service
    if (!$id) {throw "Missing $service"}
    $volume = docker inspect --format '{{range .Mounts}}{{println .Name .Destination}}{{end}}' $id
    if ("$volume" -notlike "*supportai_${service}_data $($paths[$service])*") { throw "Unexpected $service mount" }
    Invoke-Stack exec -T $service sh -ec "echo $marker > $($paths[$service])/.supportai-$marker"
}
try {
    Invoke-Stack stop qdrant
    $null = Assert-HttpStatus 'http://localhost:5080/health/live' 200
    $failed = Assert-HttpStatus 'http://localhost:5080/health/ready' 503
    if ($failed.qdrant -or !$failed.sql -or !$failed.n8n) { throw 'Unexpected outage status' }
} finally {
    Invoke-Stack up -d --wait --wait-timeout 480 qdrant
}
Invoke-Stack restart n8n
Invoke-Stack up -d --wait --wait-timeout 480
Wait-Ready
foreach ($service in $paths.Keys) {
    $file = "$($paths[$service])/.supportai-$marker"
    Invoke-Stack exec -T $service sh -ec "grep -qx $marker $file && rm $file"
    Write-Host "$service volume marker verified"
}
Invoke-Stack ps
