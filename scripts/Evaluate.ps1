#requires -Version 7.2
param([int]$Count=20,[ValidatePattern('^[a-z0-9-]+$')][string]$Run='acceptance')
. "$PSScriptRoot/DemoClient.ps1"
$a=Get-DemoSession admin
$m=Get-DemoSession mira
if(Test-Path "$PSScriptRoot/../docs/evaluation-$Run.csv"){throw 'Choose a new run name to preserve earlier evidence'}
$rows=@()
foreach($case in Import-Csv "$PSScriptRoot/../docs/evaluation.csv"|Select-Object -First $Count){
    $timer=[Diagnostics.Stopwatch]::new()
    $row=[ordered]@{case=$case.case;http=0;ms=0;tools='';selection=$false;answerMatch=$false;citation='NA';task=$false}
    try{
        $c=Invoke-Portal /chat/conversations $m @{}
        $timer.Start()
        $r=Invoke-Portal "/chat/conversations/$($c.id)/messages" $m @{message=$case.prompt}
        $timer.Stop()
        $row.requestId=$r.requestId; $row.http=200
        $logs=(Invoke-Portal /admin/overview $a).logs|Where-Object requestId -eq $r.requestId
        $names=@($logs|Where-Object {$_.tool -ne 'Chat' -and $_.success}|Select-Object -ExpandProperty tool -Unique)
        $row.tools=$names -join '+'
        $row.selection=if($case.tools -in 'none','deny'){$names.Count -eq 0}else{!@(($case.tools -split '\+')|Where-Object {$_ -notin $names}).Count}
        $row.answerMatch=$r.answer -match $case.answer
        if($case.source){$row.citation=$r.citations.Count -eq 1 -and $r.citations[0].section -eq $case.source -and $r.citations[0].page -eq 1}
        $row.task=$row.selection -and $row.answerMatch -and $row.citation -ne $false -and ($case.case -ne 'draft' -or !!$r.draft.id)
        if($r.draft.id){Invoke-Portal "/ticket-drafts/$($r.draft.id)/reject" $m @{} 204}
    }catch{
        if($_.Exception.Message -match 'received (\d+)'){$row.http=[int]$Matches[1]}
    }
    $row.ms=$timer.ElapsedMilliseconds
    $rows+=[pscustomobject]$row
    $rows|Export-Csv "$PSScriptRoot/../docs/evaluation-$Run.csv" -NoTypeInformation
    Write-Host $case.case $row.http $row.task
    if($rows.Count -ge 3 -and !($rows[-3..-1]|Where-Object http -eq 200)){Start-Sleep 45}
    Start-Sleep 4
}


