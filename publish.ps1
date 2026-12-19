[CmdletBinding()]
param([switch]$SkipTests)
$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
    & "$PSScriptRoot\build.ps1" -Configuration Release -SkipTests:$SkipTests
    $stage=Join-Path $PSScriptRoot "src\SpriteForge\bin\standalone"
    dotnet publish src\SpriteForge\SpriteForge.csproj -c Release -r win-x64 --self-contained true -m:1 --disable-build-servers -o $stage `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true `
        -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE) {throw "Publication failed."}
    New-Item -ItemType Directory -Force "dist" | Out-Null
    Copy-Item -LiteralPath "$stage\SpriteForge.exe" -Destination "dist\SpriteForge.exe" -Force
    Get-Item -LiteralPath "dist\SpriteForge.exe" | Select-Object FullName,Length
    Write-Output ("SHA-256 " + (Get-FileHash -LiteralPath "dist\SpriteForge.exe" -Algorithm SHA256).Hash)
} finally {Pop-Location}

