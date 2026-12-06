<#
.SYNOPSIS
    Builds a self-contained, single-file TempWatch release and prints its SHA-256.

.DESCRIPTION
    Produces dist/TempWatch-<version>-win-x64.zip containing TempWatch.exe,
    and dist/TempWatch-<version>-win-x64.zip.sha256 for release verification.

.EXAMPLE
    pwsh -File build/publish.ps1
    pwsh -File build/publish.ps1 -Version 0.1.0
#>
[CmdletBinding()]
param(
    [string]$Version = "",
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [string]$OutputDir = "dist"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src/TempWatch/TempWatch.csproj"

if (-not (Test-Path $project)) {
    throw "Project not found: $project"
}

# Read version from the project unless explicitly provided.
if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$proj = Get-Content $project
    $Version = $proj.Project.PropertyGroup.Version
    if ([string]::IsNullOrWhiteSpace($Version)) { $Version = "0.0.0" }
}

Write-Host "TempWatch publish" -ForegroundColor Cyan
Write-Host "  version : $Version"
Write-Host "  runtime : $Runtime"
Write-Host "  config  : $Configuration"

$outDir = Join-Path $root $OutputDir
$publishDir = Join-Path $outDir "publish-$Runtime"
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

$publishArgs = @(
    "publish", $project,
    "-c", $Configuration,
    "-r", $Runtime,
    "--self-contained", "true",
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:EnableCompressionInSingleFile=true",
    "-p:PublishTrimmed=false",
    "-p:DebugType=none",
    "-p:Version=$Version",
    "-p:AssemblyVersion=$Version.0",
    "-p:FileVersion=$Version.0",
    "-o", $publishDir
)

Write-Host "`nRunning: dotnet $($publishArgs -join ' ')" -ForegroundColor DarkGray
& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

$exe = Join-Path $publishDir "TempWatch.exe"
if (-not (Test-Path $exe)) { throw "Publish did not produce TempWatch.exe" }

# Ship the license/notices alongside the binary.
Copy-Item (Join-Path $root "LICENSE") $publishDir -Force
Copy-Item (Join-Path $root "THIRD-PARTY-NOTICES.md") $publishDir -Force

$zipName = "TempWatch-$Version-$Runtime.zip"
$zipPath = Join-Path $outDir $zipName
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath -CompressionLevel Optimal

$hash = (Get-FileHash -Algorithm SHA256 -Path $zipPath).Hash.ToLowerInvariant()
$sizeMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)

$hashPath = "$zipPath.sha256"
"$hash  $zipName" | Set-Content -Encoding ASCII $hashPath

Write-Host "`nDone." -ForegroundColor Green
Write-Host "  file   : $zipPath  ($sizeMb MB)"
Write-Host "  sha256 : $hash"
Write-Host "  vt     : https://www.virustotal.com/gui/file/$hash"
Write-Host "`nAttach the .zip to the GitHub Release and paste the SHA-256 + VirusTotal"
Write-Host "URL into the release notes so users can verify their download."

# Machine-readable summary for CI.
[pscustomobject]@{
    Version = $Version
    Runtime = $Runtime
    Zip     = $zipPath
    Sha256  = $hash
    SizeMb  = $sizeMb
} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $outDir "release.json")

exit 0
