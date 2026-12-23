#requires -Version 7.2
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$project='backend/src/SupportAI.API'
$id=([xml](Get-Content "$project/SupportAI.API.csproj" -Raw)).Project.PropertyGroup.UserSecretsId
$file=Join-Path $env:APPDATA "Microsoft/UserSecrets/$id/secrets.json"
if(Test-Path $file){throw 'Existing user secrets preserved. Use the existing service binding.'}
function New-RandomValue { [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) }
$key=New-RandomValue
$values=@{'N8n:WebhookKey'=$key;'Jwt:Key'=(New-RandomValue);'Demo:Password'=('Aa1!'+(New-RandomValue));'Agent:ServiceKey'=(New-RandomValue)}
$values | ConvertTo-Json -Compress | dotnet user-secrets set --project $project | Out-Null
if($LASTEXITCODE){throw 'Secret initialization failed'}
$credentials=@(
@{id=[guid]::NewGuid().ToString('N');name='SupportAI - Local API';type='httpHeaderAuth';data=@{name='X-SupportAI-Webhook-Key';value=$key}},
@{id=[guid]::NewGuid().ToString('N');name='SupportAI - Internal';type='httpHeaderAuth';data=@{name='X-SupportAI-Service';value=$values['Agent:ServiceKey']}}
)
ConvertTo-Json -InputObject $credentials -Depth 4 -Compress | docker compose exec -T n8n sh -ec 'umask 077; f=$(mktemp /dev/shm/supportai.XXXXXXXX); trap "rm -f $f" EXIT; cat > "$f"; n8n import:credentials --input="$f" >/dev/null 2>&1'
if($LASTEXITCODE){throw 'Local credential import failed. Preserve generated User Secrets.'}
'Local service credentials initialized'
