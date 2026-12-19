[CmdletBinding()]
param(
    [switch]$SkipTests,
    [ValidatePattern('^[0-9A-Fa-f]{40}$')][string]$CertificateThumbprint,
    [uri]$TimestampUrl,
    [switch]$InitializeUpdateKey,
    [switch]$RequireUpdateSignature
)
$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
    $publicKey=Join-Path $PSScriptRoot 'src\SpriteForge.Core\Publisher.pub'
    if ($InitializeUpdateKey) {
        if (Test-Path -LiteralPath $publicKey) {throw "The public key is already configured. Use -RequireUpdateSignature."}
        if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not (dotnet --list-sdks | Select-String '^10\.')) {
            # Reuse build.ps1's SDK selection for development workspaces.
            & "$PSScriptRoot\build.ps1" -Configuration Release -SkipTests
        }
        dotnet run --project scripts\SignRelease -c Release -- init $publicKey
        if ($LASTEXITCODE) {throw "Could not initialize the Windows publishing key."}
        $RequireUpdateSignature=$true
    }
    & "$PSScriptRoot\build.ps1" -Configuration Release -SkipTests:$SkipTests
    $stage=Join-Path $PSScriptRoot "src\SpriteForge\bin\standalone"
    dotnet publish src\SpriteForge\SpriteForge.csproj -c Release -r win-x64 --self-contained true -m:1 --disable-build-servers -o $stage `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true `
        -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE) {throw "Publication failed."}
    $program=Join-Path $stage "SpriteForge.exe"
    if ($CertificateThumbprint) {
        if (!$TimestampUrl -or !$TimestampUrl.IsAbsoluteUri -or $TimestampUrl.Scheme -notin @("http","https")) {
            throw "Supply your certificate provider's RFC 3161 server with -TimestampUrl."
        }
        $signtool=Get-Command signtool.exe -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
        if (!$signtool) {
            $sdk=Join-Path ([Environment]::GetFolderPath("ProgramFilesX86")) 'Windows Kits\10\bin'
            $signtool=Get-ChildItem -LiteralPath $sdk -Filter signtool.exe -Recurse |
                Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending |
                Select-Object -First 1 -ExpandProperty FullName
        }
        if (!$signtool) {throw "SignTool is required. Install the Windows SDK."}
        & $signtool sign /sha1 $CertificateThumbprint /fd SHA256 /tr $TimestampUrl.AbsoluteUri /td SHA256 $program
        if ($LASTEXITCODE) {throw "Authenticode signing failed."}
        & $signtool verify /pa $program
        if ($LASTEXITCODE -or (Get-AuthenticodeSignature -LiteralPath $program).Status -ne "Valid") {throw "Authenticode verification failed."}
    } else {
        Write-Warning "No Authenticode certificate selected. Windows may show an unknown publisher warning."
    }
    $canSign=(Test-Path -LiteralPath $publicKey) -and [System.Security.Cryptography.CngKey]::Exists("SpriteForge.driver36099.Release.1")
    if ($canSign) {
        $version="v"+(Get-Item -LiteralPath $program).VersionInfo.ProductVersion.Split('+')[0]
        dotnet run --project scripts\SignRelease -c Release -- $version $program $publicKey
        if ($LASTEXITCODE) {throw "Could not sign the update."}
    } elseif ($RequireUpdateSignature) {
        throw "The publishing key for this project is unavailable. No release produced."
    } else {
        Write-Warning "Local build only. A matching Windows publishing key is required to sign updates."
    }
    New-Item -ItemType Directory -Force "dist" | Out-Null
    if (!$canSign -and (Test-Path -LiteralPath 'dist\SpriteForge.exe.sig')) {
        throw "Choose a clean dist directory to avoid mixing an old signature with an unsigned build."
    }
    Copy-Item -LiteralPath $program -Destination "dist\SpriteForge.exe" -Force
    if ($canSign) {Copy-Item -LiteralPath "$program.sig" -Destination "dist\SpriteForge.exe.sig" -Force}
    Get-Item -LiteralPath "dist\SpriteForge.exe" | Select-Object FullName,Length
    Write-Output ("SHA-256 " + (Get-FileHash -LiteralPath "dist\SpriteForge.exe" -Algorithm SHA256).Hash)
} finally {Pop-Location}
