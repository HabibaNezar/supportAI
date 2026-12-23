#requires -Version 7.2
[CmdletBinding()]
param(
    [switch]$LocalRuntime,
    [switch]$CheckpointDiagnostics,
    [switch]$SelfTest,
    [ValidateSet('All','Missing','Incorrect','Empty','BadIds','BadMessage','Greeting','Calculator','Failure')]
    [string]$Case = 'All'
)
$ErrorActionPreference = 'Stop'
$VerbosePreference = $DebugPreference = 'SilentlyContinue'
$uri = 'http://127.0.0.1:5678/webhook-test/supportai/chat'
$header = 'X-SupportAI-Webhook-Key'

if ($LocalRuntime) { $uri = $uri.Replace('/webhook-test/', '/webhook/') }
function Test-Reply($Text, $MediaType, $Expected, $ExpectedId) {
    $result = [ordered]@{contract=$false; idMatch=$false; has391=$false; answerLength=0}
    if ($MediaType -ne 'application/json') { return $result }
    try {
        $doc = [System.Text.Json.JsonDocument]::Parse([string]$Text, [System.Text.Json.JsonDocumentOptions]::new())
        $root = $doc.RootElement
        $names = @($root.EnumerateObject() | ForEach-Object Name | Sort-Object -CaseSensitive)
        if (($names -join ',') -cne 'answer,citations,error,pendingAction,requestId' -or $names.Count -ne 5) { return $result }
        $id = $root.GetProperty('requestId').GetString()
        $result.idMatch = $id -ceq $ExpectedId
        $answer = $root.GetProperty('answer').GetString()
        $result.answerLength = $answer.Length
        $result.has391 = $answer -cmatch '(?<![\d.])391(?!\d|\.\d)'
        $err = $root.GetProperty('error').GetString()
        $errorOk = switch ($Expected) {
            400 { $err -ceq 'INVALID_REQUEST' }
            502 { $err -ceq 'AGENT_UNAVAILABLE' -and $answer -ceq 'Support is temporarily unavailable. Please try again.' }
            200 { $null -eq $err }
            default { $false }
        }
        $result.contract = $errorOk -and $answer.Length -le 1600 -and
            ![string]::IsNullOrWhiteSpace($answer) -and $root.GetProperty('citations').GetArrayLength() -eq 0 -and
            $root.GetProperty('pendingAction').ValueKind -eq 'Null'
    } catch { $result.contract = $false } finally { if ($doc) { $doc.Dispose() } }
    return $result
}

if ($SelfTest) {
    $body = '{"requestId":"abc","answer":"391 stickers","error":null,"citations":[],"pendingAction":null}'
    $ok = Test-Reply $body 'application/json' 200 'abc'
    if (!$ok.contract -or !$ok.idMatch -or !$ok.has391) { throw 'Positive fixture failed' }
    if ((Test-Reply $body 'application/json' 200 'other').idMatch) { throw 'Wrong ID accepted' }
    foreach ($bad in 'null','{}',$body.Replace('[]','{}'),$body.Replace('391 stickers',''),$body.Replace('391 stickers','x","extra":1,"foo":"y')) {
        if ((Test-Reply $bad 'application/json' 200 'abc').contract) { throw 'Malformed response accepted' }
    }
    if (!(Test-Reply '{"requestId":null,"answer":"Invalid","error":"INVALID_REQUEST","citations":[],"pendingAction":null}' 'application/json' 400 $null).contract) {throw '400 fixture failed'}
    Write-Host 'Offline contract fixtures passed'
    return
}

$cases = [ordered]@{Missing=403;Incorrect=403;Empty=400;BadIds=400;BadMessage=400;Greeting=200;Calculator=200}
if ($CheckpointDiagnostics) { $cases.Failure = 502 }
if ($Case -eq 'Failure' -and !$CheckpointDiagnostics) { throw 'Requires temporary diagnostic draft.' }
$folder = Join-Path $PSScriptRoot '../.local'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$report = Join-Path $folder 'webhook-results.json'
$rows = @()
$runId = [guid]::NewGuid().ToString('N')
$history = Join-Path $folder "webhook-$runId.json"
$helper = Join-Path $PSScriptRoot 'chat-diagnostics.cjs'
$restoreNeeded = $false
function Write-Report($State, $Step, $Code) {
    $snapshot = [ordered]@{
        runId=$runId; utc=[DateTime]::UtcNow.ToString('o'); state=$State
        currentCase=$Step; lastHttpStatus=$Code; diagnostics=[bool]$CheckpointDiagnostics
        restorationPending=$restoreNeeded; results=$rows
    }
    $json = ConvertTo-Json -InputObject $snapshot -Depth 5
    [IO.File]::WriteAllText($history,$json)
    [IO.File]::WriteAllText($report,$json)
}
function Invoke-DiagnosticChange($Operation) {
    foreach ($attempt in 1..3) {
        node $helper $Operation
        if ($LASTEXITCODE -eq 0) { return }
        Start-Sleep -Seconds 2
    }
    throw "Could not verify MCP $Operation. Check draft and run node scripts/chat-diagnostics.cjs restore."
}
$state='Starting'
$label=$null
$status=$null
Write-Report 'WaitingForInput' $null $null
$handler = [Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect = $false
$handler.UseProxy = $false
$handler.UseCookies = $false
$client = [Net.Http.HttpClient]::new($handler)
$client.Timeout = [TimeSpan]::FromSeconds(80)
function Send-Probe($Label,$Body) {
    $req = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,$uri)
    try {
        $req.Content = [Net.Http.StringContent]::new($Body,[Text.Encoding]::UTF8,'application/json')
        if ($Label -eq 'Incorrect') { $req.Headers.Add($header,[guid]::NewGuid().ToString('N')) }
        elseif ($Label -ne 'Missing') {
            $req.Headers.Add($header,[Net.NetworkCredential]::new('', $secret).Password)
        }
        return $client.Send($req)
    } catch { throw 'Local HTTP request failed. Check listener, connection and header format.' }
    finally { $req.Dispose() }
}

