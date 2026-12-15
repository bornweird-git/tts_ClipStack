# Builds dist\windows-<arch>\ClipStack.exe on Windows.  Usage: .\publish-windows.ps1 [-Arch x64|arm64]
param([string]$Arch = "x64")
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet publish src/ClipStack -c Release -r "win-$Arch" --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o "dist/windows-$Arch"
Write-Host "Built dist\windows-$Arch\ClipStack.exe"
