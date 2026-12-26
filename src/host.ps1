$ErrorActionPreference='Stop'
$hostModel=Join-Path (Split-Path (Get-Command dotnet.exe).Source -Parent) ('sdk\'+(dotnet --version)+'\Microsoft.NET.HostModel.dll')
[void][System.Reflection.Assembly]::LoadFrom($hostModel)
foreach($platform in @('osx-arm64','osx-x64')){
 $source=(Get-ChildItem "$PSScriptRoot\.nuget\microsoft.netcore.app.host.$platform" -Recurse -Filter apphost | Select-Object -First 1).FullName
 $target=Join-Path $PSScriptRoot "$platform-host"
 [Microsoft.NET.HostModel.AppHost.HostWriter]::CreateAppHost($source,$target,'../Resources/Desktop/PromptPocket.dll',$false,$null,$true,$false,$null)
 Get-Item -LiteralPath $target | Select-Object Name,Length
}
