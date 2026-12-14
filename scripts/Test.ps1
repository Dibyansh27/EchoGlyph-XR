param([string]$Jdk='C:\Program Files\Unity\Hub\Editor\6000.2.2f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path $PSScriptRoot -Parent
Push-Location $projectRoot
try {
    New-Item -ItemType Directory -Force Builds/tests | Out-Null
    & "$Jdk/bin/javac.exe" -d Builds/tests unity-app/Assets/Plugins/Android/EventPolicy.java tests/EventPolicyTest.java
    if($LASTEXITCODE -ne 0){throw 'Java test compilation failed'}
    & "$Jdk/bin/java.exe" -cp Builds/tests EventPolicyTest
    if($LASTEXITCODE -ne 0){throw 'Event policy test failed'}
    python -m unittest discover -s tests -p 'test_*.py' -v
    if($LASTEXITCODE -ne 0){throw 'Python test failed'}
} finally {Pop-Location}
