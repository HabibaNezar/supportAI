#requires -Version 7.2
param([switch]$Chat)
. "$PSScriptRoot/DemoClient.ps1"
$a=Get-DemoSession admin
$m=Get-DemoSession mira
Invoke-Portal /documents $m $null 403
foreach($name in 'Orbit-01.pdf','Orbit-02.pdf'){
    $d=Invoke-Portal /documents $a|Where-Object name -eq $name|Select-Object -First 1
    if(!$d){
        $form=[Net.Http.MultipartFormDataContent]::new()
        $content=[Net.Http.ByteArrayContent]::new([IO.File]::ReadAllBytes("$PSScriptRoot/../docs/policies/$name"))
        $content.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new('application/pdf')
        $form.Add($content,'file',$name)
        $r=Invoke-WebRequest -Method Post -Uri "$base/documents" -Headers @{Authorization="Bearer $a"} -Body $form -NoProxy -MaximumRedirection 0 -SkipHttpErrorCheck
        if($r.StatusCode -ne 202){throw "Upload $($r.StatusCode)"}
    }
    for($i=0;$i -lt 30;$i++){
        $d=Invoke-Portal /documents $a|Where-Object name -eq $name|Select-Object -First 1
        if($d.state -in 'Failed','Indexed'){break}
        Start-Sleep 4
    }
    if($d.state -ne 'Indexed'){throw "Index $($d.state)"}
    if(!$d.active){Invoke-Portal "/documents/$($d.id)/activate" $a @{} 204}
}
foreach($case in @(@('How long do I have to return an unused product?','21','Orbit-02.pdf'),@('Check my order SA-1024 and look up the delivery policy. When can I request a carrier trace?','three|3','Orbit-01.pdf'))){
    $c=Invoke-Portal /chat/conversations $m @{}
    $reply=Invoke-Portal "/chat/conversations/$($c.id)/messages" $m @{message=$case[0]}
    $logs=(Invoke-Portal /admin/overview $a).logs|Where-Object requestId -eq $reply.requestId
    $logs|Select-Object tool,success,durationMs|Format-Table
    $reply.citations|Select-Object section,page,version|Format-Table
    if($reply.answer -notmatch $case[1] -or $case[2] -notin $reply.citations.section -or
        ($reply.citations | Where-Object section -ne $case[2])){throw 'Grounding check failed'}
}


