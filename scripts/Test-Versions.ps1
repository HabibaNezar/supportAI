#requires -Version 7.2
. "$PSScriptRoot/DemoClient.ps1"
$a=Get-DemoSession admin
$name="VersionProbe-$([guid]::NewGuid().ToString('N')).pdf"
$key=((Get-Content "$PSScriptRoot/../.env"|Where-Object {$_ -match '^QDRANT_API_KEY='}) -split '=',2)[1]
function Read-VectorCount([guid]$document){
    $body=@{exact=$true;filter=@{must=@(@{key='document';match=@{value=$document.ToString()}})}}|ConvertTo-Json -Depth 7
    (Invoke-RestMethod -Uri 'http://127.0.0.1:6333/collections/supportai_orbit_v1/points/count' -Method Post -Headers @{'api-key'=$key} -Body $body -ContentType application/json -NoProxy -MaximumRedirection 0).result.count
}
$created=@()
try{
    foreach($version in 1,2){
        $form=[Net.Http.MultipartFormDataContent]::new()
        $content=[Net.Http.ByteArrayContent]::new([IO.File]::ReadAllBytes("$PSScriptRoot/../docs/policies/Orbit-0$version.pdf"))
        $content.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new('application/pdf')
        $form.Add($content,'file',$name)
        $new=Invoke-RestMethod -Method Post -Uri "$base/documents" -Headers @{Authorization="Bearer $a"} -Body $form -NoProxy -MaximumRedirection 0
        $created+=[guid]$new.id
        for($i=0;$i -lt 24;$i++){
            $d=Invoke-Portal /documents $a|Where-Object id -eq $new.id
            if($d.state -in 'Indexed','Failed'){break}
            Start-Sleep 4
        }
        if($d.state -ne 'Indexed' -or $d.active -or $d.version -ne $version -or (Read-VectorCount $d.id) -ne 1){throw 'Index mismatch'}
        Invoke-Portal "/documents/$($d.id)/activate" $a @{} 204
        $active=@(Invoke-Portal /documents $a|Where-Object {$_.name -eq $name -and $_.active})
        if($active.Count -ne 1 -or $active[0].version -ne $version){throw 'Promotion failed'}
    }
}finally{
    foreach($item in $created){
        Invoke-RestMethod -Method Delete -Uri "$base/documents/$item" -Headers @{Authorization="Bearer $a"} -NoProxy -MaximumRedirection 0
        for($i=0;$i -lt 20 -and (Read-VectorCount $item);$i++){Start-Sleep 3}
        if((Read-VectorCount $item) -ne 0){throw 'Vector cleanup failed'}
    }
}
'Version promotion and purge passed'