try {
    Write-Host 'SupportAI local webhook tests. Never paste the key into chat. Do not open the webhook input panel.'
    if ($Case -notin 'Missing','Incorrect') {
        if ($LocalRuntime) {
            $id=([xml](Get-Content "$PSScriptRoot/../backend/src/SupportAI.API/SupportAI.API.csproj" -Raw)).Project.PropertyGroup.UserSecretsId
            $path=Join-Path $env:APPDATA "Microsoft/UserSecrets/$id/secrets.json"
            $secret=ConvertTo-SecureString (Get-Content $path -Raw | ConvertFrom-Json).'N8n:WebhookKey' -AsPlainText -Force
        } else { $secret = Read-Host 'Enter the Header Auth value here (hidden)' -AsSecureString }
        if (!$secret.Length) {throw 'Empty secret'}
    }
    if ($CheckpointDiagnostics -and !$LocalRuntime) {
        $state='CheckingDraft'
        $restoreNeeded=$true
        Write-Report $state $null $null
        Invoke-DiagnosticChange apply
    }
    foreach ($label in $cases.Keys) {
        if ($Case -ne 'All' -and $Case -ne $label) { continue }
        $state='WaitingForListener'
        $status=$null
        Write-Report $state $label $null
        $expected = $cases[$label]
        $id = [guid]::NewGuid().ToString()
        $data = @{requestId=$id;conversationId=[guid]::NewGuid().ToString();message='Hello!';context=@()}
        switch ($label) {
            'Empty' { $id=$null }
            'BadIds' { $id=$null; $data.requestId='invalid'; $data.conversationId='invalid' }
            'BadMessage' { $data.message=123 }
            'Calculator' { $data.message='A parcel has 23 packs of 17 stickers. How many stickers are there in total?' }
            'Failure' { $id=$data.requestId='7369f884-9803-4816-bc1f-f3c0872f97f2' }
        }
        $body = if ($label -eq 'Empty') { '' } else { $data | ConvertTo-Json -Compress }
        if (!$LocalRuntime) { Read-Host "Activate the editor listener for $label and press Enter" | Out-Null }
        $state='RequestFailed'
        $res=Send-Probe $label $body
        $status=[int]$res.StatusCode
        if ($status -eq 404) { $res.Dispose(); $state='ListenerUnavailable'; throw 'No registered endpoint. No retry performed.' }
        try {
            $row = [ordered]@{case=$label;status=$status;expected=$expected;passed=($status -eq $expected)}
            if ($expected -ne 403) {
                $reply = Test-Reply ($res.Content.ReadAsStringAsync().GetAwaiter().GetResult()) $res.Content.Headers.ContentType.MediaType $expected $id
                $row.contract=$reply.contract
                $row.idMatch=$reply.idMatch
                $row.answerLength=$reply.answerLength
                $row.passed=$row.passed -and $reply.contract -and $reply.idMatch
                if ($label -eq 'Calculator') {
                    $row.has391=$reply.has391
                    $row.toolVerified=$res.Headers.Contains('X-SupportAI-Test-Calculator') -and
                        ($res.Headers.GetValues('X-SupportAI-Test-Calculator') -ccontains 'verified')
                    $row.passed=$row.passed -and $reply.has391 -and (!$CheckpointDiagnostics -or $row.toolVerified)
                }
            }
            $rows += [pscustomobject]$row
            $state='Received'
            Write-Report $state $label $status
            Write-Host "$label HTTP $status passed=$($row.passed)"
            if ($expected -ne 403 -and $status -in 401,403) { $state='AuthenticationRejected'; throw 'Authentication rejected. Check the locally entered value.' }
        } finally { $res.Dispose() }
    }
    Write-Host "Sanitized report saved to $report"
    $state='Finished'
    if ($rows.passed -contains $false) { $state='AssertionsFailed';throw 'One or more webhook checks failed.' }
} finally {
    if ($secret) { $secret.Dispose() }
    $client.Dispose()
    if ($restoreNeeded) {
        try {
            Invoke-DiagnosticChange restore
            $restoreNeeded=$false
        } finally { Write-Report $state $label $status }
    } else { Write-Report $state $label $status }
}
