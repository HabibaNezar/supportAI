#requires -Version 7.2
. "$PSScriptRoot/DemoClient.ps1"
$a=Get-DemoSession admin
$form=[Net.Http.MultipartFormDataContent]::new()
$content=[Net.Http.ByteArrayContent]::new([Text.Encoding]::ASCII.GetBytes("%PDF-1.4`ninvalid synthetic fixture`n%%EOF"))
$content.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new('application/pdf')
$form.Add($content,'file','Synthetic-invalid.pdf')
$r=Invoke-WebRequest -Method Post -Uri "$base/documents" -Headers @{Authorization="Bearer $a"} -Body $form -NoProxy -MaximumRedirection 0
$id=($r.Content|ConvertFrom-Json).id
function Wait-DocumentState($state){
    for($i=0;$i -lt 24;$i++){
        $doc=Invoke-Portal /documents $a|Where-Object id -eq $id
        if($doc.active){throw 'Invalid policy active'}
        if($doc.state -eq $state -or (!$doc -and $state -eq 'Deleted')){return}
        Start-Sleep 3
    }
    throw "Expected $state"
}
Wait-DocumentState Failed
Invoke-Portal "/documents/$id/activate" $a @{} 409
Invoke-Portal "/documents/$id/retry" $a @{} 204
Wait-DocumentState Failed
Invoke-RestMethod -Method Delete -Uri "$base/documents/$id" -Headers @{Authorization="Bearer $a"} -NoProxy -MaximumRedirection 0
Wait-DocumentState Deleted
'Invalid fixture failed, retried, never activated and deleted'
