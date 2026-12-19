[CmdletBinding()]
param([ValidateSet("Debug","Release")][string]$Configuration="Release",[switch]$SkipTests)
$ErrorActionPreference="Stop"
$env:DOTNET_CLI_TELEMETRY_OPTOUT="1"
$env:DOTNET_NOLOGO="1"
Push-Location $PSScriptRoot
try {
    $localSdk=Join-Path $PSScriptRoot "..\.work\dotnet\dotnet.exe"
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not (dotnet --list-sdks | Select-String '^10\.')) {
        if (-not (Test-Path -LiteralPath $localSdk)) {throw "Install the Microsoft .NET 10 SDK x64 before building."}
        $env:DOTNET_ROOT=Split-Path -Parent (Resolve-Path -LiteralPath $localSdk)
        $env:PATH="$env:DOTNET_ROOT;$env:PATH"
        $cache=Join-Path $PSScriptRoot "..\.work\nuget"
        if ((Test-Path -LiteralPath $cache) -and (-not $env:NUGET_PACKAGES)) {
            $env:NUGET_PACKAGES=(Resolve-Path -LiteralPath $cache).Path
        }
    }
    dotnet build SpriteForge.sln -c $Configuration -m:1 --disable-build-servers
    if ($LASTEXITCODE) {throw "Build failed."}
    if (-not $SkipTests) {
        dotnet run --no-build --project tests\SpriteForge.Tests -c $Configuration
        if ($LASTEXITCODE) {throw "Tests failed."}
    }
} finally {Pop-Location}
