param([string] $TarballPath)

$ErrorActionPreference = 'Stop'
$fileName = 'com.github.homuler.mediapipe-0.16.3.tgz'
$expectedHash = 'cc3e77a219e0b99618ae3be64c31a566197deedc69c1e136acf52d65d7cf2e79'
$releaseUrl = "https://github.com/homuler/MediaPipeUnityPlugin/releases/download/v0.16.3/$fileName"
$directory = Join-Path $PSScriptRoot 'ThirdParty'
$destination = Join-Path $directory $fileName

if ((Test-Path -LiteralPath $destination -PathType Leaf) -and
    ((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -eq $expectedHash)) {
    Write-Output "MediaPipe 0.16.3 is already installed at $destination."
    return
}

New-Item -ItemType Directory -Path $directory -Force | Out-Null
$temporaryFile = "$destination.$([guid]::NewGuid()).tmp"

try {
    if ($TarballPath) {
        Copy-Item -LiteralPath $TarballPath -Destination $temporaryFile
    }
    else {
        curl.exe --fail --location --retry 2 --speed-limit 1024 --speed-time 60 --output $temporaryFile $releaseUrl
        if ($LASTEXITCODE -ne 0) {
            throw "MediaPipe download failed (curl exit code $LASTEXITCODE)."
        }
    }

    if ((Get-FileHash -LiteralPath $temporaryFile -Algorithm SHA256).Hash -ne $expectedHash) {
        throw 'The archive SHA-256 does not match the MediaPipe 0.16.3 release.'
    }

    Move-Item -LiteralPath $temporaryFile -Destination $destination -Force
    Write-Output "Installed MediaPipe 0.16.3 at $destination."
}
finally {
    if (Test-Path -LiteralPath $temporaryFile) {
        Remove-Item -LiteralPath $temporaryFile
    }
}
