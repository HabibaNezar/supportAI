$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot '../.env'
if (Test-Path $path) { throw 'Existing .env preserved.' }
$values = foreach ($name in 'N8N_ENCRYPTION_KEY','QDRANT_API_KEY') {
    "$name=" + [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
}
$values | Out-File -LiteralPath $path -Encoding ascii -NoClobber
