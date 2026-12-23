#requires -Version 7.2
. "$PSScriptRoot/DemoClient.ps1"
$m=Get-DemoSession mira
$c=Invoke-Portal /chat/conversations $m @{}
$cid=[guid]$c.id
$draft=[guid]::NewGuid()
$expired=[guid]::NewGuid()
sqlcmd -S localhost -E -C -b -d SupportAI_Dev -Q "IF @@SERVICENAME <> 'MSSQLSERVER' THROW 50000,'Wrong instance',1;
INSERT INTO Drafts(Id,ConversationId,RequestId,Title,Description,Category,Priority,Expires,State,Created,CustomerId)
SELECT v.id,c.Id,NEWID(),'Concurrency fixture','Synthetic delivery case','Delivery','Normal',DATEADD(minute,v.offsetMinutes,SYSUTCDATETIME()),'Pending',SYSUTCDATETIME(),c.CustomerId FROM Conversations c CROSS JOIN (VALUES ('$draft',5),('$expired',-1)) v(id,offsetMinutes) WHERE c.Id='$cid'"
if($LASTEXITCODE){throw 'Fixture failed'}
Invoke-Portal "/ticket-drafts/$expired/confirm" $m @{} 409
$handler=[Net.Http.HttpClientHandler]::new()
$handler.AllowAutoRedirect=$false
$handler.UseProxy=$false
$client=[Net.Http.HttpClient]::new($handler)
$client.DefaultRequestHeaders.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$m)
try{
    $pending=1..4|ForEach-Object {$client.PostAsync("$base/ticket-drafts/$draft/confirm",[Net.Http.StringContent]::new('{}'))}
    $ids=foreach($t in $pending){
        $r=$t.GetAwaiter().GetResult()
        if([int]$r.StatusCode -ne 200){throw "Unexpected $($r.StatusCode)"}
        ($r.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json).id
    }
    if($ids.Count -ne 4 -or @($ids|Select-Object -Unique).Count -ne 1){throw 'Inconsistent confirmation'}
    sqlcmd -S localhost -E -C -b -d SupportAI_Dev -Q "IF (SELECT COUNT(*) FROM Tickets t JOIN Outbox o ON o.TicketId=t.Id WHERE t.DraftId='$draft')<>1 THROW 50001,'Outbox mismatch',1"
    if($LASTEXITCODE){throw 'Atomicity check failed'}
    'Four concurrent calls returned one ID with one outbox record'
}finally{$client.Dispose()}
