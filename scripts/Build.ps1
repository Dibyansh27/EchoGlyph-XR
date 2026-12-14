param(
    [ValidateSet('Android','Windows','Both')][string]$Target='Android',
    [string]$Unity='C:\Program Files\Unity\Hub\Editor\6000.2.2f1\Editor\Unity.exe'
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
if(!(Test-Path -LiteralPath $Unity)){throw 'Unity 6000.2.2f1 not found. Pass its path using -Unity.'}
if(!(Test-Path -LiteralPath (Join-Path $projectRoot 'unity-app/Assets/StreamingAssets/yamnet.tflite'))){throw 'Run scripts/Fetch-Dependencies.ps1 first.'}
$targets=if($Target -eq 'Both'){@('Windows','Android')}else{@($Target)}
foreach($buildTarget in $targets){
    $platform=if($buildTarget -eq 'Windows'){'Win64'}else{'Android'}
    $log=Join-Path $projectRoot "build-$($buildTarget.ToLower()).log"
    $project=Join-Path $projectRoot 'unity-app'
    $arguments="-batchmode -quit -buildTarget $platform -projectPath `"$project`" -executeMethod EchoGlyph.Editor.BuildTools.$buildTarget -logFile `"$log`""
    Write-Host "Building $buildTarget. Progress log: $log"
    $buildProcess=Start-Process -FilePath $Unity -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if($buildProcess.ExitCode -ne 0){throw "$buildTarget failed with exit code $($buildProcess.ExitCode). Read $log"}
    if(!(Select-String -LiteralPath $log -Pattern 'ECHOGLYPH BUILD PASS' -Quiet)){throw "No success marker in $log"}
    Write-Host "$buildTarget build passed."
}
