#requires -Version 7.2
. "$PSScriptRoot/DemoClient.ps1"
$a=Get-DemoSession admin
$m=Get-DemoSession mira
$name='test-'+[guid]::NewGuid().ToString('N')
$payload=@{email="$name@supportai.test";password='Aa1!'+[guid]::NewGuid().ToString('N');name='Synthetic role probe'}
Invoke-Portal /auth/register $null $payload
$session=Invoke-Portal /auth/login $null $payload
if($session.role -ne 'Customer'){throw 'Registration role'}
Invoke-Portal /admin/overview $session.token $null 403
Invoke-Portal /orders ($m+'x') $null 401
foreach($role in 'SupportEmployee','Customer'){
    $r=Invoke-WebRequest -Uri "$base/admin/users/$($session.id)/role" -Method Put -Headers @{Authorization="Bearer $a"} -Body (@{role=$role}|ConvertTo-Json) -ContentType application/json -NoProxy -MaximumRedirection 0
    if($r.StatusCode -ne 204){throw 'Role update'}
    Invoke-Portal /tickets $session.token $null 401
    $session=Invoke-Portal /auth/login $null $payload
    if($session.role -ne $role){throw 'Role mismatch'}
}
foreach($tool in 'GetOrderStatus','PrepareSupportTicket','GetCustomerOrders','GetTicketStatus','SearchKnowledgeBase'){
    $r=Invoke-WebRequest -Uri "http://localhost:5080/internal/agent/$tool" -Headers @{Authorization="Bearer $m"} -Method Post -Body '{}' -ContentType application/json -SkipHttpErrorCheck -NoProxy -MaximumRedirection 0
    if($r.StatusCode -ne 401){throw "Unexpected service access $tool"}
    Write-Host "$tool rejected public bearer"
}
