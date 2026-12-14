$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$android = Join-Path $projectRoot 'unity-app/Assets/Plugins/Android'
$models = Join-Path $projectRoot 'unity-app/Assets/StreamingAssets'
New-Item -ItemType Directory -Force $android, $models | Out-Null
$files = @(
    @{ Url='https://dl.google.com/dl/android/maven2/com/google/ai/edge/litert/litert/1.4.2/litert-1.4.2.aar'; Path=(Join-Path $android 'litert-1.4.2.aar'); Hash='9B02CDF9DB0A698B341B59E75C54AB8221D6304577CC43830D01024CAF1FCA74' },
    @{ Url='https://dl.google.com/dl/android/maven2/com/google/ai/edge/litert/litert-api/1.4.2/litert-api-1.4.2.aar'; Path=(Join-Path $android 'litert-api-1.4.2.aar'); Hash='66C2BA8086BD5CBF89BEC2BD81C3DE6C1A852312829CD55BC30C9DD26FFA357C' },
    @{ Url='https://storage.googleapis.com/mediapipe-models/audio_classifier/yamnet/float32/1/yamnet.tflite'; Path=(Join-Path $models 'yamnet.tflite'); Hash='4D8B4A53282DC83EF04E3E7DBC4FBC98082E34E44ED798E16C3A0CDD4C584FAF' },
    @{ Url='https://raw.githubusercontent.com/tensorflow/models/master/research/audioset/yamnet/yamnet_class_map.csv'; Path=(Join-Path $models 'yamnet_class_map.csv'); Hash='CDF24D193E196D9E95912A2667051AE203E92A2BA09449218CCB40EF787C6DF2' }
)
foreach ($file in $files) {
    if (!(Test-Path -LiteralPath $file.Path)) {
        Invoke-WebRequest -Uri $file.Url -OutFile $file.Path
    }
    $digest=Get-FileHash -LiteralPath $file.Path -Algorithm SHA256
    if($digest.Hash -ne $file.Hash){throw "Dependency hash mismatch: $($file.Path). Do not build until this is reviewed."}
    $digest | Select-Object Path,Hash
}
