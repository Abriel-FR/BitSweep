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

dotnet publish "$root/src/HubWarden.App/HubWarden.App.csproj" @common "-p:Platform=$platform" -o $out
if ($LASTEXITCODE) { throw "App publish failed" }

dotnet publish "$root/src/HubWarden.Elevated/HubWarden.Elevated.csproj" @common -o $helperOut
if ($LASTEXITCODE) { throw "Helper publish failed" }

Copy-Item (Join-Path $helperOut 'HubWarden.Elevated.exe') $out

# Tidy install folder: no debug symbols, and only the English and French resource folders
# (the UI is English; Windows falls back to English for system text in other languages).
Get-ChildItem $out -Filter *.pdb -Recurse | Remove-Item -Force
$keep = @('en', 'en-US', 'en-GB', 'fr', 'fr-FR')
Get-ChildItem $out -Directory | Where-Object {
    $_.Name -cmatch '^[a-z]{2,3}(-[A-Za-z0-9]{2,8})*$' -and $keep -notcontains $_.Name -and
    $(try { [void][Globalization.CultureInfo]::GetCultureInfo($_.Name, $true); $true } catch { $false })
} | Remove-Item -Recurse -Force
$count = (Get-ChildItem $out -Recurse -File).Count
Write-Host "Tidied: $count files left"
Write-Host "Published to $out"
