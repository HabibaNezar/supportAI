$ErrorActionPreference='Stop'
$id=([xml](Get-Content "$PSScriptRoot/../backend/src/SupportAI.API/SupportAI.API.csproj" -Raw)).Project.PropertyGroup.UserSecretsId
$password=(Get-Content "$env:APPDATA/Microsoft/UserSecrets/$id/secrets.json" -Raw|ConvertFrom-Json).'Demo:Password'
$base='http://localhost:5080/api'
function Invoke-Portal($route,$token,$body=$null,$expect=200){
    $argsMap=@{Uri=$base+$route;MaximumRedirection=0;NoProxy=$true;SkipHttpErrorCheck=$true;TimeoutSec=80}
    if($token){$argsMap.Headers=@{Authorization="Bearer $token"}}
    if($body){$argsMap.Method='POST';$argsMap.Body=$body|ConvertTo-Json;$argsMap.ContentType='application/json'}
    $r=Invoke-WebRequest @argsMap
    if($r.StatusCode -ne $expect){throw "Expected $expect received $($r.StatusCode) at $route"}
    Write-Host "$expect $route"
    if($expect -eq 200){return ($r.Content|ConvertFrom-Json)}
}
function Get-DemoSession($name){
    (Invoke-Portal /auth/login $null @{email="$name@supportai.test";password=$password}).token
}

