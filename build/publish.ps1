<#
  Builds a ready-to-install folder: artifacts/publish/<arch>
  (WinUI app, self-contained, plus the native elevated helper next to it).
  Usage: ./build/publish.ps1 [-Arch x64|arm64] [-VersionSuffix ci.12]
#>
param(
    [ValidateSet('x64', 'arm64')][string]$Arch = 'x64',
    [string]$Configuration = 'Release',
    [string]$VersionSuffix = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root "artifacts/publish/$Arch"
$helperOut = Join-Path $root "artifacts/helper/$Arch"
$platform = if ($Arch -eq 'x64') { 'x64' } else { 'ARM64' }
$common = @('-c', $Configuration, '-r', "win-$Arch", "-p:VersionSuffix=$VersionSuffix")

Remove-Item $out, $helperOut -Recurse -Force -ErrorAction SilentlyContinue

dotnet publish "$root/src/Hubwarden.App/Hubwarden.App.csproj" @common "-p:Platform=$platform" -o $out
if ($LASTEXITCODE) { throw "App publish failed" }

dotnet publish "$root/src/Hubwarden.Elevated/Hubwarden.Elevated.csproj" @common -o $helperOut
if ($LASTEXITCODE) { throw "Helper publish failed" }

Copy-Item (Join-Path $helperOut 'Hubwarden.Elevated.exe') $out
Write-Host "Published to $out"
